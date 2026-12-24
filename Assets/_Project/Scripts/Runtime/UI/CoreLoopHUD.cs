using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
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

        // Main Menu
        private GameObject _mainMenuRoot;
        private GameObject _optionsWindow;
        private Button _continueButton;
        private Slider _volumeSlider;
        private Slider _sensSlider;
        private Text _volValueText;
        private Text _sensValueText;

        // HUD Gameplay
        private GameObject _gameplayHudRoot;
        private Image _fogVignetteImage;
        private Image _reticle;
        private float _currentDrainNormalized = 1f;
        private bool _currentlyInFog;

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
        private Coroutine _tutorialFadeRoutine;

        // Intercom Subtitle (kept compatible even when Narrator disabled)
        private CanvasGroup _subtitleGroup;
        private Text _subtitleText;
        private Coroutine _subtitleFadeRoutine;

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
            EnsureEventSystem();
            LoadFonts();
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

            if (glm.Interactor != null)
                glm.Interactor.OnPromptChanged += HandlePromptChanged;

            if (glm.Narrator != null)
            {
                glm.Narrator.OnSubtitleShow += HandleSubtitleShow;
                glm.Narrator.OnSubtitleHide += HandleSubtitleHide;
            }
        }

        private void UnbindEvents()
        {
            var glm = GameLoopManager.Instance;
            DoorController.OnAnyDoorInteracted -= HandleDoorInteracted;
            SwitchWallGallerySystem.OnAnyCounterChanged -= HandleGalleryCounterChanged;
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
        }

        private void Update()
        {
            UpdateFogVignette();
            UpdateFlashlightHint();
            UpdateInteractiveTutorial();
        }

        public void SetMainMenuVisible(bool show)
        {
            if (_mainMenuRoot != null) _mainMenuRoot.SetActive(show);
            if (_optionsWindow != null && !show) _optionsWindow.SetActive(false);
            if (_gameplayHudRoot != null) _gameplayHudRoot.SetActive(!show);
            if (_endScreenRoot != null && show) _endScreenRoot.SetActive(false);

            if (show)
            {
                _lastShownAct = -1;
                if (_actOverlayGroup != null) _actOverlayGroup.alpha = 0f;
                if (_tutorialGroup != null) _tutorialGroup.alpha = 0f;
                _tutorialActive = false;
                if (_continueButton != null)
                {
                    bool hasSave = GameLoopManager.Instance != null && GameLoopManager.Instance.HasSavedProgress;
                    _continueButton.interactable = hasSave;
                    var cg = _continueButton.GetComponent<CanvasGroup>();
                    if (cg != null) cg.alpha = hasSave ? 1f : 0.48f;
                }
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

            // Reset interactive tutorial checklist fresh on Floor 1
            if (idx == 1 && !floor.isSafeLobby)
            {
                ResetInteractiveTutorial();
                _tutorialActive = true;
                _tutorialHiding = false;
                if (glm?.Player != null) _lastPlayerPos = glm.Player.transform.position;
                if (_tutorialFadeRoutine != null) StopCoroutine(_tutorialFadeRoutine);
                _tutorialFadeRoutine = StartCoroutine(FadeCanvasGroup(_tutorialGroup, _tutorialGroup.alpha, 1f, 0.45f));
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

        private void HandlePromptChanged(string rawPrompt, bool canInteract)
        {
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
                    float kW = keyBadge.Length >= 5 ? 74f : (keyBadge.Length >= 3 ? 52f : 32f);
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

            if (_reticle != null)
            {
                bool active = show && canInteract;
                _reticle.rectTransform.sizeDelta = active ? new Vector2(10f, 10f) : new Vector2(6f, 6f);
                _reticle.color = active ? new Color(AquaLight.r, AquaLight.g, AquaLight.b, 0.95f) : new Color(WarmPlaster.r, WarmPlaster.g, WarmPlaster.b, 0.78f);
            }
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
                keyBadge = m.Groups[1].Value.Trim();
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
                _endSubtitleText.text = "The fog reached you first.";
                _endStatsText.text = $"{glm?.SwitchedOffCount ?? 0} / {glm?.TotalSwitches ?? 0} Switches   ·   {mins:00}:{secs:00}";
                _endPrimaryBtnLabel.text = "Retry";
            }
        }

        // =====================================================================
        // UI CONSTRUCTION (1920x1080 Reference — Aero Satin v2)
        // =====================================================================
        private void BuildUI()
        {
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
            BuildMainMenu(canvasGo.transform);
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
            playBtn.onClick.AddListener(() => GameLoopManager.Instance?.StartFromMenu());

            _continueButton = CreateAeroButton("ContinueButton", card.transform, "Continue", isPrimary: false, withOrb: false, yTop: -120f, width: 308f, height: 46f);
            _continueButton.gameObject.AddComponent<CanvasGroup>();
            _continueButton.onClick.AddListener(() => GameLoopManager.Instance?.ContinueFromMenu());

            var optBtn = CreateAeroButton("OptionsButton", card.transform, "Options", isPrimary: false, withOrb: false, yTop: -177f, width: 308f, height: 46f);
            optBtn.onClick.AddListener(() => { if (_optionsWindow != null) _optionsWindow.SetActive(!_optionsWindow.activeSelf); });

            var quitBtn = CreateAeroButton("QuitButton", card.transform, "Quit", isPrimary: false, withOrb: false, yTop: -234f, width: 308f, height: 46f);
            quitBtn.onClick.AddListener(QuitGame);

            // Subtle corner footnotes
            var fL = CreateTxt("FootL", _mainMenuRoot.transform, "Headphones recommended.", _fontRegular, 14, MutedPlaster, TextAnchor.LowerLeft);
            fL.rectTransform.anchorMin = new Vector2(0f, 0f); fL.rectTransform.anchorMax = new Vector2(0f, 0f);
            fL.rectTransform.pivot = new Vector2(0f, 0f); fL.rectTransform.anchoredPosition = new Vector2(80f, 36f);
            fL.rectTransform.sizeDelta = new Vector2(320f, 24f);

            var fR = CreateTxt("FootR", _mainMenuRoot.transform, "v0.8.1", _fontRegular, 14, DimPlaster, TextAnchor.LowerRight);
            fR.rectTransform.anchorMin = new Vector2(1f, 0f); fR.rectTransform.anchorMax = new Vector2(1f, 0f);
            fR.rectTransform.pivot = new Vector2(1f, 0f); fR.rectTransform.anchoredPosition = new Vector2(-80f, 36f);
            fR.rectTransform.sizeDelta = new Vector2(160f, 24f);

            BuildOptionsWindow(_mainMenuRoot.transform);
            _mainMenuRoot.SetActive(false);
        }

        private void BuildOptionsWindow(Transform parent)
        {
            var win = CreateImg("OptionsWindow", parent, AeroUiSprites.GlassPanel, true);
            _optionsWindow = win.gameObject;
            win.rectTransform.anchorMin = new Vector2(0f, 1f);
            win.rectTransform.anchorMax = new Vector2(0f, 1f);
            win.rectTransform.pivot = new Vector2(0f, 1f);
            win.rectTransform.anchoredPosition = new Vector2(540f, -392f);
            win.rectTransform.sizeDelta = new Vector2(380f, 250f);

            var hb = CreateImg("OptHeader", win.transform, AeroUiSprites.GlassHeaderBar, true);
            hb.rectTransform.anchorMin = new Vector2(0f, 1f); hb.rectTransform.anchorMax = new Vector2(1f, 1f);
            hb.rectTransform.pivot = new Vector2(0.5f, 1f);
            hb.rectTransform.anchoredPosition = Vector2.zero;
            hb.rectTransform.sizeDelta = new Vector2(0f, 38f);
            var hl = CreateTxt("OptTitle", hb.transform, "Options", _fontMedium, 13, WarmPlaster, TextAnchor.MiddleLeft);
            StretchFull(hl.rectTransform); hl.rectTransform.offsetMin = new Vector2(18f, 0f); hl.rectTransform.offsetMax = new Vector2(-18f, 0f);

            _volValueText = CreateSliderRow(win.transform, "Master Volume", -62f, 0f, 1f, AudioListener.volume, val =>
            {
                AudioListener.volume = val;
                if (_volValueText != null) _volValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            }, out _volumeSlider);

            _sensValueText = CreateSliderRow(win.transform, "Look Sensitivity", -126f, 0.4f, 2.0f, PlayerController.MouseSensitivityScale, val =>
            {
                PlayerController.MouseSensitivityScale = val;
                if (_sensValueText != null) _sensValueText.text = $"{val:F1}x";
            }, out _sensSlider);

            var closeBtn = CreateAeroButton("CloseOptions", win.transform, "Close", isPrimary: true, withOrb: false, yTop: -188f, width: 140f, height: 40f);
            closeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -188f);
            closeBtn.onClick.AddListener(() => _optionsWindow.SetActive(false));

            _optionsWindow.SetActive(false);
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

            var sGo = new GameObject(label + "_Slider", typeof(RectTransform), typeof(Slider));
            sGo.transform.SetParent(parent, false);
            var srt = sGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 1f); srt.anchorMax = new Vector2(1f, 1f);
            srt.pivot = new Vector2(0.5f, 1f); srt.anchoredPosition = new Vector2(0f, yTop - 26f);
            srt.offsetMin = new Vector2(22f, srt.offsetMin.y); srt.offsetMax = new Vector2(-22f, srt.offsetMax.y);
            srt.sizeDelta = new Vector2(srt.sizeDelta.x, 20f);

            var bg = CreateImg("Bg", sGo.transform, AeroUiSprites.CapsuleFrost, true);
            StretchFull(bg.rectTransform); bg.rectTransform.offsetMin = new Vector2(0f, 6f); bg.rectTransform.offsetMax = new Vector2(0f, -6f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sGo.transform, false);
            StretchFull(fillArea.GetComponent<RectTransform>());
            fillArea.GetComponent<RectTransform>().offsetMin = new Vector2(0f, 6f);
            fillArea.GetComponent<RectTransform>().offsetMax = new Vector2(0f, -6f);
            var fill = CreateImg("Fill", fillArea.transform, AeroUiSprites.CapsuleAero, true);
            StretchFull(fill.rectTransform);

            var handleArea = new GameObject("Handle Area", typeof(RectTransform));
            handleArea.transform.SetParent(sGo.transform, false);
            StretchFull(handleArea.GetComponent<RectTransform>());
            var handle = CreateImg("Handle", handleArea.transform, AeroUiSprites.OrbAqua, false);
            handle.rectTransform.sizeDelta = new Vector2(18f, 18f);

            slider = sGo.GetComponent<Slider>();
            slider.minValue = min; slider.maxValue = max; slider.value = startVal;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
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

            // Soft frosted dot reticle (no neon!)
            _reticle = CreateImg("Reticle", parent, AeroUiSprites.SoftCircle, false);
            _reticle.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _reticle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _reticle.rectTransform.sizeDelta = new Vector2(6f, 6f);
            _reticle.color = new Color(WarmPlaster.r, WarmPlaster.g, WarmPlaster.b, 0.78f);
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
            fk.rectTransform.anchorMin = new Vector2(0f, 0.5f); fk.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            fk.rectTransform.anchoredPosition = new Vector2(24f, 0f); fk.rectTransform.sizeDelta = new Vector2(28f, 26f);
            var fkt = CreateTxt("KeyTxt", fk.transform, "F", _fontSemiBold, 13, InkDark, TextAnchor.MiddleCenter);
            StretchFull(fkt.rectTransform); fkt.GetComponent<Shadow>().enabled = false;
            var fl = CreateTxt("HintLbl", fHint.transform, "Flashlight", _fontMedium, 15, WarmPlaster, TextAnchor.MiddleLeft);
            StretchFull(fl.rectTransform);
            fl.rectTransform.offsetMin = new Vector2(48f, 0f);
            fl.rectTransform.offsetMax = new Vector2(-14f, 0f);

            // Intercom subtitle strip (compatibility)
            var subImg = CreateImg("NarratorSubtitle", parent, AeroUiSprites.GlassPanel, true);
            _subtitleGroup = subImg.gameObject.AddComponent<CanvasGroup>();
            _subtitleGroup.alpha = 0f; subImg.raycastTarget = false;
            subImg.rectTransform.anchorMin = new Vector2(0.5f, 0f); subImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            subImg.rectTransform.pivot = new Vector2(0.5f, 0f); subImg.rectTransform.anchoredPosition = new Vector2(0f, 34f);
            subImg.rectTransform.sizeDelta = new Vector2(920f, 64f);
            _subtitleText = CreateTxt("SubtitleText", subImg.transform, "", _fontRegular, 19, WarmPlaster, TextAnchor.MiddleCenter);
            StretchFull(_subtitleText.rectTransform);

            // Interactive Act I Shift Guide Checklist (top-left compact frosted card!)
            BuildInteractiveTutorial(parent);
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

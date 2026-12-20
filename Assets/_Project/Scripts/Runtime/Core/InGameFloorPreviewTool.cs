#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AllOfTheLights
{
    /// <summary>
    /// Proper uGUI Canvas In-Game Floor Preview & Debug Switcher (Editor & Dev Builds only).
    /// Toggle anytime during Play Mode with [Tab] (primary), [F1], or [`] (Backquote).
    /// Automatically creates EventSystem + InputSystemUIInputModule so mouse clicks always work.
    /// </summary>
    public class InGameFloorPreviewTool : MonoBehaviour
    {
        private bool _isOpen;
        private float _fpsSmooth = 60f;
        private Font _font;

        private InputAction _toggleAction;
        private InputAction _closeEscAction;

        private Canvas _canvas;
        private GameObject _panelRoot;
        private GameObject _closedBadgeRoot;
        private Text _statusText;
        private Text _flashlightBtnLabel;
        private Button _prevBtn;
        private Button _nextBtn;
        private readonly List<Image> _floorBtnImages = new List<Image>();

        public bool IsOpen => _isOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttachIfNeeded()
        {
            if (GameLoopManager.Instance == null) return;
            if (FindFirstObjectByType<InGameFloorPreviewTool>() != null) return;
            GameLoopManager.Instance.gameObject.AddComponent<InGameFloorPreviewTool>();
        }

        private void Awake()
        {
            _toggleAction = new InputAction("ToggleFloorPreview", InputActionType.Button);
            _toggleAction.AddBinding("<Keyboard>/tab");
            _toggleAction.AddBinding("<Keyboard>/f1");
            _toggleAction.AddBinding("<Keyboard>/backquote");

            _closeEscAction = new InputAction("CloseFloorPreview", InputActionType.Button, "<Keyboard>/escape");
        }

        private void OnEnable()
        {
            _toggleAction?.Enable();
            _closeEscAction?.Enable();
        }

        private void OnDisable()
        {
            _toggleAction?.Disable();
            _closeEscAction?.Disable();
        }

        private void OnDestroy()
        {
            _toggleAction?.Dispose();
            _closeEscAction?.Dispose();
        }

        private void Start()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildCanvasUI();
            SetOpen(false);
        }

        private void Update()
        {
            _fpsSmooth = Mathf.Lerp(_fpsSmooth, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.12f);

            if (_toggleAction != null && _toggleAction.WasPressedThisFrame())
            {
                SetOpen(!_isOpen);
                return;
            }

            if (!_isOpen) return;

            if (_closeEscAction != null && _closeEscAction.WasPressedThisFrame())
            {
                SetOpen(false);
                return;
            }

            // Quick keyboard jump while panel is open (0=Lobby, 1..9=Floor index)
            var kb = Keyboard.current;
            var glm = GameLoopManager.Instance;
            if (kb != null && glm != null && glm.FloorSequence != null)
            {
                if (kb.digit0Key.wasPressedThisFrame && glm.FloorSequence.Count > 0) JumpTo(0);
                else if (kb.digit1Key.wasPressedThisFrame && glm.FloorSequence.Count > 1) JumpTo(1);
                else if (kb.digit2Key.wasPressedThisFrame && glm.FloorSequence.Count > 2) JumpTo(2);
                else if (kb.digit3Key.wasPressedThisFrame && glm.FloorSequence.Count > 3) JumpTo(3);
                else if (kb.digit4Key.wasPressedThisFrame && glm.FloorSequence.Count > 4) JumpTo(4);
                else if (kb.digit5Key.wasPressedThisFrame && glm.FloorSequence.Count > 5) JumpTo(5);
                else if (kb.digit6Key.wasPressedThisFrame && glm.FloorSequence.Count > 6) JumpTo(6);
                else if (kb.digit7Key.wasPressedThisFrame && glm.FloorSequence.Count > 7) JumpTo(7);
                else if (kb.digit8Key.wasPressedThisFrame && glm.FloorSequence.Count > 8) JumpTo(8);
                else if (kb.digit9Key.wasPressedThisFrame && glm.FloorSequence.Count > 9) JumpTo(9);
            }

            RefreshStatusUI();
        }

        public void SetOpen(bool open)
        {
            _isOpen = open;
            if (_panelRoot != null) _panelRoot.SetActive(_isOpen);
            if (_closedBadgeRoot != null) _closedBadgeRoot.SetActive(!_isOpen);

            var glm = GameLoopManager.Instance;
            bool inEndScreen = glm != null && (glm.CurrentPhase == FloorPhase.Dead || glm.CurrentPhase == FloorPhase.Escaped);

            if (_isOpen)
            {
                glm?.Player?.SetInputEnabled(false);
                glm?.Interactor?.SetInteractionEnabled(false);
                PlayerController.LockCursor(false);
                RefreshStatusUI();
            }
            else if (!inEndScreen)
            {
                glm?.Player?.SetInputEnabled(true);
                glm?.Interactor?.SetInteractionEnabled(true);
                PlayerController.LockCursor(true);
            }
        }

        private void JumpTo(int index)
        {
            GameLoopManager.Instance?.JumpToFloorPreview(index, keepCursorUnlocked: _isOpen);
            RefreshStatusUI();
        }

        private void RefreshStatusUI()
        {
            var glm = GameLoopManager.Instance;
            if (glm == null) return;

            if (_statusText != null)
            {
                var cur = glm.CurrentFloor;
                string floorName = cur != null ? $"[{cur.floorDisplayCode}] {cur.floorTitle}" : "None";
                string fogState = glm.FogSystem != null && glm.FogSystem.IsActive
                    ? $"ACTIVE ({glm.FogSystem.FloodedCellCount} cells)"
                    : "OFF";
                _statusText.text =
                    $"Floor: {floorName}   |   {_fpsSmooth:F0} FPS\n" +
                    $"Phase: {glm.CurrentPhase}   |   Switches: {glm.SwitchedOffCount}/{glm.TotalSwitches}   |   Fog: {fogState}";
            }

            Color activeCol = new Color(ArtPalette.SignalSafeExit.r * 0.42f, ArtPalette.SignalSafeExit.g * 0.42f, ArtPalette.SignalSafeExit.b * 0.42f, 0.96f);
            Color idleCol = new Color(ArtPalette.WallTrimCharcoal.r, ArtPalette.WallTrimCharcoal.g, ArtPalette.WallTrimCharcoal.b, 0.94f);
            for (int i = 0; i < _floorBtnImages.Count; i++)
            {
                if (_floorBtnImages[i] != null)
                    _floorBtnImages[i].color = i == glm.CurrentFloorIndex ? activeCol : idleCol;
            }

            if (_prevBtn != null) _prevBtn.interactable = glm.CurrentFloorIndex > 0;
            if (_nextBtn != null) _nextBtn.interactable = glm.FloorSequence != null && glm.CurrentFloorIndex + 1 < glm.FloorSequence.Count;

            if (_flashlightBtnLabel != null)
            {
                bool flashOn = glm.Flashlight != null && glm.Flashlight.IsOn;
                _flashlightBtnLabel.text = flashOn ? "Flashlight: ON  [Toggle]" : "Flashlight: OFF  [Toggle]";
            }
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var esGo = new GameObject("FloorPreview_EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildCanvasUI()
        {
            var canvasGo = new GameObject("FloorPreview_Canvas");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // 1. Subtle clickable corner pill when closed ([Tab] Floor Preview)
            var badgeBtn = CreateButton("OpenPreviewBadge", canvasGo.transform, "[Tab] Floor Preview", 18, new Color(ArtPalette.AmbientDarkGround.r, ArtPalette.AmbientDarkGround.g, ArtPalette.AmbientDarkGround.b, 0.65f), out _);
            var badgeRt = badgeBtn.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(1f, 0f);
            badgeRt.anchorMax = new Vector2(1f, 0f);
            badgeRt.pivot = new Vector2(1f, 0f);
            badgeRt.anchoredPosition = new Vector2(-28f, 24f);
            badgeRt.sizeDelta = new Vector2(216f, 40f);
            badgeBtn.onClick.AddListener(() => SetOpen(true));
            _closedBadgeRoot = badgeBtn.gameObject;

            // 2. Main Drawer Panel (right-aligned so it never covers the top-left Floor Banner or bottom Narrator Subtitle!)
            _panelRoot = new GameObject("FloorPreviewPanel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            _panelRoot.transform.SetParent(canvasGo.transform, false);
            var panelImg = _panelRoot.GetComponent<Image>();
            panelImg.color = new Color(ArtPalette.AmbientDarkGround.r, ArtPalette.AmbientDarkGround.g, ArtPalette.AmbientDarkGround.b, 0.92f);

            var panelRt = _panelRoot.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(1f, 1f);
            panelRt.anchorMax = new Vector2(1f, 1f);
            panelRt.pivot = new Vector2(1f, 1f);
            panelRt.anchoredPosition = new Vector2(-28f, -28f);
            panelRt.sizeDelta = new Vector2(540f, 0f);

            var vlg = _panelRoot.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 18, 18);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = _panelRoot.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Header row
            var headerRow = CreateRow("HeaderRow", _panelRoot.transform, 42f);
            var titleText = CreateText("Title", headerRow.transform, "FLOOR PREVIEW", 21, FontStyle.Bold, ArtPalette.UiTextPrimary, TextAnchor.MiddleLeft);
            var titleLe = titleText.gameObject.AddComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;

            var closeBtn = CreateButton("CloseBtn", headerRow.transform, "Close [Tab]", 16, ArtPalette.WallTrimCharcoal, out _);
            var closeLe = closeBtn.gameObject.AddComponent<LayoutElement>();
            closeLe.preferredWidth = 118f;
            closeLe.preferredHeight = 36f;
            closeBtn.onClick.AddListener(() => SetOpen(false));

            // Status readout
            _statusText = CreateText("Status", _panelRoot.transform, "Loading...", 16, FontStyle.Normal, ArtPalette.UiTextMuted, TextAnchor.MiddleLeft);
            _statusText.lineSpacing = 1.25f;
            _statusText.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;

            // Floor Jump Grid (2 compact columns so Act 1 + Act 2 all fit cleanly!)
            CreateSectionLabel("JumpLabel", _panelRoot.transform, "JUMP TO FLOOR (keys 0–9 while open)");

            _floorBtnImages.Clear();
            var glm = GameLoopManager.Instance;
            IReadOnlyList<FloorDefinitionSO> seq = glm != null ? glm.FloorSequence : null;
            if (seq != null)
            {
                for (int i = 0; i < seq.Count; i += 2)
                {
                    var row = CreateRow($"FloorRow_{i}", _panelRoot.transform, 38f);
                    for (int j = 0; j < 2 && (i + j) < seq.Count; j++)
                    {
                        int idx = i + j;
                        var def = seq[idx];
                        if (def == null) continue;
                        string caption = $"[{def.floorDisplayCode}] {def.floorTitle}";
                        var btn = CreateButton($"FloorBtn_{idx}", row.transform, caption, 15, ArtPalette.WallTrimCharcoal, out _);
                        btn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                        btn.onClick.AddListener(() => JumpTo(idx));
                        _floorBtnImages.Add(btn.GetComponent<Image>());
                    }
                }
            }

            // Prev / Next row
            var navRow = CreateRow("NavRow", _panelRoot.transform, 40f);
            _prevBtn = CreateButton("PrevBtn", navRow.transform, "< Prev Floor", 17, ArtPalette.WallTrimCharcoal, out _);
            _prevBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _prevBtn.onClick.AddListener(() =>
            {
                var m = GameLoopManager.Instance;
                if (m != null && m.CurrentFloorIndex > 0) JumpTo(m.CurrentFloorIndex - 1);
            });

            _nextBtn = CreateButton("NextBtn", navRow.transform, "Next Floor >", 17, ArtPalette.WallTrimCharcoal, out _);
            _nextBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _nextBtn.onClick.AddListener(() =>
            {
                var m = GameLoopManager.Instance;
                if (m != null && m.FloorSequence != null && m.CurrentFloorIndex + 1 < m.FloorSequence.Count) JumpTo(m.CurrentFloorIndex + 1);
            });

            // Quick Tools
            CreateSectionLabel("ToolsLabel", _panelRoot.transform, "QUICK PREVIEW TOOLS");

            var reloadBtn = CreateButton("ReloadBtn", _panelRoot.transform, "Reload Current Floor", 17, ArtPalette.WallTrimCharcoal, out _);
            reloadBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            reloadBtn.onClick.AddListener(() =>
            {
                var m = GameLoopManager.Instance;
                if (m != null) JumpTo(m.CurrentFloorIndex);
            });

            var escapeBtn = CreateButton("EscapeBtn", _panelRoot.transform, "Trigger Last Switch (Escape / Fog)", 17, new Color(ArtPalette.SignalDanger.r * 0.45f, ArtPalette.SignalDanger.g * 0.45f, ArtPalette.SignalDanger.b * 0.45f, 0.94f), out _);
            escapeBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            escapeBtn.onClick.AddListener(() =>
            {
                GameLoopManager.Instance?.TriggerAllSwitchesForPreview();
                SetOpen(false);
            });

            var flashBtn = CreateButton("FlashlightBtn", _panelRoot.transform, "Flashlight: OFF  [Toggle]", 17, ArtPalette.WallTrimCharcoal, out _flashlightBtnLabel);
            flashBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            flashBtn.onClick.AddListener(() =>
            {
                var fc = GameLoopManager.Instance?.Flashlight;
                if (fc != null)
                {
                    fc.SetState(!fc.IsOn, silent: false);
                    RefreshStatusUI();
                }
            });

            var elevRow = CreateRow("ElevatorTwistRow", _panelRoot.transform, 38f);
            var addBtn = CreateButton("SpawnStoryBtn", elevRow.transform, "+ Add '?' Button", 15, ArtPalette.WallTrimCharcoal, out _);
            addBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            addBtn.onClick.AddListener(() =>
            {
                var elev = FindFirstObjectByType<ElevatorController>();
                elev?.SpawnStoryFloorButton(999, "?", anomalyPulse: true);
                SetOpen(false);
            });

            var autoBtn = CreateButton("AutoPressBtn", elevRow.transform, "Auto-Press Next", 15, ArtPalette.WallTrimCharcoal, out _);
            autoBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            autoBtn.onClick.AddListener(() =>
            {
                var elev = FindFirstObjectByType<ElevatorController>();
                elev?.TriggerAutoPressStoryButton(0.55f);
                SetOpen(false);
            });

            var hintText = CreateText("Hint", _panelRoot.transform, "Hotkeys: [Tab] / [F1] / [`] toggle  ·  [Esc] resume", 14, FontStyle.Normal, ArtPalette.UiTextMuted, TextAnchor.MiddleCenter);
            hintText.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
        }

        private GameObject CreateRow(string name, Transform parent, float height)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
            row.GetComponent<LayoutElement>().preferredHeight = height;
            return row;
        }

        private void CreateSectionLabel(string name, Transform parent, string text)
        {
            var lbl = CreateText(name, parent, text, 14, FontStyle.Bold, ArtPalette.WallAccentAero, TextAnchor.LowerLeft);
            lbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
        }

        private Button CreateButton(string name, Transform parent, string caption, int fontSize, Color bgColor, out Text labelOut)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.24f, 1.28f, 1f);
            colors.pressedColor = new Color(0.85f, 0.92f, 0.95f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.5f);
            btn.colors = colors;

            labelOut = CreateText("Label", go.transform, caption, fontSize, FontStyle.Bold, ArtPalette.UiTextPrimary, TextAnchor.MiddleCenter);
            var rt = labelOut.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(10f, 2f);
            rt.offsetMax = new Vector2(-10f, -2f);
            return btn;
        }

        private Text CreateText(string name, Transform parent, string content, int fontSize, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font;
            t.text = content;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }
    }
}
#endif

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
        private const int FloorsPerPage = 8; // 4 clean 2-column rows per page

        private bool _isOpen;
        private int _currentPage;
        private int _totalPages = 1;
        private float _fpsSmooth = 60f;
        private Font _font;

        private InputAction _toggleAction;
        private InputAction _closeEscAction;
        private InputAction _swapFlashlightModelAction;

        private Canvas _canvas;
        private GameObject _panelRoot;
        private GameObject _closedBadgeRoot;
        private GameObject _toastRoot;
        private Text _toastText;
        private float _toastHideAt = -1f;
        private Text _statusText;
        private Text _jumpSectionLabel;
        private Text _flashlightBtnLabel;
        private Text _flashlightModelBtnLabel;
        private Button _prevBtn;
        private Button _nextBtn;
        private Button _prevPageBtn;
        private Button _nextPageBtn;

        private struct FloorSlotUI
        {
            public Button button;
            public Image image;
            public Text label;
        }
        private readonly FloorSlotUI[] _floorSlots = new FloorSlotUI[FloorsPerPage];
        private readonly List<Image> _pagePillImages = new List<Image>();

        public bool IsOpen => _isOpen;
        public int CurrentPage => _currentPage;
        public int TotalPages => _totalPages;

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
            _swapFlashlightModelAction = new InputAction("AdminSwapFlashlightModel", InputActionType.Button, "<Keyboard>/f8");
        }

        private void OnEnable()
        {
            _toggleAction?.Enable();
            _closeEscAction?.Enable();
            _swapFlashlightModelAction?.Enable();
        }

        private void OnDisable()
        {
            _toggleAction?.Disable();
            _closeEscAction?.Disable();
            _swapFlashlightModelAction?.Disable();
        }

        private void OnDestroy()
        {
            _toggleAction?.Dispose();
            _closeEscAction?.Dispose();
            _swapFlashlightModelAction?.Dispose();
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

            if (_toastRoot != null && _toastRoot.activeSelf && _toastHideAt > 0f && Time.unscaledTime >= _toastHideAt)
            {
                _toastRoot.SetActive(false);
                _toastHideAt = -1f;
            }

            // Global Admin Shortcut: [F8] or [Shift+F] swaps Guard Flashlight <-> The Light's Flashlight (model only, pose untouched!)
            var kbNow = Keyboard.current;
            bool shiftF = kbNow != null && (kbNow.leftShiftKey.isPressed || kbNow.rightShiftKey.isPressed) && kbNow.fKey.wasPressedThisFrame;
            if ((_swapFlashlightModelAction != null && _swapFlashlightModelAction.WasPressedThisFrame()) || shiftF)
            {
                ToggleAdminFlashlightModel();
            }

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

            // Quick keyboard navigation while panel is open:
            //   Left/Right (or [ / ]) flip pages · 1..8 jump directly to slot 1..8 on the current page!
            var kb = Keyboard.current;
            var glm = GameLoopManager.Instance;
            if (kb != null && glm != null && glm.FloorSequence != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.leftBracketKey.wasPressedThisFrame)
                    SetPage(_currentPage - 1);
                else if (kb.rightArrowKey.wasPressedThisFrame || kb.rightBracketKey.wasPressedThisFrame)
                    SetPage(_currentPage + 1);
                else
                {
                    int slotPressed = -1;
                    if (kb.digit1Key.wasPressedThisFrame) slotPressed = 0;
                    else if (kb.digit2Key.wasPressedThisFrame) slotPressed = 1;
                    else if (kb.digit3Key.wasPressedThisFrame) slotPressed = 2;
                    else if (kb.digit4Key.wasPressedThisFrame) slotPressed = 3;
                    else if (kb.digit5Key.wasPressedThisFrame) slotPressed = 4;
                    else if (kb.digit6Key.wasPressedThisFrame) slotPressed = 5;
                    else if (kb.digit7Key.wasPressedThisFrame) slotPressed = 6;
                    else if (kb.digit8Key.wasPressedThisFrame) slotPressed = 7;

                    if (slotPressed >= 0)
                    {
                        int targetIdx = _currentPage * FloorsPerPage + slotPressed;
                        if (targetIdx < glm.FloorSequence.Count) JumpTo(targetIdx);
                    }
                }
            }

            RefreshStatusUI();
        }

        public void SetPage(int page)
        {
            var glm = GameLoopManager.Instance;
            int count = (glm != null && glm.FloorSequence != null) ? glm.FloorSequence.Count : 0;
            _totalPages = Mathf.Max(1, Mathf.CeilToInt(count / (float)FloorsPerPage));
            _currentPage = Mathf.Clamp(page, 0, _totalPages - 1);
            RefreshStatusUI();
        }

        private void SyncPageToCurrentFloor()
        {
            var glm = GameLoopManager.Instance;
            if (glm == null || glm.FloorSequence == null || glm.FloorSequence.Count == 0) return;
            _totalPages = Mathf.Max(1, Mathf.CeilToInt(glm.FloorSequence.Count / (float)FloorsPerPage));
            int floorIdx = Mathf.Clamp(glm.CurrentFloorIndex, 0, glm.FloorSequence.Count - 1);
            _currentPage = Mathf.Clamp(floorIdx / FloorsPerPage, 0, _totalPages - 1);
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
                SyncPageToCurrentFloor();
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

        private void ToggleAdminFlashlightModel()
        {
            var fc = GameLoopManager.Instance?.Flashlight;
            if (fc == null) return;
            fc.ToggleLightFlashlightVariant(playClickAnim: true);
            string label = fc.IsUsingLightFlashlight
                ? "Flashlight Model: THE LIGHT (Act 7 Designator)  [F8]"
                : "Flashlight Model: GUARD CLASSIC  [F8]";
            ShowToast(label);
            Debug.Log($"[AdminShortcut] {label}");
            RefreshStatusUI();
        }

        private void ShowToast(string message)
        {
            if (_toastRoot == null || _toastText == null) return;
            _toastText.text = message;
            _toastRoot.SetActive(true);
            _toastHideAt = Time.unscaledTime + 2.4f;
        }

        private void JumpTo(int index)
        {
            GameLoopManager.Instance?.JumpToFloorPreview(index, keepCursorUnlocked: _isOpen);
            SyncPageToCurrentFloor();
            RefreshStatusUI();
        }

        private void RefreshStatusUI()
        {
            var glm = GameLoopManager.Instance;
            if (glm == null) return;

            var seq = glm.FloorSequence;
            int totalFloors = seq != null ? seq.Count : 0;
            _totalPages = Mathf.Max(1, Mathf.CeilToInt(totalFloors / (float)FloorsPerPage));
            _currentPage = Mathf.Clamp(_currentPage, 0, _totalPages - 1);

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

            int startIdx = _currentPage * FloorsPerPage;
            int endIdx = Mathf.Min(totalFloors, startIdx + FloorsPerPage);
            if (_jumpSectionLabel != null)
            {
                _jumpSectionLabel.text = totalFloors > 0
                    ? $"JUMP TO FLOOR  ·  Page {_currentPage + 1}/{_totalPages}  ({startIdx + 1}–{endIdx} of {totalFloors})  [1–8]"
                    : "JUMP TO FLOOR";
            }

            Color activeCol = new Color(ArtPalette.SignalSafeExit.r * 0.42f, ArtPalette.SignalSafeExit.g * 0.42f, ArtPalette.SignalSafeExit.b * 0.42f, 0.96f);
            Color idleCol = new Color(ArtPalette.WallTrimCharcoal.r, ArtPalette.WallTrimCharcoal.g, ArtPalette.WallTrimCharcoal.b, 0.94f);
            Color emptyCol = new Color(ArtPalette.WallTrimCharcoal.r * 0.55f, ArtPalette.WallTrimCharcoal.g * 0.55f, ArtPalette.WallTrimCharcoal.b * 0.55f, 0.35f);

            for (int s = 0; s < FloorsPerPage; s++)
            {
                var slot = _floorSlots[s];
                if (slot.button == null) continue;
                int floorIdx = startIdx + s;
                bool valid = seq != null && floorIdx < totalFloors && seq[floorIdx] != null;
                slot.button.interactable = valid;
                if (valid)
                {
                    var def = seq[floorIdx];
                    if (slot.label != null) slot.label.text = $"{s + 1}. [{def.floorDisplayCode}] {def.floorTitle}";
                    if (slot.image != null) slot.image.color = (floorIdx == glm.CurrentFloorIndex) ? activeCol : idleCol;
                }
                else
                {
                    if (slot.label != null) slot.label.text = "";
                    if (slot.image != null) slot.image.color = emptyCol;
                }
            }

            Color pageActiveCol = new Color(ArtPalette.WallAccentAero.r * 0.55f, ArtPalette.WallAccentAero.g * 0.55f, ArtPalette.WallAccentAero.b * 0.65f, 0.98f);
            for (int p = 0; p < _pagePillImages.Count; p++)
            {
                if (_pagePillImages[p] != null)
                    _pagePillImages[p].color = (p == _currentPage) ? pageActiveCol : idleCol;
            }
            if (_prevPageBtn != null) _prevPageBtn.interactable = _currentPage > 0;
            if (_nextPageBtn != null) _nextPageBtn.interactable = _currentPage + 1 < _totalPages;

            if (_prevBtn != null) _prevBtn.interactable = glm.CurrentFloorIndex > 0;
            if (_nextBtn != null) _nextBtn.interactable = seq != null && glm.CurrentFloorIndex + 1 < totalFloors;

            if (_flashlightBtnLabel != null)
            {
                bool flashOn = glm.Flashlight != null && glm.Flashlight.IsOn;
                _flashlightBtnLabel.text = flashOn ? "Flashlight: ON  [F]" : "Flashlight: OFF  [F]";
            }

            if (_flashlightModelBtnLabel != null)
            {
                bool isLight = glm.Flashlight != null && glm.Flashlight.IsUsingLightFlashlight;
                _flashlightModelBtnLabel.text = isLight
                    ? "Model: THE LIGHT  [F8]"
                    : "Model: Guard Classic  [F8]";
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

            // 1b. Subtle admin toast pill (above bottom-right badge) for [F8] flashlight model swaps
            _toastRoot = new GameObject("AdminToastPill", typeof(RectTransform), typeof(Image));
            _toastRoot.transform.SetParent(canvasGo.transform, false);
            _toastRoot.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.14f, 0.88f);
            var toastRt = _toastRoot.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(1f, 0f);
            toastRt.anchorMax = new Vector2(1f, 0f);
            toastRt.pivot = new Vector2(1f, 0f);
            toastRt.anchoredPosition = new Vector2(-28f, 74f);
            toastRt.sizeDelta = new Vector2(460f, 38f);
            _toastText = CreateText("ToastLabel", _toastRoot.transform, "", 16, FontStyle.Bold, ArtPalette.UiTextPrimary, TextAnchor.MiddleCenter);
            var ttRt = _toastText.GetComponent<RectTransform>();
            ttRt.anchorMin = Vector2.zero;
            ttRt.anchorMax = Vector2.one;
            ttRt.offsetMin = new Vector2(12f, 0f);
            ttRt.offsetMax = new Vector2(-12f, 0f);
            _toastRoot.SetActive(false);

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

            // Paginated Floor Jump Grid (fixed 4 rows x 2 columns = 8 floors/page -> always compact!)
            _jumpSectionLabel = CreateText("JumpLabel", _panelRoot.transform, "JUMP TO FLOOR", 14, FontStyle.Bold, ArtPalette.WallAccentAero, TextAnchor.LowerLeft);
            _jumpSectionLabel.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            for (int r = 0; r < FloorsPerPage / 2; r++)
            {
                var row = CreateRow($"FloorRow_{r}", _panelRoot.transform, 38f);
                for (int c = 0; c < 2; c++)
                {
                    int slotIdx = r * 2 + c;
                    var btn = CreateButton($"FloorSlot_{slotIdx}", row.transform, "", 14, ArtPalette.WallTrimCharcoal, out Text lbl);
                    lbl.alignment = TextAnchor.MiddleLeft;
                    lbl.resizeTextForBestFit = true;
                    lbl.resizeTextMinSize = 11;
                    lbl.resizeTextMaxSize = 14;
                    btn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    btn.onClick.AddListener(() =>
                    {
                        var m = GameLoopManager.Instance;
                        int target = _currentPage * FloorsPerPage + slotIdx;
                        if (m != null && m.FloorSequence != null && target < m.FloorSequence.Count)
                            JumpTo(target);
                    });
                    _floorSlots[slotIdx] = new FloorSlotUI { button = btn, image = btn.GetComponent<Image>(), label = lbl };
                }
            }

            // Clean Pagination Bar (< [1] [2] [3] [4] >)
            _pagePillImages.Clear();
            var glm = GameLoopManager.Instance;
            int floorCount = (glm != null && glm.FloorSequence != null) ? glm.FloorSequence.Count : 0;
            _totalPages = Mathf.Max(1, Mathf.CeilToInt(floorCount / (float)FloorsPerPage));

            var pageRow = CreateRow("PaginationRow", _panelRoot.transform, 34f);
            _prevPageBtn = CreateButton("PrevPageBtn", pageRow.transform, "< Prev", 14, ArtPalette.WallTrimCharcoal, out _);
            _prevPageBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 88f;
            _prevPageBtn.onClick.AddListener(() => SetPage(_currentPage - 1));

            for (int p = 0; p < _totalPages; p++)
            {
                int pageIndex = p;
                var pill = CreateButton($"PagePill_{p + 1}", pageRow.transform, $"{p + 1}", 14, ArtPalette.WallTrimCharcoal, out _);
                pill.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                pill.onClick.AddListener(() => SetPage(pageIndex));
                _pagePillImages.Add(pill.GetComponent<Image>());
            }

            _nextPageBtn = CreateButton("NextPageBtn", pageRow.transform, "Next >", 14, ArtPalette.WallTrimCharcoal, out _);
            _nextPageBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 88f;
            _nextPageBtn.onClick.AddListener(() => SetPage(_currentPage + 1));

            // Compact Quick Tools (4 tidy 2-column rows — zero vertical sprawl!)
            CreateSectionLabel("ToolsLabel", _panelRoot.transform, "QUICK TOOLS");

            var navRow = CreateRow("NavRow", _panelRoot.transform, 38f);
            _prevBtn = CreateButton("PrevBtn", navRow.transform, "< Prev Floor", 15, ArtPalette.WallTrimCharcoal, out _);
            _prevBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _prevBtn.onClick.AddListener(() =>
            {
                var m = GameLoopManager.Instance;
                if (m != null && m.CurrentFloorIndex > 0) JumpTo(m.CurrentFloorIndex - 1);
            });

            _nextBtn = CreateButton("NextBtn", navRow.transform, "Next Floor >", 15, ArtPalette.WallTrimCharcoal, out _);
            _nextBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _nextBtn.onClick.AddListener(() =>
            {
                var m = GameLoopManager.Instance;
                if (m != null && m.FloorSequence != null && m.CurrentFloorIndex + 1 < m.FloorSequence.Count) JumpTo(m.CurrentFloorIndex + 1);
            });

            var flowRow = CreateRow("FlowRow", _panelRoot.transform, 38f);
            var reloadBtn = CreateButton("ReloadBtn", flowRow.transform, "Reload Floor", 15, ArtPalette.WallTrimCharcoal, out _);
            reloadBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            reloadBtn.onClick.AddListener(() =>
            {
                var m = GameLoopManager.Instance;
                if (m != null) JumpTo(m.CurrentFloorIndex);
            });

            var escapeBtn = CreateButton("EscapeBtn", flowRow.transform, "Last Switch (Fog)", 15, new Color(ArtPalette.SignalDanger.r * 0.45f, ArtPalette.SignalDanger.g * 0.45f, ArtPalette.SignalDanger.b * 0.45f, 0.94f), out _);
            escapeBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            escapeBtn.onClick.AddListener(() =>
            {
                GameLoopManager.Instance?.TriggerAllSwitchesForPreview();
                SetOpen(false);
            });

            var flashRow = CreateRow("FlashlightRow", _panelRoot.transform, 38f);
            var flashBtn = CreateButton("FlashlightBtn", flashRow.transform, "Flashlight: OFF  [F]", 14, ArtPalette.WallTrimCharcoal, out _flashlightBtnLabel);
            flashBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            flashBtn.onClick.AddListener(() =>
            {
                var fc = GameLoopManager.Instance?.Flashlight;
                if (fc != null)
                {
                    fc.SetState(!fc.IsOn, silent: false);
                    RefreshStatusUI();
                }
            });

            var modelBtn = CreateButton("FlashlightModelBtn", flashRow.transform, "Model: Guard Classic  [F8]", 14, new Color(0.18f, 0.28f, 0.34f, 0.96f), out _flashlightModelBtnLabel);
            modelBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.15f;
            modelBtn.onClick.AddListener(ToggleAdminFlashlightModel);

            var elevRow = CreateRow("ElevatorTwistRow", _panelRoot.transform, 36f);
            var addBtn = CreateButton("SpawnStoryBtn", elevRow.transform, "+ Add '?' Button", 14, ArtPalette.WallTrimCharcoal, out _);
            addBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            addBtn.onClick.AddListener(() =>
            {
                var elev = FindFirstObjectByType<ElevatorController>();
                elev?.SpawnStoryFloorButton(999, "?", anomalyPulse: true);
                SetOpen(false);
            });

            var autoBtn = CreateButton("AutoPressBtn", elevRow.transform, "Auto-Press Next", 14, ArtPalette.WallTrimCharcoal, out _);
            autoBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            autoBtn.onClick.AddListener(() =>
            {
                var elev = FindFirstObjectByType<ElevatorController>();
                elev?.TriggerAutoPressStoryButton(0.55f);
                SetOpen(false);
            });

            var hintText = CreateText("Hint", _panelRoot.transform, "[Tab]/[F1]/[`] panel · [Left/Right] pages · [1–8] jump · [F8] Light Flashlight · [Esc] resume", 12, FontStyle.Normal, ArtPalette.UiTextMuted, TextAnchor.MiddleCenter);
            hintText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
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

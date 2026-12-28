using UnityEngine;
using UnityEngine.UI;

namespace AllOfTheLights
{
    /// <summary>
    /// Contextual, proximity-triggered interactive tutorial exclusively for Floor 1 (Linear 5-Switch Tutorial).
    /// Guides the player step-by-step down the corridor with a subtle floating world marker & distance hint,
    /// and smoothly pops up the tactile silver Aero keycap ([WASD], [E], [Ctrl], [F], [Shift]) right when
    /// the player approaches each interactive station!
    /// </summary>
    public class Floor1InteractiveTutorial : MonoBehaviour
    {
        private static readonly Color WarmPlaster  = new Color(0.925f, 0.910f, 0.875f, 1f);
        private static readonly Color MutedPlaster = new Color(0.776f, 0.761f, 0.722f, 1f);
        private static readonly Color InkDark      = new Color(0.102f, 0.133f, 0.149f, 1f);
        private static readonly Color AquaLight    = new Color(0.545f, 0.718f, 0.761f, 1f);
        private static readonly Color EmeraldGlow  = new Color(0.28f, 0.88f, 0.56f, 1f);

        private Canvas _canvas;
        private Font _fontRegular;
        private Font _fontMedium;
        private Font _fontSemiBold;

        // Bottom-center sleek Aero Glass tutorial prompt pill
        private CanvasGroup _pillGroup;
        private RectTransform _pillRect;
        private RectTransform _keycapRect;
        private Image _keycapBg;
        private Text _keycapText;
        private Image _dotImage;
        private Text _instructionText;
        private Text _subText;

        // Subtle world-space projected diamond marker guiding where to walk next
        private CanvasGroup _markerGroup;
        private RectTransform _markerRect;
        private Image _markerDiamond;
        private Text _markerDistText;

        // State tracking for Floor 1 sequential interactive beats
        private bool _active;
        private bool _hasMoved;
        private bool _hasTurnedFlashlightOn;
        private bool _hasTurnedFlashlightOffAfterOn;
        private bool _hasSprintedOnReturn;
        private Vector3 _startPlayerPos;
        private float _movedAccum;

        // Cached Floor 1 references
        private LightSwitch[] _switches;
        private DoorController _officeDoor;
        private DoorController _darkDoor;
        private Transform _shutterTransform;

        // Smooth animation state
        private string _lastKey = "";
        private string _lastTitle = "";
        private float _keyPopScale = 1f;
        private float _pillTargetAlpha;
        private float _markerTargetAlpha;

        public bool IsActiveOnFloor1 => _active;

        public void Initialize(Canvas parentCanvas, Transform uiParent, Font regular, Font medium, Font semiBold)
        {
            _canvas = parentCanvas;
            _fontRegular = regular;
            _fontMedium = medium;
            _fontSemiBold = semiBold;
            BuildUi(uiParent != null ? uiParent : parentCanvas.transform);
        }

        public void OnFloorArrived(FloorDefinitionSO floor)
        {
            var glm = GameLoopManager.Instance;
            bool isF1 = floor != null && floor.floorId == "floor_1" && !floor.isSafeLobby && glm != null && glm.ActiveFloorRoot != null;
            _active = isF1;

            _hasMoved = false;
            _hasTurnedFlashlightOn = false;
            _hasTurnedFlashlightOffAfterOn = false;
            _hasSprintedOnReturn = false;
            _movedAccum = 0f;
            _lastKey = "";
            _lastTitle = "";

            if (!isF1)
            {
                _pillTargetAlpha = 0f;
                _markerTargetAlpha = 0f;
                if (_pillGroup != null) _pillGroup.alpha = 0f;
                if (_markerGroup != null) _markerGroup.alpha = 0f;
                return;
            }

            if (glm.Player != null) _startPlayerPos = glm.Player.transform.position;

            var root = glm.ActiveFloorRoot;
            _switches = root.Switches != null ? root.Switches.ToArray() : new LightSwitch[0];
            _officeDoor = null;
            _darkDoor = null;
            if (root.Doors != null)
            {
                foreach (var d in root.Doors)
                {
                    if (d == null) continue;
                    if (d.name.Contains("Office")) _officeDoor = d;
                    else if (d.name.Contains("DarkRoom")) _darkDoor = d;
                }
            }
            var shutterCore = root.transform.Find("Doors/SecurityRollingShutter_F1/Shutter_SolidCore");
            _shutterTransform = shutterCore != null ? shutterCore : root.transform.Find("Doors/SecurityRollingShutter_F1");
        }

        private FloorInstanceRoot _boundFloorRoot;

        private void Update()
        {
            if (_pillGroup == null || _markerGroup == null) return;

            var glm = GameLoopManager.Instance;
            // Self-sync if Floor 1 loaded before or outside OnFloorArrived event!
            if (glm != null && glm.ActiveFloorRoot != _boundFloorRoot)
            {
                _boundFloorRoot = glm.ActiveFloorRoot;
                OnFloorArrived(glm.CurrentFloor);
            }

            bool hideAll = !_active || glm == null || glm.IsInMainMenu || GameSettingsManager.IsGamePaused ||
                           glm.Player == null || glm.CurrentPhase == FloorPhase.Riding ||
                           glm.CurrentPhase == FloorPhase.Escaped || glm.CurrentPhase == FloorPhase.Dead;

            if (hideAll)
            {
                _pillTargetAlpha = 0f;
                _markerTargetAlpha = 0f;
                FadeSmooth();
                return;
            }

            Vector3 pPos = glm.Player.transform.position;
            if (!_hasMoved)
            {
                float step = Vector3.Distance(new Vector3(pPos.x, 0f, pPos.z), new Vector3(_startPlayerPos.x, 0f, _startPlayerPos.z));
                if (step < 4f) _movedAccum += step;
                _startPlayerPos = pPos;
                if (_movedAccum >= 1.25f) _hasMoved = true;
            }

            if (glm.Flashlight != null)
            {
                if (glm.Flashlight.IsOn) _hasTurnedFlashlightOn = true;
                else if (_hasTurnedFlashlightOn && pPos.x > 10.6f) _hasTurnedFlashlightOffAfterOn = true;
            }

            if (glm.RemainingSwitches == 0 && glm.Player.IsSprinting)
                _hasSprintedOnReturn = true;

            EvaluateCurrentStep(glm, pPos, out string keycap, out string title, out string sub, out Vector3 worldTarget, out bool showMarker, out bool highlightAction);

            if (string.IsNullOrEmpty(title))
            {
                _pillTargetAlpha = 0f;
                _markerTargetAlpha = 0f;
            }
            else
            {
                _pillTargetAlpha = 1f;
                ApplyPromptContent(keycap, title, sub, highlightAction);
                UpdateWorldMarker(worldTarget, pPos, showMarker);
            }

            FadeSmooth();
        }

        private void EvaluateCurrentStep(
            GameLoopManager glm, Vector3 pPos,
            out string keycap, out string title, out string sub,
            out Vector3 worldTarget, out bool showMarker, out bool highlightAction)
        {
            keycap = "";
            title = "";
            sub = "";
            worldTarget = Vector3.zero;
            showMarker = false;
            highlightAction = false;

            LightSwitch sw1 = GetSwitch(0);
            LightSwitch sw2 = GetSwitch(1);
            LightSwitch sw3 = GetSwitch(2);
            LightSwitch sw4 = GetSwitch(3);
            LightSwitch sw5 = GetSwitch(4);

            string moveKey = GameSettingsManager.GetActionPromptLabel(ControlAction.Move);
            string interactKey = GameSettingsManager.GetActionPromptLabel(ControlAction.Interact);
            string crouchKey = GameSettingsManager.GetActionPromptLabel(ControlAction.Crouch);
            string flashKey = GameSettingsManager.GetActionPromptLabel(ControlAction.Flashlight);
            string sprintKey = GameSettingsManager.GetActionPromptLabel(ControlAction.Sprint);
            string crouchVerb = GameSettingsManager.CrouchToggleEnabled ? "Press" : "Hold";
            string sprintVerb = GameSettingsManager.SprintToggleEnabled ? "Press" : "Hold";

            // 1. STEP 1 — Move & Approach Switch 1 -> Popup [E] Flip Switch
            if (sw1 != null && !sw1.IsSwitchedOff)
            {
                worldTarget = sw1.transform.position;
                float dist = HorizontalDist(pPos, worldTarget);
                if (!_hasMoved && dist > 2.8f)
                {
                    keycap = moveKey;
                    title = "Move down the corridor";
                    sub = "Approach the glowing green switch";
                    showMarker = true;
                    highlightAction = true;
                }
                else if (dist > 2.6f)
                {
                    keycap = "";
                    title = "Approach the green switch";
                    sub = $"{dist:F1} m ahead";
                    showMarker = true;
                }
                else
                {
                    keycap = interactKey;
                    title = "Flip Switch Off";
                    sub = $"Aim at the switch and press {interactKey}";
                    showMarker = false;
                    highlightAction = true;
                }
                return;
            }

            // 2. STEP 2 — Approach Closed Glass Office Door -> Popup [E] Open Door
            if (_officeDoor != null && !_officeDoor.IsOpen && sw2 != null && !sw2.IsSwitchedOff)
            {
                worldTarget = _officeDoor.transform.position + Vector3.up * 1.25f;
                float dist = HorizontalDist(pPos, worldTarget);
                if (dist > 2.5f)
                {
                    keycap = "";
                    title = "Approach the closed office door";
                    sub = $"{dist:F1} m ahead";
                    showMarker = true;
                }
                else
                {
                    keycap = interactKey;
                    title = "Open Door";
                    sub = $"Press {interactKey} to enter the office";
                    showMarker = false;
                    highlightAction = true;
                }
                return;
            }

            // 2b. Flip Switch 2 inside Security Office
            if (sw2 != null && !sw2.IsSwitchedOff)
            {
                worldTarget = sw2.transform.position;
                float dist = HorizontalDist(pPos, worldTarget);
                if (dist > 2.5f)
                {
                    keycap = "";
                    title = "Approach the office switch";
                    sub = $"{dist:F1} m ahead";
                    showMarker = true;
                }
                else
                {
                    keycap = interactKey;
                    title = "Flip Switch Off";
                    sub = "";
                    showMarker = false;
                    highlightAction = true;
                }
                return;
            }

            // 3. STEP 3 — Approach Half-Lowered Security Rolling Shutter -> Popup [Ctrl] Crouch
            Vector3 shutterPos = (_shutterTransform != null && _shutterTransform.name == "Shutter_SolidCore")
                ? new Vector3(_shutterTransform.position.x, 0.85f, _shutterTransform.position.z)
                : (glm.ActiveFloorRoot != null ? glm.ActiveFloorRoot.transform.TransformPoint(new Vector3(7.25f, 0.85f, -6.0f)) : new Vector3(7.25f, 0.85f, -6.0f));
            if (sw3 != null && !sw3.IsSwitchedOff && pPos.x < shutterPos.x + 0.45f)
            {
                worldTarget = shutterPos;
                float dist = HorizontalDist(pPos, worldTarget);
                if (dist > 2.9f)
                {
                    keycap = "";
                    title = "Approach the lowered security shutter";
                    sub = $"{dist:F1} m ahead";
                    showMarker = true;
                }
                else
                {
                    keycap = crouchKey;
                    title = "Crouch Underneath";
                    sub = $"{crouchVerb} {crouchKey} to pass under the shutter";
                    showMarker = false;
                    highlightAction = true;
                }
                return;
            }

            // 3b. Flip Switch 3 beyond Shutter
            if (sw3 != null && !sw3.IsSwitchedOff)
            {
                worldTarget = sw3.transform.position;
                float dist = HorizontalDist(pPos, worldTarget);
                if (dist > 2.5f)
                {
                    keycap = "";
                    title = "Approach the passage switch";
                    sub = $"{dist:F1} m ahead";
                    showMarker = true;
                }
                else
                {
                    keycap = interactKey;
                    title = "Flip Switch Off";
                    sub = "";
                    showMarker = false;
                    highlightAction = true;
                }
                return;
            }

            // 4. STEP 4 — Open Dark Room Door -> Flashlight ON [F] -> Switch 4 -> Flashlight OFF [F]
            if (_darkDoor != null && !_darkDoor.IsOpen && sw4 != null && !sw4.IsSwitchedOff)
            {
                worldTarget = _darkDoor.transform.position + Vector3.up * 1.25f;
                float dist = HorizontalDist(pPos, worldTarget);
                if (dist > 2.5f)
                {
                    keycap = "";
                    title = "Approach the dark room door";
                    sub = $"{dist:F1} m ahead";
                    showMarker = true;
                }
                else
                {
                    keycap = interactKey;
                    title = "Open Door";
                    sub = "";
                    showMarker = false;
                    highlightAction = true;
                }
                return;
            }

            if (sw4 != null && !sw4.IsSwitchedOff)
            {
                if (glm.Flashlight != null && !glm.Flashlight.IsOn && !_hasTurnedFlashlightOn)
                {
                    keycap = flashKey;
                    title = "Turn On Flashlight";
                    sub = $"It's dark ahead — press {flashKey} to illuminate the room";
                    showMarker = false;
                    highlightAction = true;
                    return;
                }

                worldTarget = sw4.transform.position;
                float dist = HorizontalDist(pPos, worldTarget);
                if (dist > 2.5f)
                {
                    keycap = "";
                    title = "Find the switch in the dark room";
                    sub = $"{dist:F1} m ahead";
                    showMarker = true;
                }
                else
                {
                    keycap = interactKey;
                    title = "Flip Switch Off";
                    sub = "";
                    showMarker = false;
                    highlightAction = true;
                }
                return;
            }

            // After Switch 4 is flipped: invite turning Flashlight OFF when entering the bright Electrical Bay (non-blocking!)
            if (glm.Flashlight != null && glm.Flashlight.IsOn && !_hasTurnedFlashlightOffAfterOn && sw5 != null && !sw5.IsSwitchedOff)
            {
                keycap = flashKey;
                title = "Turn Off Flashlight";
                sub = $"Bright room ahead — press {flashKey} to toggle flashlight off";
                showMarker = false;
                highlightAction = true;
                return;
            }

            // 5. STEP 5 — Final Switch 5 in Electrical Bay
            if (sw5 != null && !sw5.IsSwitchedOff)
            {
                worldTarget = sw5.transform.position;
                float dist = HorizontalDist(pPos, worldTarget);
                if (dist > 2.6f)
                {
                    keycap = "";
                    title = "Approach the final switch";
                    sub = $"{dist:F1} m ahead";
                    showMarker = true;
                }
                else
                {
                    keycap = interactKey;
                    title = "Flip Final Switch";
                    sub = "Turns off all floor lights";
                    showMarker = false;
                    highlightAction = true;
                }
                return;
            }

            // 6. STEP 6 — Return to Elevator (Popup [Shift] Sprint!)
            if (glm.RemainingSwitches == 0)
            {
                worldTarget = new Vector3(-13.4f, 1.45f, -6.0f);
                float dist = HorizontalDist(pPos, worldTarget);
                if (dist > 3.2f)
                {
                    keycap = _hasSprintedOnReturn ? "" : sprintKey;
                    title = _hasSprintedOnReturn ? "Return to the Elevator" : $"{sprintVerb} {sprintKey} to Sprint";
                    sub = $"Elevator {dist:F0} m West — follow the green EXIT signs";
                    showMarker = true;
                    highlightAction = !_hasSprintedOnReturn;
                }
            }
        }

        private void ApplyPromptContent(string keycap, string title, string sub, bool highlightAction)
        {
            bool changedKey = keycap != _lastKey;
            bool changedTitle = title != _lastTitle;
            _lastKey = keycap;
            _lastTitle = title;

            if (changedKey && !string.IsNullOrEmpty(keycap))
                _keyPopScale = 1.24f;

            bool hasKey = !string.IsNullOrEmpty(keycap);
            _keycapRect.gameObject.SetActive(hasKey);
            _dotImage.gameObject.SetActive(!hasKey);

            if (hasKey)
            {
                _keycapText.text = keycap;
                float kw = keycap.Length >= 4 ? 58f : (keycap.Length >= 3 ? 46f : 32f);
                _keycapRect.sizeDelta = new Vector2(kw, 30f);
                float leftPad = kw + 28f;
                _instructionText.rectTransform.offsetMin = new Vector2(leftPad, _instructionText.rectTransform.offsetMin.y);
                _subText.rectTransform.offsetMin = new Vector2(leftPad, _subText.rectTransform.offsetMin.y);
            }
            else
            {
                _instructionText.rectTransform.offsetMin = new Vector2(36f, _instructionText.rectTransform.offsetMin.y);
                _subText.rectTransform.offsetMin = new Vector2(36f, _subText.rectTransform.offsetMin.y);
            }

            if (changedTitle || changedKey)
            {
                _instructionText.text = title;
                _instructionText.color = highlightAction ? WarmPlaster : MutedPlaster;
            }

            bool hasSub = !string.IsNullOrEmpty(sub);
            _subText.gameObject.SetActive(hasSub);
            if (hasSub)
                _subText.text = sub;

            float targetH = hasSub ? 62f : 46f;
            _pillRect.sizeDelta = new Vector2(390f, targetH);
            float titleY = hasSub ? 9f : 0f;
            var tr = _instructionText.rectTransform;
            tr.anchoredPosition = new Vector2(tr.anchoredPosition.x, titleY);
            _dotImage.color = highlightAction ? EmeraldGlow : AquaLight;
        }

        private void UpdateWorldMarker(Vector3 worldPos, Vector3 playerPos, bool visible)
        {
            if (!visible)
            {
                _markerTargetAlpha = 0f;
                return;
            }

            var cam = Camera.main;
            if (cam == null) { _markerTargetAlpha = 0f; return; }

            Vector3 vp = cam.WorldToViewportPoint(worldPos + Vector3.up * 0.28f);
            if (vp.z <= 0.25f)
            {
                _markerTargetAlpha = 0f;
                return;
            }

            // Clamp smoothly inside viewport margins so subtle cue never goes offscreen
            float cx = Mathf.Clamp(vp.x, 0.08f, 0.92f);
            float cy = Mathf.Clamp(vp.y, 0.14f, 0.88f);
            RectTransform canvasRect = _canvas.GetComponent<RectTransform>();
            Vector2 sz = canvasRect.rect.size;
            _markerRect.anchoredPosition = new Vector2((cx - 0.5f) * sz.x, (cy - 0.5f) * sz.y);

            float pulse = 1f + 0.10f * Mathf.Sin(Time.unscaledTime * 4.2f);
            _markerDiamond.rectTransform.localScale = Vector3.one * pulse;

            float dist = HorizontalDist(playerPos, worldPos);
            _markerDistText.text = $"{dist:F1}m";
            _markerTargetAlpha = 0.86f;
        }

        private void FadeSmooth()
        {
            float dt = Time.unscaledDeltaTime;
            _pillGroup.alpha = Mathf.MoveTowards(_pillGroup.alpha, _pillTargetAlpha, dt * 5.2f);
            _markerGroup.alpha = Mathf.MoveTowards(_markerGroup.alpha, _markerTargetAlpha, dt * 6.0f);

            if (_keyPopScale > 1.001f)
            {
                _keyPopScale = Mathf.Lerp(_keyPopScale, 1f, dt * 14f);
                _keycapRect.localScale = Vector3.one * _keyPopScale;
            }
            else
            {
                _keycapRect.localScale = Vector3.one;
            }
        }

        private LightSwitch GetSwitch(int idx)
        {
            return (_switches != null && idx >= 0 && idx < _switches.Length) ? _switches[idx] : null;
        }

        private static float HorizontalDist(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void BuildUi(Transform uiParent)
        {
            // 1. World-Space Projected Subtle Waypoint Diamond
            var mkGo = new GameObject("Floor1TutorialMarker", typeof(RectTransform), typeof(CanvasGroup));
            mkGo.transform.SetParent(uiParent, false);
            _markerRect = mkGo.GetComponent<RectTransform>();
            _markerRect.anchorMin = _markerRect.anchorMax = new Vector2(0.5f, 0.5f);
            _markerRect.sizeDelta = new Vector2(54f, 44f);
            _markerGroup = mkGo.GetComponent<CanvasGroup>();
            _markerGroup.alpha = 0f;
            _markerGroup.blocksRaycasts = false;

            var dmGo = new GameObject("Diamond", typeof(RectTransform), typeof(Image));
            dmGo.transform.SetParent(mkGo.transform, false);
            _markerDiamond = dmGo.GetComponent<Image>();
            _markerDiamond.sprite = AeroUiSprites.SoftCircle;
            _markerDiamond.color = new Color(EmeraldGlow.r, EmeraldGlow.g, EmeraldGlow.b, 0.92f);
            _markerDiamond.raycastTarget = false;
            _markerDiamond.rectTransform.anchorMin = _markerDiamond.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _markerDiamond.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            _markerDiamond.rectTransform.sizeDelta = new Vector2(12f, 12f);

            var dtGo = new GameObject("Dist", typeof(RectTransform), typeof(Text), typeof(Shadow));
            dtGo.transform.SetParent(mkGo.transform, false);
            _markerDistText = dtGo.GetComponent<Text>();
            _markerDistText.font = _fontMedium;
            _markerDistText.fontSize = 11;
            _markerDistText.color = WarmPlaster;
            _markerDistText.alignment = TextAnchor.MiddleCenter;
            _markerDistText.raycastTarget = false;
            _markerDistText.rectTransform.anchorMin = _markerDistText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _markerDistText.rectTransform.anchoredPosition = new Vector2(0f, -9f);
            _markerDistText.rectTransform.sizeDelta = new Vector2(54f, 18f);

            // 2. Bottom-Center Sleek Aero Satin Interactive Tutorial Popup Pill
            var pillGo = new GameObject("Floor1InteractivePill", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            pillGo.transform.SetParent(uiParent, false);
            var pillImg = pillGo.GetComponent<Image>();
            pillImg.sprite = AeroUiSprites.GlassPanel;
            pillImg.type = Image.Type.Sliced;
            pillImg.raycastTarget = false;
            _pillRect = pillGo.GetComponent<RectTransform>();
            // Place cleanly at top-center so it NEVER overlaps CoreLoopHUD's bottom-center [E] interact capsule!
            _pillRect.anchorMin = _pillRect.anchorMax = new Vector2(0.5f, 1f);
            _pillRect.pivot = new Vector2(0.5f, 1f);
            _pillRect.anchoredPosition = new Vector2(0f, -44f);
            _pillRect.sizeDelta = new Vector2(390f, 62f);
            _pillGroup = pillGo.GetComponent<CanvasGroup>();
            _pillGroup.alpha = 0f;
            _pillGroup.blocksRaycasts = false;

            // Tactile Silver Keycap Badge (hidden when guiding from afar; pops in when player approaches!)
            var kcGo = new GameObject("Keycap", typeof(RectTransform), typeof(Image));
            kcGo.transform.SetParent(pillGo.transform, false);
            _keycapBg = kcGo.GetComponent<Image>();
            _keycapBg.sprite = AeroUiSprites.Keycap;
            _keycapBg.type = Image.Type.Sliced;
            _keycapBg.raycastTarget = false;
            _keycapRect = kcGo.GetComponent<RectTransform>();
            _keycapRect.anchorMin = _keycapRect.anchorMax = new Vector2(0f, 0.5f);
            _keycapRect.pivot = new Vector2(0f, 0.5f);
            _keycapRect.anchoredPosition = new Vector2(16f, 0f);
            _keycapRect.sizeDelta = new Vector2(34f, 30f);

            var ktGo = new GameObject("KeyText", typeof(RectTransform), typeof(Text));
            ktGo.transform.SetParent(kcGo.transform, false);
            _keycapText = ktGo.GetComponent<Text>();
            _keycapText.font = _fontSemiBold;
            _keycapText.fontSize = 13;
            _keycapText.color = InkDark;
            _keycapText.alignment = TextAnchor.MiddleCenter;
            _keycapText.raycastTarget = false;
            _keycapText.rectTransform.anchorMin = Vector2.zero;
            _keycapText.rectTransform.anchorMax = Vector2.one;
            _keycapText.rectTransform.offsetMin = Vector2.zero;
            _keycapText.rectTransform.offsetMax = Vector2.zero;

            // Soft guidance dot (shown while walking toward objective before keycap pops up)
            var dotGo = new GameObject("GuideDot", typeof(RectTransform), typeof(Image));
            dotGo.transform.SetParent(pillGo.transform, false);
            _dotImage = dotGo.GetComponent<Image>();
            _dotImage.sprite = AeroUiSprites.SoftCircle;
            _dotImage.color = AquaLight;
            _dotImage.raycastTarget = false;
            _dotImage.rectTransform.anchorMin = _dotImage.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _dotImage.rectTransform.anchoredPosition = new Vector2(20f, 0f);
            _dotImage.rectTransform.sizeDelta = new Vector2(10f, 10f);

            // Primary action title
            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text), typeof(Shadow));
            titleGo.transform.SetParent(pillGo.transform, false);
            _instructionText = titleGo.GetComponent<Text>();
            _instructionText.font = _fontMedium;
            _instructionText.fontSize = 15;
            _instructionText.color = WarmPlaster;
            _instructionText.alignment = TextAnchor.MiddleLeft;
            _instructionText.raycastTarget = false;
            var tr = _instructionText.rectTransform;
            tr.anchorMin = new Vector2(0f, 0.5f);
            tr.anchorMax = new Vector2(1f, 0.5f);
            tr.pivot = new Vector2(0.5f, 0.5f);
            tr.anchoredPosition = new Vector2(0f, 9f);
            tr.offsetMin = new Vector2(62f, tr.offsetMin.y);
            tr.offsetMax = new Vector2(-16f, tr.offsetMax.y);
            tr.sizeDelta = new Vector2(tr.sizeDelta.x, 22f);

            // Subtle secondary hint line
            var subGo = new GameObject("Sub", typeof(RectTransform), typeof(Text));
            subGo.transform.SetParent(pillGo.transform, false);
            _subText = subGo.GetComponent<Text>();
            _subText.font = _fontRegular;
            _subText.fontSize = 12;
            _subText.color = MutedPlaster;
            _subText.alignment = TextAnchor.MiddleLeft;
            _subText.raycastTarget = false;
            var sr = _subText.rectTransform;
            sr.anchorMin = new Vector2(0f, 0.5f);
            sr.anchorMax = new Vector2(1f, 0.5f);
            sr.pivot = new Vector2(0.5f, 0.5f);
            sr.anchoredPosition = new Vector2(0f, -11f);
            sr.offsetMin = new Vector2(62f, sr.offsetMin.y);
            sr.offsetMax = new Vector2(-16f, sr.offsetMax.y);
            sr.sizeDelta = new Vector2(sr.sizeDelta.x, 18f);
        }
    }
}

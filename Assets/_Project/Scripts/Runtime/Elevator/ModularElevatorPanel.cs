using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace AllOfTheLights
{
    /// <summary>
    /// Builds and dynamically expands the Car Operating Panel (COP) using the uploaded
    /// modular brushed-steel OBJ meshes (Panel_TopCap, Panel_RowSegment, Panel_BottomCap,
    /// Button_Bezel, Button_Cap_Pressable).
    /// Supports runtime story twists: suddenly expanding downward to spawn new floor buttons (e.g. "?", "13", "B1").
    /// </summary>
    public class ModularElevatorPanel : MonoBehaviour
    {
        public struct ButtonEntry
        {
            public int floorIndex;
            public string label;
        }

        [Header("Uploaded Modular Meshes")]
        [SerializeField] private Mesh topCapMesh;
        [SerializeField] private Mesh rowSegmentMesh;
        [SerializeField] private Mesh bottomCapMesh;
        [SerializeField] private Mesh bezelMesh;
        [SerializeField] private Mesh capMesh;

        [Header("Materials")]
        [SerializeField] private Material panelSteelMat;
        [SerializeField] private Material chromeBezelMat;
        [SerializeField] private Material buttonCapMat;
        [SerializeField] private Material ledRingMat;
        [SerializeField] private Material darkBackingMat;

        [Header("Layout Metrics (Matches Uploaded OBJs in Meters)")]
        [SerializeField] private int columns = 2;
        [SerializeField] private float rowHeight = 0.056f;
        [SerializeField] private float columnSpacing = 0.072f;
        [SerializeField] private float panelFrontZ = 0.012f;

        [Header("Runtime Containers")]
        [SerializeField] private Transform floorSectionRoot;
        [SerializeField] private Transform serviceSectionRoot;
        [SerializeField] private Transform topCapInstance;
        [SerializeField] private Transform bottomCapInstance;
        [SerializeField] private Renderer statusStripRenderer;
        [SerializeField] private ElevatorController elevator;

        [SerializeField] private List<GameObject> spawnedSegments = new List<GameObject>();
        [SerializeField] private List<ElevatorButton> floorButtons = new List<ElevatorButton>();
        [SerializeField] private List<ElevatorButton> serviceButtons = new List<ElevatorButton>();

        private int _initialButtonCount;
        private readonly List<int> _initialFloorIndices = new List<int>();
        private readonly List<string> _originalFloorLabels = new List<string>();
        private ElevatorWildcardTrigger _wildcardTrigger;
        private BoxCollider _wildcardCollider;
        private bool _wildcardActive;
        private int _lastWildcardBtnIndex = -1;
        private MaterialPropertyBlock _statusMpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public IReadOnlyList<ElevatorButton> FloorButtons => floorButtons;
        public IReadOnlyList<ElevatorButton> ServiceButtons => serviceButtons;
        public bool IsWildcardActive => _wildcardActive;

        public void ConfigureAssets(
            ElevatorController elev,
            Mesh topCap,
            Mesh rowSeg,
            Mesh botCap,
            Mesh bezel,
            Mesh cap,
            Material steelMat,
            Material chromeMat,
            Material capMat,
            Material ringMat,
            Material darkMat,
            Transform floorRoot,
            Transform serviceRoot,
            Renderer statusStrip)
        {
            elevator = elev;
            topCapMesh = topCap;
            rowSegmentMesh = rowSeg;
            bottomCapMesh = botCap;
            bezelMesh = bezel;
            capMesh = cap;
            panelSteelMat = steelMat;
            chromeBezelMat = chromeMat;
            buttonCapMat = capMat;
            ledRingMat = ringMat;
            darkBackingMat = darkMat;
            floorSectionRoot = floorRoot;
            serviceSectionRoot = serviceRoot;
            statusStripRenderer = statusStrip;
        }

        private void Awake()
        {
            _statusMpb = new MaterialPropertyBlock();
            _initialButtonCount = floorButtons.Count;
            _initialFloorIndices.Clear();
            _originalFloorLabels.Clear();
            for (int i = 0; i < floorButtons.Count; i++)
            {
                if (floorButtons[i] != null)
                {
                    _initialFloorIndices.Add(floorButtons[i].FloorIndex);
                    _originalFloorLabels.Add(floorButtons[i].ButtonLabel);
                }
            }
            EnsureWildcardTrigger();
            if (_wildcardCollider != null) _wildcardCollider.enabled = false;
        }

        private void EnsureWildcardTrigger()
        {
            if (_wildcardTrigger != null && _wildcardCollider != null) return;
            Transform existing = transform.Find("WildcardPanelTrigger");
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject("WildcardPanelTrigger");
                go.transform.SetParent(transform, false);
            }

            int rows = Mathf.Max(1, Mathf.CeilToInt(floorButtons.Count / (float)columns));
            float totalW = columns * columnSpacing + 0.012f;
            float totalH = rows * rowHeight + 0.012f;
            float centerY = -((rows - 1) * rowHeight) * 0.5f;

            go.transform.localPosition = new Vector3(0f, centerY, panelFrontZ + 0.008f);
            go.transform.localRotation = Quaternion.identity;

            _wildcardCollider = go.GetComponent<BoxCollider>();
            if (_wildcardCollider == null) _wildcardCollider = go.AddComponent<BoxCollider>();
            _wildcardCollider.center = Vector3.zero;
            _wildcardCollider.size = new Vector3(totalW, totalH, 0.022f);

            _wildcardTrigger = go.GetComponent<ElevatorWildcardTrigger>();
            if (_wildcardTrigger == null) _wildcardTrigger = go.AddComponent<ElevatorWildcardTrigger>();
            _wildcardTrigger.Configure(elevator, this);
        }

        /// <summary>
        /// Transforms all existing floor buttons into "?" with ONE single large clickable trigger
        /// (no extra rows or buttons added!). Restores original L, 1..9 labels when turned off.
        /// </summary>
        public void SetWildcardQuestionMode(bool active, bool unlocked, bool jammed)
        {
            _wildcardActive = active;
            EnsureWildcardTrigger();

            for (int i = 0; i < floorButtons.Count; i++)
            {
                var btn = floorButtons[i];
                if (btn == null) continue;

                var col = btn.GetComponent<BoxCollider>();
                if (col != null) col.enabled = !active;

                if (active)
                {
                    btn.SetLabel("?");
                    if (jammed)
                        btn.SetButtonState(ElevatorButtonState.TargetAnomaly);
                    else if (unlocked)
                        btn.SetButtonState(ElevatorButtonState.TargetAnomaly);
                    else
                        btn.SetButtonState(ElevatorButtonState.Idle);
                }
                else
                {
                    if (i < _originalFloorLabels.Count)
                        btn.SetLabel(_originalFloorLabels[i]);
                }
            }

            if (_wildcardCollider != null)
                _wildcardCollider.enabled = active;
        }

        public void AnimateWildcardPressRandom()
        {
            if (floorButtons == null || floorButtons.Count == 0) return;

            int chosenIdx = Random.Range(0, floorButtons.Count);
            if (floorButtons.Count > 1 && chosenIdx == _lastWildcardBtnIndex)
                chosenIdx = (chosenIdx + Random.Range(1, floorButtons.Count)) % floorButtons.Count;
            _lastWildcardBtnIndex = chosenIdx;

            for (int i = 0; i < floorButtons.Count; i++)
            {
                var btn = floorButtons[i];
                if (btn == null) continue;
                if (i == chosenIdx)
                {
                    btn.SetButtonState(ElevatorButtonState.Pressed, latchedDown: true);
                    btn.AnimatePress(holdDown: true, isAutoPress: true);
                }
                else
                {
                    btn.SetButtonState(ElevatorButtonState.Idle, latchedDown: false);
                }
            }
        }

        public void AnimateWildcardPressAll()
        {
            AnimateWildcardPressRandom();
        }

        public void BuildInitialGrid(List<ButtonEntry> initialFloors, bool includeServiceButtons = true)
        {
            ClearFloorGrid();

            if (floorSectionRoot == null)
            {
                var go = new GameObject("FloorGrid");
                go.transform.SetParent(transform, false);
                floorSectionRoot = go.transform;
            }

            int count = initialFloors != null ? initialFloors.Count : 0;
            int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)columns));

            // 1. Top Cap sits directly above Row 0
            var topGo = SpawnMeshPart("Panel_TopCap", floorSectionRoot, topCapMesh, panelSteelMat,
                new Vector3(0f, rowHeight * 0.5f, 0f), castShadows: false);
            topCapInstance = topGo.transform;

            // 2. Repeatable 2-column Row Segments + individual pressable buttons
            for (int r = 0; r < rows; r++)
            {
                float rowY = -r * rowHeight;
                var seg = SpawnMeshPart($"Panel_RowSegment_{r:00}", floorSectionRoot, rowSegmentMesh, panelSteelMat,
                    new Vector3(0f, rowY, 0f), castShadows: false);
                spawnedSegments.Add(seg);
            }

            for (int i = 0; i < count; i++)
            {
                var btn = SpawnButtonInternal(
                    floorSectionRoot,
                    i,
                    ElevatorButtonRole.FloorSelect,
                    initialFloors[i].floorIndex,
                    initialFloors[i].label);
                floorButtons.Add(btn);
            }

            // 3. Bottom Cap sits flush under the last row
            float bottomY = -((rows - 1) * rowHeight + rowHeight * 0.5f);
            var botGo = SpawnMeshPart("Panel_BottomCap", floorSectionRoot, bottomCapMesh, panelSteelMat,
                new Vector3(0f, bottomY, 0f), castShadows: false);
            bottomCapInstance = botGo.transform;

            // 4. Optional utility row (OPEN / CLOSE / ALARM) mounted cleanly below the dynamic floor grid
            if (includeServiceButtons)
            {
                BuildServiceButtons();
                PositionServiceSection(rows);
            }

            _initialButtonCount = floorButtons.Count;
            _initialFloorIndices.Clear();
            for (int i = 0; i < floorButtons.Count; i++)
                _initialFloorIndices.Add(floorButtons[i].FloorIndex);
        }

        private void BuildServiceButtons()
        {
            if (serviceSectionRoot == null)
            {
                var go = new GameObject("ServiceRow");
                go.transform.SetParent(transform, false);
                serviceSectionRoot = go.transform;
            }
            ClearChildren(serviceSectionRoot);
            serviceButtons.Clear();

            // Compact steel mounting strip with 2 crisp rows: [◀▶ OPEN] [▶◀ CLOSE] and centered [BELL ALARM]
            SpawnMeshPart("Service_TopCap", serviceSectionRoot, topCapMesh, panelSteelMat,
                new Vector3(0f, rowHeight * 0.5f, 0f), castShadows: false);
            SpawnMeshPart("Service_Row_0", serviceSectionRoot, rowSegmentMesh, panelSteelMat,
                new Vector3(0f, 0f, 0f), castShadows: false);
            SpawnMeshPart("Service_Row_1", serviceSectionRoot, rowSegmentMesh, panelSteelMat,
                new Vector3(0f, -rowHeight, 0f), castShadows: false);
            SpawnMeshPart("Service_BottomCap", serviceSectionRoot, bottomCapMesh, panelSteelMat,
                new Vector3(0f, -rowHeight * 1.5f, 0f), castShadows: false);

            var openBtn = SpawnButtonAt(serviceSectionRoot, "Btn_DoorOpen", ElevatorButtonRole.DoorOpen, -1, "◄►",
                new Vector3(columnSpacing * 0.5f, 0f, panelFrontZ));
            var closeBtn = SpawnButtonAt(serviceSectionRoot, "Btn_DoorClose", ElevatorButtonRole.DoorClose, -1, "►◄",
                new Vector3(-columnSpacing * 0.5f, 0f, panelFrontZ));
            var alarmBtn = SpawnButtonAt(serviceSectionRoot, "Btn_Alarm", ElevatorButtonRole.Alarm, -1, "!",
                new Vector3(0f, -rowHeight, panelFrontZ));

            serviceButtons.Add(openBtn);
            serviceButtons.Add(closeBtn);
            serviceButtons.Add(alarmBtn);
        }

        private void PositionServiceSection(int floorRows)
        {
            if (serviceSectionRoot == null) return;
            // Panel_BottomCap ends at -(floorRows * rowHeight); Service_TopCap top extends +rowHeight above serviceY.
            // Place cleanly below with a crisp 0.014m recessed seam gap so they NEVER overlap even after dynamic row expansion!
            float bottomOfFloorGrid = -floorRows * rowHeight;
            serviceSectionRoot.localPosition = new Vector3(0f, bottomOfFloorGrid - rowHeight - 0.014f, 0f);
        }

        /// <summary>
        /// Dynamically adds a brand-new floor button at runtime (expanding the steel panel downward if needed!).
        /// Ideal for horror story twists ("floor 13", "?", "B1" suddenly appearing on the panel).
        /// </summary>
        public ElevatorButton AddDynamicFloorButton(int targetFloorIndex, string customLabel, bool anomalyPulse = true, bool playSfx = true)
        {
            // Avoid duplicating if already present
            var existing = FindButtonForFloor(targetFloorIndex);
            if (existing != null)
            {
                existing.SetLabel(customLabel);
                existing.SetButtonState(anomalyPulse ? ElevatorButtonState.TargetAnomaly : ElevatorButtonState.TargetReady);
                return existing;
            }

            int slotIndex = floorButtons.Count;
            int neededRows = Mathf.CeilToInt((slotIndex + 1) / (float)columns);
            int currentRows = spawnedSegments.Count;

            if (neededRows > currentRows)
            {
                float newRowY = -currentRows * rowHeight;
                var seg = SpawnMeshPart($"Panel_RowSegment_{currentRows:00}", floorSectionRoot, rowSegmentMesh, panelSteelMat,
                    new Vector3(0f, newRowY, 0f), castShadows: false);
                spawnedSegments.Add(seg);

                if (bottomCapInstance != null)
                {
                    float bottomY = -((neededRows - 1) * rowHeight + rowHeight * 0.5f);
                    bottomCapInstance.localPosition = new Vector3(0f, bottomY, 0f);
                }

                PositionServiceSection(neededRows);
            }

            var btn = SpawnButtonInternal(floorSectionRoot, slotIndex, ElevatorButtonRole.FloorSelect, targetFloorIndex, customLabel);
            btn.SetButtonState(anomalyPulse ? ElevatorButtonState.TargetAnomaly : ElevatorButtonState.TargetReady);
            floorButtons.Add(btn);

            if (playSfx)
                ProceduralAudioBank.PlayElevatorPanelExpand(transform.position);

            return btn;
        }

        /// <summary>
        /// Resets dynamically spawned story buttons back to the initial panel layout (e.g. on [Tab] jump or restart).
        /// </summary>
        public void ResetDynamicButtons()
        {
            if (_initialButtonCount <= 0 || floorButtons.Count <= _initialButtonCount) return;

            for (int i = floorButtons.Count - 1; i >= _initialButtonCount; i--)
            {
                var btn = floorButtons[i];
                if (btn != null)
                {
                    if (Application.isPlaying) Destroy(btn.gameObject);
                    else DestroyImmediate(btn.gameObject);
                }
                floorButtons.RemoveAt(i);
            }

            int baseRows = Mathf.Max(1, Mathf.CeilToInt(_initialButtonCount / (float)columns));
            for (int r = spawnedSegments.Count - 1; r >= baseRows; r--)
            {
                var seg = spawnedSegments[r];
                if (seg != null)
                {
                    if (Application.isPlaying) Destroy(seg);
                    else DestroyImmediate(seg);
                }
                spawnedSegments.RemoveAt(r);
            }

            if (bottomCapInstance != null)
            {
                float bottomY = -((baseRows - 1) * rowHeight + rowHeight * 0.5f);
                bottomCapInstance.localPosition = new Vector3(0f, bottomY, 0f);
            }
            PositionServiceSection(baseRows);
        }

        public ElevatorButton FindButtonForFloor(int floorIndex)
        {
            for (int i = 0; i < floorButtons.Count; i++)
            {
                if (floorButtons[i] != null && floorButtons[i].FloorIndex == floorIndex)
                    return floorButtons[i];
            }
            return null;
        }

        public void SetPanelUnlockedVisual(bool unlocked, bool anomalyMode = false)
        {
            if (statusStripRenderer == null) return;
            if (_statusMpb == null) _statusMpb = new MaterialPropertyBlock();

            Color col = !unlocked
                ? ArtPalette.SignalDanger
                : (anomalyMode ? ArtPalette.ElevatorButtonAlert : ArtPalette.ElevatorButtonAmber);
            statusStripRenderer.GetPropertyBlock(_statusMpb);
            _statusMpb.SetColor(BaseColorId, col);
            _statusMpb.SetColor(EmissionColorId, col * (unlocked ? 2.1f : 1.15f));
            statusStripRenderer.SetPropertyBlock(_statusMpb);
        }

        private ElevatorButton SpawnButtonInternal(Transform parent, int slotIndex, ElevatorButtonRole role, int targetFloorIndex, string label)
        {
            int row = slotIndex / columns;
            int col = slotIndex % columns;
            // Panel faces -X into cabin (local +X points LEFT from player's POV), so negate X for natural left-to-right reading (L | 1, 2 | 3, ...)
            float xOffset = -((col - (columns - 1) * 0.5f) * columnSpacing);
            float yOffset = -row * rowHeight;
            return SpawnButtonAt(parent, $"ElevBtn_{label}_{slotIndex:00}", role, targetFloorIndex, label,
                new Vector3(xOffset, yOffset, panelFrontZ));
        }

        private ElevatorButton SpawnButtonAt(Transform parent, string name, ElevatorButtonRole role, int targetFloorIndex, string label, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;

            // Generous tactile box collider strictly covering this single button bezel (no overlap with neighbors!)
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0f, 0.004f);
            col.size = new Vector3(0.048f, 0.048f, 0.014f);

            // 1. Static chrome outer bezel (uploaded OBJ)
            SpawnMeshPart("Button_Bezel", go.transform, bezelMesh, chromeBezelMat, Vector3.zero, castShadows: false);

            // 2. Subtle recessed LED halo ring sitting neatly between bezel and pressable cap
            var ringGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ringGo.name = "Button_LedRing";
            ringGo.transform.SetParent(go.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0f, 0.0022f);
            ringGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ringGo.transform.localScale = new Vector3(0.0365f, 0.0018f, 0.0365f);
            var ringRend = ringGo.GetComponent<Renderer>();
            ringRend.sharedMaterial = ledRingMat;
            ringRend.shadowCastingMode = ShadowCastingMode.Off;
            RemoveColliderImmediate(ringGo);

            // 3. Movable pressable tactile button cap (uploaded OBJ)
            var capGo = SpawnMeshPart("Button_Cap_Pressable", go.transform, capMesh, buttonCapMat,
                new Vector3(0f, 0f, 0.0008f), castShadows: false);
            var capRend = capGo.GetComponent<Renderer>();

            // 4. Crisp World-Space uGUI label mounted flush on front of the pressable cap (moves WITH plunger!)
            var canvasGo = new GameObject("LabelCanvas");
            canvasGo.transform.SetParent(capGo.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, 0.0063f);
            canvasGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Canvas faces +Z (outward into cabin)

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(100f, 100f);
            rt.localScale = Vector3.one * 0.00028f; // 28mm text canvas fits nicely inside 31.6mm cap!

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(canvasGo.transform, false);
            var text = textGo.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = label.Length >= 2 ? 44 : 58;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = label;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;

            var btn = go.AddComponent<ElevatorButton>();
            btn.Configure(elevator, role, targetFloorIndex, label, capGo.transform, capRend, ringRend, text);
            return btn;
        }

        private static GameObject SpawnMeshPart(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            return go;
        }

        private void ClearFloorGrid()
        {
            if (floorSectionRoot != null)
                ClearChildren(floorSectionRoot);
            spawnedSegments.Clear();
            floorButtons.Clear();
            topCapInstance = null;
            bottomCapInstance = null;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }

        private static void RemoveColliderImmediate(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c == null) return;
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }
    }
}

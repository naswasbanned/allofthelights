using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 22 Switch Gallery GPU-instanced wall system.
    /// Lines both full 108m x 8.8m canyon walls seamlessly with exact copies of the
    /// Industrial Toggle Switch (0.45m grid, zero empty wall space), using:
    ///   - Distance-tiered LODs (exact 6-mesh Switch_*.asset within 11.5m; lightweight silhouette beyond)
    ///   - Z-chunked frustum culling & Graphics.DrawMeshInstanced (batches <= 1023)
    ///   - O(1) local-plane grid raycasting (zero per-switch GameObjects/Colliders/Lights)
    ///   - Subtle master switch clues ONLY (spatial 60/120Hz electric hum + close micro-jitter & LED breathe)
    /// </summary>
    public class SwitchWallGallerySystem : MonoBehaviour
    {
        public static SwitchWallGallerySystem ActiveInstance { get; private set; }

        /// <summary>
        /// Fired whenever any dummy or real switch flips on Floor 22: (flippedCount, totalCount, isMasterGlitchComplete).
        /// </summary>
        public static event Action<int, int, bool> OnAnyCounterChanged;

        [Header("Exact Switch Meshes (Switch_*.asset)")]
        [SerializeField] private Mesh faceplateMesh;
        [SerializeField] private Mesh recessPocketMesh;
        [SerializeField] private Mesh screwHeadMesh;
        [SerializeField] private Mesh screwSlotMesh;
        [SerializeField] private Mesh leverMesh;
        [SerializeField] private Mesh indicatorLensMesh;

        [Header("Source Materials (cloned at runtime with enableInstancing)")]
        [SerializeField] private Material polymerMaterial;
        [SerializeField] private Material screwMetalMaterial;
        [SerializeField] private Material recessDarkMaterial;
        [SerializeField] private Material indicatorLensMaterial;

        [Header("Switch Geometry (matches LightSwitchBuilder 1.9x spec)")]
        [SerializeField] private float wallInnerX = 5.262f;
        [SerializeField] private float switchRootOffset = 0.060f;
        [SerializeField] private float visualLocalOffsetZ = -0.052f;
        [SerializeField] private float visualScale = 1.9f;
        [SerializeField] private float leverPivotY = -0.008f;
        [SerializeField] private float leverPivotZ = 0.0055f;
        [SerializeField] private float onAngleX = 0f;
        [SerializeField] private float offAngleX = -58f;
        [SerializeField] private float flipSpeed = 38f;

        [Header("Grid Bounds (Full Canyon Walls)")]
        [SerializeField] private float zMin = 0.60f;
        [SerializeField] private float zMax = 107.40f;
        [SerializeField] private float yMin = 0.40f;
        [SerializeField] private float yMax = 8.45f;
        [SerializeField] private float spacingZ = 0.45f;
        [SerializeField] private float spacingY = 0.45f;
        [SerializeField] private float chunkLengthZ = 9.0f;

        [Header("Skip Regions")]
        [SerializeField] private bool skipChalkMuralOnEast = true;
        [SerializeField] private Vector2 chalkMuralZRange = new Vector2(16.25f, 19.75f);
        [SerializeField] private Vector2 chalkMuralYRange = new Vector2(1.10f, 3.00f);
        [SerializeField] private bool skipCeilingBeams = true;
        [SerializeField] private float ceilingBeamBottomY = 7.62f;
        [SerializeField] private float ceilingBeamFirstZ = 9.0f;
        [SerializeField] private float ceilingBeamLastZ = 99.0f;
        [SerializeField] private float ceilingBeamStepZ = 9.0f;
        [SerializeField] private float ceilingBeamHalfZ = 0.40f;

        [Header("LOD & Culling")]
        [SerializeField] private float exactDetailDistance = 12.0f;
        [SerializeField] private float screwDetailDistance = 6.0f;
        [SerializeField] private float raycastHalfWidth = 0.095f;
        [SerializeField] private float raycastHalfHeight = 0.135f;

        [Header("Real Master Switches (visually identical, subtle hum/pulse only)")]
        [SerializeField] private LightSwitch[] masterSwitches;
        [SerializeField] private AudioClip switchClickClip;
        [SerializeField] private float masterHumVolume = 0.24f;
        [SerializeField] private float masterHumMaxDistance = 6.5f;
        [SerializeField] private float masterPulseDistance = 4.6f;

        private const int MaxBatch = 1023;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private struct SlotData
        {
            public int side; // 0 = West (-X, faces +X), 1 = East (+X, faces -X)
            public int col;
            public int row;
            public int chunkIdx;
            public Vector3 localRootPos;
            public Matrix4x4 visualMatrix;
            public Matrix4x4 farBodyMatrix;
            public Matrix4x4 farLensMatrix;
            public bool isOff;
            public float leverAngleX;
        }

        private class ChunkData
        {
            public Bounds localBounds;
            public int[] slotIndices;
            public Matrix4x4[] lod0Static;
            public Matrix4x4[] lod0Lever;
            public Matrix4x4[] lod0LensOn;
            public Matrix4x4[] lod0LensOff;
            public int lod0LensOnCount;
            public int lod0LensOffCount;
            public Matrix4x4[] lod1Body;
            public Matrix4x4[] lod1LensOn;
            public Matrix4x4[] lod1LensOff;
            public int lod1LensOnCount;
            public int lod1LensOffCount;
            public bool dirty;
        }

        private SlotData[] _slots;
        private int[] _gridLookup; // index = (side * _colCount + col) * _rowCount + row; value = slotIdx or -1
        private int _colCount;
        private int _rowCount;
        private ChunkData[] _chunks;

        private readonly List<int> _animatingSlots = new List<int>(32);
        private readonly Plane[] _frustumPlanes = new Plane[6];
        private readonly Matrix4x4[] _scratchMats = new Matrix4x4[MaxBatch];

        private Material _instPolymer;
        private Material _instScrewMetal;
        private Material _instRecessDark;
        private Material _instLensOn;
        private Material _instLensOff;
        private Mesh _farBodyMesh;
        private Mesh _farLensMesh;

        private AudioClip _humClip;
        private AudioSource[] _masterHumSources;
        private bool[] _masterWasOff;
        private int _masterOffCount;
        private int _dummyOffCount;
        private bool _masterGlitchTriggered;
        private Camera _cachedCam;

        public int TotalDummyCount => _slots != null ? _slots.Length : 0;
        public int TotalMasterCount => masterSwitches != null ? masterSwitches.Length : 0;
        public int TotalSwitchCount => TotalDummyCount + TotalMasterCount;
        public int CurrentFlippedCount => _dummyOffCount + _masterOffCount;
        public bool IsMasterComplete => _masterGlitchTriggered;

        public void Configure(
            Mesh faceplate, Mesh recessPocket, Mesh screwHead, Mesh screwSlot, Mesh lever, Mesh indicatorLens,
            Material polymer, Material screwMetal, Material recessDark, Material indicatorLensMat,
            LightSwitch[] masters, AudioClip clickClip)
        {
            faceplateMesh = faceplate;
            recessPocketMesh = recessPocket;
            screwHeadMesh = screwHead;
            screwSlotMesh = screwSlot;
            leverMesh = lever;
            indicatorLensMesh = indicatorLens;
            polymerMaterial = polymer;
            screwMetalMaterial = screwMetal;
            recessDarkMaterial = recessDark;
            indicatorLensMaterial = indicatorLensMat;
            masterSwitches = masters;
            switchClickClip = clickClip;
        }

        private void OnEnable()
        {
            ActiveInstance = this;
        }

        private void OnDisable()
        {
            if (ActiveInstance == this)
                ActiveInstance = null;
        }

        private void Awake()
        {
            CreateRuntimeMaterialsAndMeshes();
            BuildGrid();
            SetupMasterSubtleClues();
            if (switchClickClip == null && masterSwitches != null)
            {
                foreach (var ms in masterSwitches)
                {
                    if (ms != null && ms.SwitchToggleClip != null)
                    {
                        switchClickClip = ms.SwitchToggleClip;
                        break;
                    }
                }
            }
        }

        private void OnDestroy()
        {
            if (_instPolymer != null) Destroy(_instPolymer);
            if (_instScrewMetal != null) Destroy(_instScrewMetal);
            if (_instRecessDark != null) Destroy(_instRecessDark);
            if (_instLensOn != null) Destroy(_instLensOn);
            if (_instLensOff != null) Destroy(_instLensOff);
            if (_farBodyMesh != null) Destroy(_farBodyMesh);
            if (_farLensMesh != null) Destroy(_farLensMesh);
            if (_humClip != null) Destroy(_humClip);
        }

        private void CreateRuntimeMaterialsAndMeshes()
        {
            _instPolymer = CloneInstanced(polymerMaterial);
            _instScrewMetal = CloneInstanced(screwMetalMaterial);
            _instRecessDark = CloneInstanced(recessDarkMaterial);
            _instLensOn = CloneInstanced(indicatorLensMaterial);
            _instLensOff = CloneInstanced(indicatorLensMaterial);

            if (_instPolymer != null)
            {
                // Match LightSwitchBuilder spec cleanly (crisp opaque cool off-white matte polymer, zero broken/ghosted baseMap!)
                _instPolymer.SetTexture("_BaseMap", null);
                _instPolymer.SetTexture("_MetallicGlossMap", null);
                _instPolymer.DisableKeyword("_METALLICSPECGLOSSMAP");
                _instPolymer.SetFloat("_Surface", 0f);
                _instPolymer.SetFloat("_ZWrite", 1f);
                _instPolymer.SetFloat("_Metallic", 0f);
                _instPolymer.SetFloat("_Smoothness", 0.28f);
                _instPolymer.SetColor(BaseColorId, ArtPalette.SwitchBodyWhite);
                _instPolymer.SetColor(ColorId, ArtPalette.SwitchBodyWhite);
                _instPolymer.renderQueue = 2000;
            }
            if (_instRecessDark != null)
            {
                _instRecessDark.SetTexture("_BaseMap", null);
                _instRecessDark.SetFloat("_Surface", 0f);
                _instRecessDark.SetFloat("_ZWrite", 1f);
                _instRecessDark.renderQueue = 2000;
            }
            if (_instScrewMetal != null)
            {
                _instScrewMetal.SetTexture("_BaseMap", null);
                _instScrewMetal.SetFloat("_Surface", 0f);
                _instScrewMetal.SetFloat("_ZWrite", 1f);
                _instScrewMetal.renderQueue = 2000;
            }
            if (_instLensOn != null)
            {
                Color onBase = new Color(0.02f, 0.72f, 0.14f, 1f);
                _instLensOn.SetTexture("_BaseMap", null);
                _instLensOn.SetColor(BaseColorId, onBase);
                _instLensOn.SetColor(ColorId, onBase);
                _instLensOn.SetColor(EmissionColorId, ArtPalette.SwitchLedGreen * 2.1f);
                _instLensOn.EnableKeyword("_EMISSION");
                _instLensOn.renderQueue = 2000;
            }
            if (_instLensOff != null)
            {
                Color offBase = new Color(0.08f, 0.09f, 0.09f, 1f);
                _instLensOff.SetTexture("_BaseMap", null);
                _instLensOff.SetColor(BaseColorId, offBase);
                _instLensOff.SetColor(ColorId, offBase);
                _instLensOff.SetColor(EmissionColorId, Color.black);
                _instLensOff.DisableKeyword("_EMISSION");
                _instLensOff.renderQueue = 2000;
            }

            // Lightweight far silhouette meshes matching exact 1.9x switch faceplate + lens proportions
            // (reduces ~11.9M far tris -> ~0.2M tris while staying visually seamless beyond 12m!)
            _farBodyMesh = BuildBoxMesh("SwitchFarBody", Vector3.zero, new Vector3(0.074f, 0.118f, 0.015f));
            _farLensMesh = BuildBoxMesh("SwitchFarLens", new Vector3(0f, -0.008f, 0.019f), new Vector3(0.012f, 0.016f, 0.006f));
        }

        private static Material CloneInstanced(Material src)
        {
            if (src == null) return null;
            var m = new Material(src) { enableInstancing = true, hideFlags = HideFlags.DontSave };
            return m;
        }

        private static Mesh BuildBoxMesh(string name, Vector3 center, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var src = go.GetComponent<MeshFilter>().sharedMesh;
            var verts = src.vertices;
            for (int i = 0; i < verts.Length; i++)
                verts[i] = Vector3.Scale(verts[i], size) + center;
            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.normals = src.normals;
            mesh.uv = src.uv;
            mesh.triangles = src.triangles;
            mesh.RecalculateBounds();
            DestroyImmediate(go);
            return mesh;
        }

        private void BuildGrid()
        {
            _colCount = Mathf.FloorToInt((zMax - zMin) / spacingZ) + 1;
            _rowCount = Mathf.FloorToInt((yMax - yMin) / spacingY) + 1;
            int totalCells = 2 * _colCount * _rowCount;
            _gridLookup = new int[totalCells];
            for (int i = 0; i < totalCells; i++) _gridLookup[i] = -1;

            // Compute exact grid cells occupied by the 3 real Master LightSwitches so we never double-draw them
            var masterCellKeys = new HashSet<int>();
            if (masterSwitches != null)
            {
                foreach (var ms in masterSwitches)
                {
                    if (ms == null) continue;
                    Vector3 lp = transform.InverseTransformPoint(ms.transform.position);
                    int side = lp.x < 0f ? 0 : 1;
                    int col = Mathf.Clamp(Mathf.RoundToInt((lp.z - zMin) / spacingZ), 0, _colCount - 1);
                    int row = Mathf.Clamp(Mathf.RoundToInt((lp.y - yMin) / spacingY), 0, _rowCount - 1);
                    masterCellKeys.Add((side * _colCount + col) * _rowCount + row);
                }
            }

            int numZChunks = Mathf.Max(1, Mathf.CeilToInt((zMax - zMin + spacingZ) / chunkLengthZ));
            int totalChunks = 2 * numZChunks;
            var chunkLists = new List<int>[totalChunks];
            for (int i = 0; i < totalChunks; i++) chunkLists[i] = new List<int>(512);

            var slotList = new List<SlotData>(totalCells);
            float westRootX = -wallInnerX + switchRootOffset;
            float eastRootX = wallInnerX - switchRootOffset;
            Quaternion westRot = Quaternion.Euler(0f, 90f, 0f);
            Quaternion eastRot = Quaternion.Euler(0f, -90f, 0f);
            Matrix4x4 visualLocal = Matrix4x4.TRS(new Vector3(0f, 0f, visualLocalOffsetZ), Quaternion.identity, Vector3.one * visualScale);
            Matrix4x4 farBodyLocal = Matrix4x4.TRS(new Vector3(0f, 0f, visualLocalOffsetZ + 0.0075f * visualScale), Quaternion.identity, Vector3.one * visualScale);
            Matrix4x4 farLensLocal = Matrix4x4.TRS(new Vector3(0f, 0f, visualLocalOffsetZ), Quaternion.identity, Vector3.one * visualScale);

            for (int side = 0; side < 2; side++)
            {
                float rootX = side == 0 ? westRootX : eastRootX;
                Quaternion rot = side == 0 ? westRot : eastRot;

                for (int col = 0; col < _colCount; col++)
                {
                    float z = zMin + col * spacingZ;
                    int zChunk = Mathf.Clamp(Mathf.FloorToInt((z - zMin) / chunkLengthZ), 0, numZChunks - 1);
                    int chunkIdx = side * numZChunks + zChunk;

                    for (int row = 0; row < _rowCount; row++)
                    {
                        float y = yMin + row * spacingY;
                        int key = (side * _colCount + col) * _rowCount + row;
                        if (masterCellKeys.Contains(key)) continue;
                        if (ShouldSkipCell(side, z, y)) continue;

                        Vector3 rootLocal = new Vector3(rootX, y, z);
                        Matrix4x4 rootMat = Matrix4x4.TRS(rootLocal, rot, Vector3.one);

                        int idx = slotList.Count;
                        slotList.Add(new SlotData
                        {
                            side = side,
                            col = col,
                            row = row,
                            chunkIdx = chunkIdx,
                            localRootPos = rootLocal,
                            visualMatrix = rootMat * visualLocal,
                            farBodyMatrix = rootMat * farBodyLocal,
                            farLensMatrix = rootMat * farLensLocal,
                            isOff = false,
                            leverAngleX = onAngleX
                        });
                        _gridLookup[key] = idx;
                        chunkLists[chunkIdx].Add(idx);
                    }
                }
            }

            _slots = slotList.ToArray();
            _chunks = new ChunkData[totalChunks];
            for (int c = 0; c < totalChunks; c++)
            {
                var list = chunkLists[c];
                int n = list.Count;
                var cd = new ChunkData
                {
                    slotIndices = list.ToArray(),
                    lod0Static = new Matrix4x4[n],
                    lod0Lever = new Matrix4x4[n],
                    lod0LensOn = new Matrix4x4[n],
                    lod0LensOff = new Matrix4x4[n],
                    lod1Body = new Matrix4x4[n],
                    lod1LensOn = new Matrix4x4[n],
                    lod1LensOff = new Matrix4x4[n],
                    dirty = true
                };

                if (n > 0)
                {
                    Bounds b = new Bounds(_slots[list[0]].localRootPos, Vector3.one * 0.4f);
                    for (int i = 1; i < n; i++)
                        b.Encapsulate(_slots[list[i]].localRootPos);
                    b.Expand(0.35f);
                    cd.localBounds = b;
                }
                _chunks[c] = cd;
                RebuildChunkMatrices(c);
            }
        }

        private bool ShouldSkipCell(int side, float z, float y)
        {
            if (skipChalkMuralOnEast && side == 1
                && z >= chalkMuralZRange.x && z <= chalkMuralZRange.y
                && y >= chalkMuralYRange.x && y <= chalkMuralYRange.y)
                return true;

            if (skipCeilingBeams && y >= ceilingBeamBottomY)
            {
                for (float bz = ceilingBeamFirstZ; bz <= ceilingBeamLastZ + 0.01f; bz += ceilingBeamStepZ)
                {
                    if (Mathf.Abs(z - bz) <= ceilingBeamHalfZ)
                        return true;
                }
            }
            return false;
        }

        private void RebuildChunkMatrices(int chunkIdx)
        {
            var cd = _chunks[chunkIdx];
            int n = cd.slotIndices.Length;
            int onCount = 0;
            int offCount = 0;
            Vector3 pivot = new Vector3(0f, leverPivotY, leverPivotZ);
            Matrix4x4 localToWorld = transform.localToWorldMatrix;

            for (int i = 0; i < n; i++)
            {
                ref readonly SlotData s = ref _slots[cd.slotIndices[i]];
                Matrix4x4 visWorld = localToWorld * s.visualMatrix;
                Matrix4x4 leverWorld = visWorld * Matrix4x4.TRS(pivot, Quaternion.Euler(s.leverAngleX, 0f, 0f), Vector3.one);

                cd.lod0Static[i] = visWorld;
                cd.lod0Lever[i] = leverWorld;
                cd.lod1Body[i] = localToWorld * s.farBodyMatrix;

                Matrix4x4 farLensWorld = localToWorld * s.farLensMatrix;
                if (s.isOff)
                {
                    cd.lod0LensOff[offCount] = leverWorld;
                    cd.lod1LensOff[offCount] = farLensWorld;
                    offCount++;
                }
                else
                {
                    cd.lod0LensOn[onCount] = leverWorld;
                    cd.lod1LensOn[onCount] = farLensWorld;
                    onCount++;
                }
            }
            cd.lod0LensOnCount = onCount;
            cd.lod0LensOffCount = offCount;
            cd.lod1LensOnCount = onCount;
            cd.lod1LensOffCount = offCount;
            cd.dirty = false;
        }

        private void SetupMasterSubtleClues()
        {
            if (masterSwitches == null || masterSwitches.Length == 0) return;

            _humClip = GenerateSubtleElectricHumClip();
            _masterHumSources = new AudioSource[masterSwitches.Length];
            _masterWasOff = new bool[masterSwitches.Length];
            _masterOffCount = 0;

            for (int i = 0; i < masterSwitches.Length; i++)
            {
                var ms = masterSwitches[i];
                if (ms == null) continue;
                _masterWasOff[i] = ms.IsSwitchedOff;
                if (ms.IsSwitchedOff) _masterOffCount++;

                // Ensure the 3 real master switches look 100% visually IDENTICAL to dummy switches:
                // match exact matte polymer material & disable close-range IndicatorSpot glare!
                foreach (var r in ms.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "Switch_Faceplate" || r.name == "Switch_Lever")
                        r.sharedMaterial = _instPolymer;
                    else if (r.name == "Switch_RecessPocket" || r.name == "Switch_Screw_Slot")
                        r.sharedMaterial = _instRecessDark;
                    else if (r.name == "Switch_Screw_Top")
                        r.sharedMaterial = _instScrewMetal;
                }
                foreach (var l in ms.GetComponentsInChildren<Light>(true))
                    l.gameObject.SetActive(false);

                var src = ms.gameObject.AddComponent<AudioSource>();
                src.clip = _humClip;
                src.loop = true;
                src.playOnAwake = false;
                src.spatialBlend = 1.0f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 0.65f;
                src.maxDistance = masterHumMaxDistance;
                src.dopplerLevel = 0f;
                src.volume = ms.IsSwitchedOff ? 0f : masterHumVolume * GameSettingsManager.AmbienceVolumeScale;
                src.pitch = 0.96f + i * 0.04f; // slight eerie beat between the 3 relay coils
                src.time = (i * 0.67f) % _humClip.length;
                if (!ms.IsSwitchedOff) src.Play();
                _masterHumSources[i] = src;
            }
        }

        private static AudioClip GenerateSubtleElectricHumClip()
        {
            const int sr = 22050;
            const int len = sr * 2; // exact 2.0s integer-cycle loop (zero seam click!)
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                // Warm energized 60Hz mains coil + subtle 120Hz/180Hz transformer harmonics + faint relay buzz
                float s =
                    Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.42f +
                    Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.28f +
                    Mathf.Sin(2f * Mathf.PI * 180f * t) * 0.14f +
                    Mathf.Sin(2f * Mathf.PI * 300f * t) * 0.06f;
                float mod = 0.86f + 0.14f * Mathf.Sin(2f * Mathf.PI * 3.0f * t);
                data[i] = Mathf.Clamp(s * mod * 0.55f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("F22_MasterRelayHum", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void Update()
        {
            UpdateAnimatingSlots();
            UpdateMasterSwitchesAndClues();
            RenderChunks();
        }

        private void UpdateAnimatingSlots()
        {
            if (_animatingSlots.Count == 0) return;

            for (int i = _animatingSlots.Count - 1; i >= 0; i--)
            {
                int idx = _animatingSlots[i];
                ref SlotData s = ref _slots[idx];
                float target = s.isOff ? offAngleX : onAngleX;
                s.leverAngleX = Mathf.Lerp(s.leverAngleX, target, Time.deltaTime * flipSpeed);
                _chunks[s.chunkIdx].dirty = true;
                if (Mathf.Abs(s.leverAngleX - target) <= 0.12f)
                {
                    s.leverAngleX = target;
                    _animatingSlots.RemoveAt(i);
                }
            }

            for (int c = 0; c < _chunks.Length; c++)
            {
                if (_chunks[c].dirty)
                    RebuildChunkMatrices(c);
            }
        }

        private void UpdateMasterSwitchesAndClues()
        {
            if (masterSwitches == null) return;
            Camera cam = GetMainCam();
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
            bool masterChanged = false;
            int nowOff = 0;

            for (int i = 0; i < masterSwitches.Length; i++)
            {
                var ms = masterSwitches[i];
                if (ms == null) continue;
                bool isOff = ms.IsSwitchedOff;
                if (isOff) nowOff++;

                if (_masterWasOff != null && isOff != _masterWasOff[i])
                {
                    _masterWasOff[i] = isOff;
                    masterChanged = true;
                    if (_masterHumSources != null && _masterHumSources[i] != null && isOff)
                    {
                        _masterHumSources[i].Stop();
                        ms.SetSubtlePulse(Vector3.zero, 1f);
                    }
                }

                if (_masterHumSources != null && _masterHumSources[i] != null && !isOff)
                {
                    _masterHumSources[i].volume = masterHumVolume * GameSettingsManager.AmbienceVolumeScale;
                }

                // Subtle close-range micro-vibration & LED breathe ONLY on active real master switches
                if (!isOff && cam != null)
                {
                    float dist = Vector3.Distance(camPos, ms.transform.position);
                    if (dist <= masterPulseDistance)
                    {
                        float proximity = 1f - Mathf.Clamp01(dist / masterPulseDistance);
                        float t = Time.time;
                        float jx = Mathf.Sin(t * 43f + i * 2.1f) * 0.0009f * proximity;
                        float jy = Mathf.Cos(t * 57f + i * 1.4f) * 0.0007f * proximity;
                        // Gentle breathing pulse with tiny electrical stutter — unmistakable up close, invisible far away
                        float breathe = 1.0f + 0.34f * proximity * Mathf.Sin(t * 5.2f + i * 1.7f);
                        float n = Mathf.Clamp01(Mathf.PerlinNoise(t * 9f, i * 3.7f));
                        float stutter = n > 0.78f ? 1.28f : 1.0f;
                        ms.SetSubtlePulse(new Vector3(jx, jy, 0f), breathe * stutter);
                    }
                    else
                    {
                        ms.SetSubtlePulse(Vector3.zero, 1.0f);
                    }
                }
            }

            if (masterChanged)
            {
                _masterOffCount = nowOff;
                bool complete = _masterOffCount >= masterSwitches.Length && masterSwitches.Length > 0;
                if (complete && !_masterGlitchTriggered)
                {
                    _masterGlitchTriggered = true;
                    OnAnyCounterChanged?.Invoke(TotalSwitchCount, TotalSwitchCount, true);
                }
                else
                {
                    OnAnyCounterChanged?.Invoke(CurrentFlippedCount, TotalSwitchCount, false);
                }
            }
        }

        private void RenderChunks()
        {
            if (_chunks == null || _instPolymer == null || faceplateMesh == null) return;
            Camera cam = GetMainCam();
            if (cam == null) return;

            GeometryUtility.CalculateFrustumPlanes(cam, _frustumPlanes);
            Vector3 camPos = cam.transform.position;
            Matrix4x4 l2w = transform.localToWorldMatrix;

            for (int c = 0; c < _chunks.Length; c++)
            {
                var cd = _chunks[c];
                int n = cd.slotIndices.Length;
                if (n == 0) continue;

                Bounds worldBounds = TransformBounds(l2w, cd.localBounds);
                if (!GeometryUtility.TestPlanesAABB(_frustumPlanes, worldBounds))
                    continue;

                float dist = Mathf.Sqrt(worldBounds.SqrDistance(camPos));
                if (dist <= exactDetailDistance)
                {
                    DrawBatched(faceplateMesh, _instPolymer, cd.lod0Static, n);
                    DrawBatched(recessPocketMesh, _instRecessDark, cd.lod0Static, n);
                    if (dist <= screwDetailDistance)
                    {
                        DrawBatched(screwHeadMesh, _instScrewMetal, cd.lod0Static, n);
                        DrawBatched(screwSlotMesh, _instRecessDark, cd.lod0Static, n);
                    }
                    DrawBatched(leverMesh, _instPolymer, cd.lod0Lever, n);
                    if (cd.lod0LensOnCount > 0)
                        DrawBatched(indicatorLensMesh, _instLensOn, cd.lod0LensOn, cd.lod0LensOnCount);
                    if (cd.lod0LensOffCount > 0)
                        DrawBatched(indicatorLensMesh, _instLensOff, cd.lod0LensOff, cd.lod0LensOffCount);
                }
                else
                {
                    DrawBatched(_farBodyMesh, _instPolymer, cd.lod1Body, n);
                    if (cd.lod1LensOnCount > 0)
                        DrawBatched(_farLensMesh, _instLensOn, cd.lod1LensOn, cd.lod1LensOnCount);
                    if (cd.lod1LensOffCount > 0)
                        DrawBatched(_farLensMesh, _instLensOff, cd.lod1LensOff, cd.lod1LensOffCount);
                }
            }
        }

        private void DrawBatched(Mesh mesh, Material mat, Matrix4x4[] mats, int count)
        {
            if (mesh == null || mat == null || count <= 0) return;
            for (int offset = 0; offset < count; offset += MaxBatch)
            {
                int batchCount = Mathf.Min(MaxBatch, count - offset);
                if (offset == 0 && batchCount == count && count <= MaxBatch)
                {
                    Graphics.DrawMeshInstanced(mesh, 0, mat, mats, batchCount, null, ShadowCastingMode.Off, true);
                }
                else
                {
                    Array.Copy(mats, offset, _scratchMats, 0, batchCount);
                    Graphics.DrawMeshInstanced(mesh, 0, mat, _scratchMats, batchCount, null, ShadowCastingMode.Off, true);
                }
            }
        }

        private static Bounds TransformBounds(Matrix4x4 m, Bounds b)
        {
            Vector3 center = m.MultiplyPoint3x4(b.center);
            Vector3 ext = b.extents;
            Vector3 rx = m.MultiplyVector(new Vector3(ext.x, 0f, 0f));
            Vector3 ry = m.MultiplyVector(new Vector3(0f, ext.y, 0f));
            Vector3 rz = m.MultiplyVector(new Vector3(0f, 0f, ext.z));
            Vector3 newExt = new Vector3(
                Mathf.Abs(rx.x) + Mathf.Abs(ry.x) + Mathf.Abs(rz.x),
                Mathf.Abs(rx.y) + Mathf.Abs(ry.y) + Mathf.Abs(rz.y),
                Mathf.Abs(rx.z) + Mathf.Abs(ry.z) + Mathf.Abs(rz.z));
            return new Bounds(center, newExt * 2f);
        }

        private Camera GetMainCam()
        {
            if (_cachedCam == null || !_cachedCam.isActiveAndEnabled)
                _cachedCam = Camera.main;
            return _cachedCam;
        }

        /// <summary>
        /// O(1) raycast against both instanced switch walls in local space.
        /// Returns false for skipped cells (chalk mural, beams, and the 3 real master switches).
        /// </summary>
        public bool TryRaycastSwitch(Ray worldRay, float maxDist, out int slotIndex, out bool isOff, out float hitDist)
        {
            slotIndex = -1;
            isOff = false;
            hitDist = float.MaxValue;
            if (_slots == null || _gridLookup == null) return false;

            Vector3 lo = transform.InverseTransformPoint(worldRay.origin);
            Vector3 ld = transform.InverseTransformDirection(worldRay.direction);
            float westRootX = -wallInnerX + switchRootOffset;
            float eastRootX = wallInnerX - switchRootOffset;

            float bestT = maxDist;
            int bestIdx = -1;

            for (int side = 0; side < 2; side++)
            {
                float planeX = side == 0 ? westRootX : eastRootX;
                // Only hit from the front side of each wall
                if (side == 0 && (lo.x <= planeX || ld.x >= -0.001f)) continue;
                if (side == 1 && (lo.x >= planeX || ld.x <= 0.001f)) continue;

                float t = (planeX - lo.x) / ld.x;
                if (t <= 0.02f || t > bestT) continue;

                Vector3 p = lo + ld * t;
                if (p.z < zMin - raycastHalfWidth || p.z > zMax + raycastHalfWidth) continue;
                if (p.y < yMin - raycastHalfHeight || p.y > yMax + raycastHalfHeight) continue;

                int col = Mathf.RoundToInt((p.z - zMin) / spacingZ);
                int row = Mathf.RoundToInt((p.y - yMin) / spacingY);
                if (col < 0 || col >= _colCount || row < 0 || row >= _rowCount) continue;

                float slotZ = zMin + col * spacingZ;
                float slotY = yMin + row * spacingY;
                if (Mathf.Abs(p.z - slotZ) > raycastHalfWidth || Mathf.Abs(p.y - slotY) > raycastHalfHeight)
                    continue;

                int lookup = _gridLookup[(side * _colCount + col) * _rowCount + row];
                if (lookup < 0) continue;

                bestT = t;
                bestIdx = lookup;
            }

            if (bestIdx < 0) return false;
            slotIndex = bestIdx;
            isOff = _slots[bestIdx].isOff;
            hitDist = bestT;
            return true;
        }

        public bool InteractSlot(int slotIndex)
        {
            if (_slots == null || slotIndex < 0 || slotIndex >= _slots.Length) return false;
            ref SlotData s = ref _slots[slotIndex];
            if (s.isOff) return false;

            s.isOff = true;
            _dummyOffCount++;
            _animatingSlots.Add(slotIndex);

            Vector3 worldPos = transform.TransformPoint(s.localRootPos);
            ProceduralAudioBank.PlaySwitchOff(worldPos, switchClickClip);

            if (!_masterGlitchTriggered)
                OnAnyCounterChanged?.Invoke(CurrentFlippedCount, TotalSwitchCount, false);
            return true;
        }
    }
}

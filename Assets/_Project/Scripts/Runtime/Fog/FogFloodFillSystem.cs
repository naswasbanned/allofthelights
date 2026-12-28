using System.Collections.Generic;
using Unity.Pipeline.MethodReload;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Airtight 2D grid flood-fill fog wave originating strictly from FogVent grilles and rendered
    /// as CS2-style thick dark raymarched volumetric smoke via a 4x wall-clamped density volume.
    /// Absorbs light via Beer-Lambert integration and scatters the player's flashlight & local point lights.
    /// </summary>
    public class FogFloodFillSystem : MonoBehaviour
    {
        private const int SubRes = 4; // 4x sub-texels (0.25m) -> bilinear transitions occur strictly inside 0.25m walls (0 wall bleed!)
        private const int MaxFogLights = 12;

        [Header("Grid Setup")]
        [SerializeField] private Vector3 gridOrigin = new Vector3(-18f, 0f, -11f);
        [SerializeField] private int gridWidth = 33;
        [SerializeField] private int gridDepth = 24;
        [SerializeField] private float cellSize = 1.0f;
        [SerializeField] private float ceilingHeight = 3.2f;

        [Header("References")]
        [SerializeField] private FloorConfigSO config;
        [SerializeField] private Material fogCellMaterial;
        [Tooltip("Optional legacy rollback shader material (AllOfTheLights/VolumetricHorrorFogLegacy).")]
        [SerializeField] private Material legacyFogMaterial;
        [Tooltip("Toggle ON to roll back immediately to the legacy pre-Stage-A mesh shader for comparison.")]
        [SerializeField] private bool useLegacyFogShader = false;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private ElevatorController elevator;
        [SerializeField] private List<FogVent> vents = new List<FogVent>();
        [SerializeField] private List<DoorController> doors = new List<DoorController>();

        // Cardinal directions: 0 = +X (East), 1 = -X (West), 2 = +Z (North), 3 = -Z (South)
        private static readonly int[] DirX = { 1, -1, 0, 0 };
        private static readonly int[] DirZ = { 0, 0, 1, -1 };

        private struct Cell
        {
            public bool blocked;
            public bool safeZone;
            public float fill;
            public float nextFill;

            public bool edgeOpen0, edgeOpen1, edgeOpen2, edgeOpen3;
            public DoorController edgeDoor0, edgeDoor1, edgeDoor2, edgeDoor3;
            public ExitStairsKickOpen edgeKick0, edgeKick1, edgeKick2, edgeKick3;
            public float edgeHold0, edgeHold1, edgeHold2, edgeHold3;
            public bool edgeBreached0, edgeBreached1, edgeBreached2, edgeBreached3;

            public bool IsEdgeOpen(int d) => d == 0 ? edgeOpen0 : (d == 1 ? edgeOpen1 : (d == 2 ? edgeOpen2 : edgeOpen3));
            public void SetEdgeOpen(int d, bool v)
            {
                if (d == 0) edgeOpen0 = v;
                else if (d == 1) edgeOpen1 = v;
                else if (d == 2) edgeOpen2 = v;
                else edgeOpen3 = v;
            }

            public DoorController GetEdgeDoor(int d) => d == 0 ? edgeDoor0 : (d == 1 ? edgeDoor1 : (d == 2 ? edgeDoor2 : edgeDoor3));
            public void SetEdgeDoor(int d, DoorController door)
            {
                if (d == 0) edgeDoor0 = door;
                else if (d == 1) edgeDoor1 = door;
                else if (d == 2) edgeDoor2 = door;
                else edgeDoor3 = door;
            }

            public ExitStairsKickOpen GetEdgeKickDoor(int d) => d == 0 ? edgeKick0 : (d == 1 ? edgeKick1 : (d == 2 ? edgeKick2 : edgeKick3));
            public void SetEdgeKickDoor(int d, ExitStairsKickOpen kick)
            {
                if (d == 0) edgeKick0 = kick;
                else if (d == 1) edgeKick1 = kick;
                else if (d == 2) edgeKick2 = kick;
                else edgeKick3 = kick;
            }

            public float GetEdgeHold(int d) => d == 0 ? edgeHold0 : (d == 1 ? edgeHold1 : (d == 2 ? edgeHold2 : edgeHold3));
            public void SetEdgeHold(int d, float v)
            {
                if (d == 0) edgeHold0 = v;
                else if (d == 1) edgeHold1 = v;
                else if (d == 2) edgeHold2 = v;
                else edgeHold3 = v;
            }

            public bool IsEdgeBreached(int d) => d == 0 ? edgeBreached0 : (d == 1 ? edgeBreached1 : (d == 2 ? edgeBreached2 : edgeBreached3));
            public void SetEdgeBreached(int d, bool v)
            {
                if (d == 0) edgeBreached0 = v;
                else if (d == 1) edgeBreached1 = v;
                else if (d == 2) edgeBreached2 = v;
                else edgeBreached3 = v;
            }
        }

        private Cell[] _cells;
        private readonly List<int> _ventSeedIndices = new List<int>();
        private bool _isActive;
        private bool _cutscenePaused;
        private float _remainingDrain;

        public void SetCutscenePaused(bool paused) => _cutscenePaused = paused;
        private bool _playerInFog;
        private float _uploadTimer;
        private const float DensityUploadInterval = 0.05f; // 20 Hz GPU upload prevents PCIe spikes at high FPS

        // Volumetric Raymarch resources
        private Texture2D _densityTexture;
        private Color32[] _densityPixels;
        private byte[] _subTexelWall;
        private byte[] _subTexelCeiling;
        private Mesh _volumeBoxMesh;
        private Matrix4x4 _volumeMatrix;
        private GameObject _volumeGo;
        private MeshFilter _volumeMf;
        private MeshRenderer _volumeMr;
        private Light _flashlightSpot;
        private readonly List<Light> _trackedPointLights = new List<Light>();
        private readonly Vector4[] _lightPosRangeBuffer = new Vector4[MaxFogLights];
        private readonly Vector4[] _lightColorBuffer = new Vector4[MaxFogLights];

        private static readonly int DensityTexId = Shader.PropertyToID("_DensityTex");
        private static readonly int VolumeMinId = Shader.PropertyToID("_VolumeMin");
        private static readonly int VolumeMaxId = Shader.PropertyToID("_VolumeMax");
        private static readonly int DarkCoreColorId = Shader.PropertyToID("_DarkCoreColor");
        private static readonly int RimScatterColorId = Shader.PropertyToID("_RimScatterColor");
        private static readonly int FlashlightPosId = Shader.PropertyToID("_FlashlightPos");
        private static readonly int FlashlightDirId = Shader.PropertyToID("_FlashlightDir");
        private static readonly int FlashlightConeId = Shader.PropertyToID("_FlashlightCone");
        private static readonly int FlashlightColorId = Shader.PropertyToID("_FlashlightColor");
        private static readonly int FogLightCountId = Shader.PropertyToID("_FogLightCount");
        private static readonly int FogLightPosRangeId = Shader.PropertyToID("_FogLightPosRange");
        private static readonly int FogLightColorsId = Shader.PropertyToID("_FogLightColors");
        private static readonly int FloorSpreadModeId = Shader.PropertyToID("_FloorSpreadMode");
        private bool _floorSpreadMode;

        private AudioSource _fogLoopSource;
        private AudioSource _heartbeatSource;
        private float _audioVolumeMultiplier = 1f;

        public void SetAudioVolumeMultiplier(float multiplier)
        {
            _audioVolumeMultiplier = Mathf.Clamp01(multiplier);
            if (_fogLoopSource != null && _audioVolumeMultiplier <= 0.001f)
                _fogLoopSource.volume = 0f;
            if (_heartbeatSource != null && _audioVolumeMultiplier <= 0.001f)
                _heartbeatSource.volume = 0f;
        }

        public bool IsActive => _isActive;
        public bool PlayerInFog => _playerInFog;
        public float RemainingDrainSeconds => _remainingDrain;
        public float MaxDrainSeconds => config != null ? config.fogDrainSecondsToDeath : 4.0f;
        public float NormalizedHealth => Mathf.Clamp01(_remainingDrain / Mathf.Max(0.01f, MaxDrainSeconds));
        public int FloodedCellCount { get; private set; }

        public void Configure(
            Vector3 origin,
            int width,
            int depth,
            float size,
            float ceiling,
            FloorConfigSO floorConfig,
            Material fogMat,
            Transform player,
            ElevatorController elev,
            List<FogVent> ventList,
            List<DoorController> doorList)
        {
            gridOrigin = origin;
            gridWidth = width;
            gridDepth = depth;
            cellSize = size;
            ceilingHeight = ceiling;
            config = floorConfig;
            fogCellMaterial = fogMat;
            playerTransform = player;
            elevator = elev;
            vents = ventList ?? new List<FogVent>();
            doors = doorList ?? new List<DoorController>();
        }

        public void SetConfig(FloorConfigSO floorConfig)
        {
            config = floorConfig;
            _remainingDrain = MaxDrainSeconds;
            ApplyMaterialColors();
        }

        public void RefreshAudioClips()
        {
            if (_fogLoopSource != null)
                _fogLoopSource.clip = ProceduralAudioBank.FogLoopClip;
            if (_heartbeatSource != null)
                _heartbeatSource.clip = ProceduralAudioBank.HeartbeatClip;
        }

        public void ResetAndRebakeForFloor(FloorDefinitionSO floorDef, FloorInstanceRoot floorRoot)
        {
            StopFogAndClearVolume();

            if (floorDef != null)
            {
                gridOrigin = floorDef.fogGridOrigin;
                gridWidth = Mathf.Max(4, floorDef.fogGridWidth);
                gridDepth = Mathf.Max(4, floorDef.fogGridDepth);
                cellSize = Mathf.Max(0.25f, floorDef.fogCellSize);
                ceilingHeight = Mathf.Max(1.5f, floorDef.fogCeilingHeight);
                if (floorDef.floorConfig != null)
                    config = floorDef.floorConfig;
            }

            vents = floorRoot != null ? new List<FogVent>(floorRoot.FogVents) : new List<FogVent>();
            doors = floorRoot != null ? new List<DoorController>(floorRoot.Doors) : new List<DoorController>();
            _remainingDrain = MaxDrainSeconds;
            _playerInFog = false;
            FloodedCellCount = 0;

            CollectScatterLights();
            RebuildDensityTextureAndBounds();
            ApplyMaterialColors();
            BakeGrid();
        }

        public void StopFogAndClearVolume()
        {
            _isActive = false;
            _playerInFog = false;
            FloodedCellCount = 0;
            _ventSeedIndices.Clear();

            if (_fogLoopSource != null)
            {
                _fogLoopSource.volume = 0f;
                _fogLoopSource.Stop();
            }
            if (_heartbeatSource != null)
            {
                _heartbeatSource.volume = 0f;
                _heartbeatSource.Stop();
            }

            if (_volumeMr != null) _volumeMr.enabled = false;
            _floorSpreadMode = false;
            Shader.SetGlobalFloat(FloorSpreadModeId, 0f);
            if (_densityTexture != null && _densityPixels != null)
            {
                System.Array.Clear(_densityPixels, 0, _densityPixels.Length);
                _densityTexture.SetPixels32(_densityPixels);
                _densityTexture.Apply(false);
            }
        }

        private void Awake()
        {
            _remainingDrain = MaxDrainSeconds;
            SetupAudioSources();
        }

        private void Start()
        {
            if (playerTransform == null)
            {
                var pc = FindFirstObjectByType<PlayerController>();
                if (pc != null) playerTransform = pc.transform;
            }
            if (elevator == null) elevator = FindFirstObjectByType<ElevatorController>();

            var fc = FindFirstObjectByType<FlashlightController>();
            if (fc != null) _flashlightSpot = fc.GetComponent<Light>();

            SetupVolumeResources();
            ApplyMaterialColors();
        }

        private void RebuildDensityTextureAndBounds()
        {
            int texW = gridWidth * SubRes;
            int texH = gridDepth * SubRes;

            if (_densityTexture == null || _densityTexture.width != texW || _densityTexture.height != texH)
            {
                if (_densityTexture != null) Destroy(_densityTexture);
                _densityTexture = new Texture2D(texW, texH, TextureFormat.RGBA32, false, true)
                {
                    name = "FogDensityVolume",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                _densityPixels = new Color32[texW * texH];
            }

            System.Array.Clear(_densityPixels, 0, _densityPixels.Length);
            _densityTexture.SetPixels32(_densityPixels);
            _densityTexture.Apply(false);

            if (_volumeBoxMesh == null) _volumeBoxMesh = BuildUnitCubeMesh();
            Vector3 volSize = new Vector3(gridWidth * cellSize, ceilingHeight, gridDepth * cellSize);
            Vector3 volCenter = gridOrigin + volSize * 0.5f;
            _volumeMatrix = Matrix4x4.TRS(volCenter, Quaternion.identity, volSize);
            SyncVolumeRenderer(volCenter, volSize);

            var activeMat = ActiveFogMaterial;
            if (activeMat != null)
            {
                activeMat.SetTexture(DensityTexId, _densityTexture);
                activeMat.SetVector(VolumeMinId, gridOrigin);
                activeMat.SetVector(VolumeMaxId, gridOrigin + volSize);
            }
        }

        private void OnDestroy()
        {
            if (_densityTexture != null) Destroy(_densityTexture);
            if (_volumeBoxMesh != null) Destroy(_volumeBoxMesh);
        }

        private void CollectScatterLights()
        {
            _trackedPointLights.Clear();
            // Red vent beacons + green EXIT signs + warm elevator cabin sanctuary
            foreach (var v in vents)
            {
                if (v == null) continue;
                var l = v.GetComponentInChildren<Light>(true);
                if (l != null) _trackedPointLights.Add(l);
            }
            foreach (var sign in FindObjectsByType<ExitSignController>(FindObjectsSortMode.None))
            {
                var l = sign.GetComponentInChildren<Light>(true);
                if (l != null) _trackedPointLights.Add(l);
            }
            // Note: Elevator CabinLight (int=11.8) intentionally excluded from volumetric scatter
            // so smoke right outside the open lift stays thick & dark instead of washing out bright beige!
        }

        private void SetupVolumeResources()
        {
            if (_densityTexture != null && _volumeGo != null)
                return;

            int texW = gridWidth * SubRes;
            int texH = gridDepth * SubRes;

            _densityTexture = new Texture2D(texW, texH, TextureFormat.RGBA32, false, true)
            {
                name = "FogDensityVolume",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _densityPixels = new Color32[texW * texH];
            _densityTexture.SetPixels32(_densityPixels);
            _densityTexture.Apply(false);

            _volumeBoxMesh = BuildUnitCubeMesh();
            Vector3 volSize = new Vector3(gridWidth * cellSize, ceilingHeight, gridDepth * cellSize);
            Vector3 volCenter = gridOrigin + volSize * 0.5f;
            _volumeMatrix = Matrix4x4.TRS(volCenter, Quaternion.identity, volSize);
            SyncVolumeRenderer(volCenter, volSize);

            var activeMat = ActiveFogMaterial;
            if (activeMat != null)
            {
                activeMat.SetTexture(DensityTexId, _densityTexture);
                activeMat.SetVector(VolumeMinId, gridOrigin);
                activeMat.SetVector(VolumeMaxId, gridOrigin + volSize);
            }
        }

        private void SetupAudioSources()
        {
            _fogLoopSource = gameObject.AddComponent<AudioSource>();
            _fogLoopSource.clip = ProceduralAudioBank.FogLoopClip;
            _fogLoopSource.loop = true;
            _fogLoopSource.spatialBlend = 0f;
            _fogLoopSource.volume = 0f;
            _fogLoopSource.playOnAwake = false;

            _heartbeatSource = gameObject.AddComponent<AudioSource>();
            _heartbeatSource.clip = ProceduralAudioBank.HeartbeatClip;
            _heartbeatSource.loop = true;
            _heartbeatSource.spatialBlend = 0f;
            _heartbeatSource.volume = 0f;
            _heartbeatSource.playOnAwake = false;
        }

        private Material ActiveFogMaterial => (useLegacyFogShader && legacyFogMaterial != null) ? legacyFogMaterial : fogCellMaterial;

        public bool UseLegacyFogShader
        {
            get => useLegacyFogShader;
            set
            {
                useLegacyFogShader = value;
                SyncActiveMaterialAndRefresh();
            }
        }

        private void SyncActiveMaterialAndRefresh()
        {
            var mat = ActiveFogMaterial;
            if (mat == null) return;
            if (_densityTexture != null)
            {
                Vector3 volSize = new Vector3(gridWidth * cellSize, ceilingHeight, gridDepth * cellSize);
                mat.SetTexture(DensityTexId, _densityTexture);
                mat.SetVector(VolumeMinId, gridOrigin);
                mat.SetVector(VolumeMaxId, gridOrigin + volSize);
            }
            if (_volumeMr != null) _volumeMr.sharedMaterial = mat;
            ApplyMaterialColors();
            UpdateShaderLights();
        }

        private void ApplyMaterialColors()
        {
            var mat = ActiveFogMaterial;
            if (mat == null || config == null) return;
            mat.SetColor(DarkCoreColorId, config.fogBodyColor);
            mat.SetColor(RimScatterColorId, config.fogEdgeColor);
        }

        public void BakeGrid()
        {
            Physics.SyncTransforms();
            _cells = new Cell[gridWidth * gridDepth];
            Bounds safeBounds = elevator != null ? elevator.GetSafeZoneWorldBounds() : new Bounds(Vector3.one * 9999f, Vector3.zero);

            Vector3 centerCheckExtents = new Vector3(cellSize * 0.25f, 0.45f, cellSize * 0.25f);
            for (int z = 0; z < gridDepth; z++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    int idx = z * gridWidth + x;
                    Vector3 center = GridToWorldCenter(x, z, 1.45f);

                    if (safeBounds.size.sqrMagnitude > 0.01f && safeBounds.Contains(center))
                    {
                        _cells[idx].safeZone = true;
                        continue;
                    }

                    if (!Physics.Raycast(new Vector3(center.x, 1.0f, center.z), Vector3.down, 2.0f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        _cells[idx].blocked = true;
                        continue;
                    }

                    Collider[] hits = Physics.OverlapBox(new Vector3(center.x, 1.55f, center.z), centerCheckExtents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < hits.Length; i++)
                    {
                        if (IsSolidWallCollider(hits[i]))
                        {
                            _cells[idx].blocked = true;
                            break;
                        }
                    }
                }
            }

            // Pass 2: Airtight 4-directional edge passability against thin walls & doors
            for (int z = 0; z < gridDepth; z++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    int idx = z * gridWidth + x;
                    if (_cells[idx].blocked || _cells[idx].safeZone) continue;

                    Vector3 from = GridToWorldCenter(x, z, 1.45f);

                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + DirX[d];
                        int nz = z + DirZ[d];
                        if (!InBounds(nx, nz)) continue;

                        int nIdx = nz * gridWidth + nx;
                        if (_cells[nIdx].blocked || _cells[nIdx].safeZone) continue;

                        Vector3 to = GridToWorldCenter(nx, nz, 1.45f);
                        Vector3 dir = to - from;
                        float dist = dir.magnitude;

                        bool hitWall = false;
                        DoorController foundDoor = null;
                        ExitStairsKickOpen foundKickDoor = null;

                        CheckEdgeSegment(from, dir / dist, dist, ref hitWall, ref foundDoor, ref foundKickDoor);
                        if (!hitWall && foundDoor == null && foundKickDoor == null)
                            CheckEdgeSegment(to, -(dir / dist), dist, ref hitWall, ref foundDoor, ref foundKickDoor);

                        if (foundKickDoor != null)
                        {
                            // Keep Exit Stairs doorway open in _subTexelWall so fog stays clearly visible
                            // through the doorway when kicked open, while sealing shut cleanly when closed!
                            _cells[idx].SetEdgeOpen(d, true);
                            _cells[idx].SetEdgeKickDoor(d, foundKickDoor);
                        }
                        else if (foundDoor != null)
                        {
                            _cells[idx].SetEdgeOpen(d, true);
                            _cells[idx].SetEdgeDoor(d, foundDoor);
                        }
                        else if (!hitWall)
                        {
                            _cells[idx].SetEdgeOpen(d, true);
                        }
                    }
                }
            }

            // Pass 3: Sub-texel (0.25m) wall-occlusion mask (_DensityTex.g) + overhead header height mask (_DensityTex.b)
            // so thin 0.25m walls AND doorway headers stop volumetric raymarch dead with zero bleed & zero depth holes!
            int texW = gridWidth * SubRes;
            int texH = gridDepth * SubRes;
            if (_subTexelWall == null || _subTexelWall.Length != texW * texH)
                _subTexelWall = new byte[texW * texH];
            else
                System.Array.Clear(_subTexelWall, 0, _subTexelWall.Length);

            if (_subTexelCeiling == null || _subTexelCeiling.Length != texW * texH)
                _subTexelCeiling = new byte[texW * texH];
            for (int i = 0; i < _subTexelCeiling.Length; i++)
                _subTexelCeiling[i] = 255;

            float subSize = cellSize / SubRes;
            // Tight 0.36x half-extent (0.18m box on 0.25m sub-grid) marks ONLY the true wall center
            // so walls never bloat to 0.50m and leave side gaps beside corridors/doorways!
            Vector3 subExtents = new Vector3(subSize * 0.36f, 0.55f, subSize * 0.36f);
            Vector3 headExtents = new Vector3(subSize * 0.42f, 0.30f, subSize * 0.42f);
            for (int pz = 0; pz < texH; pz++)
            {
                float wz = gridOrigin.z + (pz + 0.5f) * subSize;
                int rowOffset = pz * texW;
                for (int px = 0; px < texW; px++)
                {
                    float wx = gridOrigin.x + (px + 0.5f) * subSize;
                    Collider[] hits = Physics.OverlapBox(new Vector3(wx, 1.55f, wz), subExtents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < hits.Length; i++)
                    {
                        var col = hits[i];
                        if (IsOpaqueFogOccluder(col))
                        {
                            _subTexelWall[rowOffset + px] = 255;
                            break;
                        }
                    }

                    // Detect solid doorway headers (e.g. Header_Stairs y=2.3..3.2) so fog never paints over lintels!
                    Collider[] hHits = Physics.OverlapBox(new Vector3(wx, 2.75f, wz), headExtents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                    float lowestHeader = ceilingHeight;
                    for (int i = 0; i < hHits.Length; i++)
                    {
                        var col = hHits[i];
                        if (col == null || col.isTrigger) continue;
                        if (col.name.Contains("Glass") || col.name.Contains("Window")) continue;
                        if (col.GetComponentInParent<DoorController>() != null) continue;
                        if (col.GetComponentInParent<ExitStairsKickOpen>() != null) continue;
                        if (col.GetComponentInParent<FogVent>() != null) continue;
                        if (col.GetComponentInParent<ExitSignController>() != null) continue;
                        Bounds hb = col.bounds;
                        if (hb.min.y > 1.25f && hb.min.y < ceilingHeight - 0.15f && hb.min.y < lowestHeader)
                            lowestHeader = hb.min.y;
                    }
                    if (lowestHeader < ceilingHeight)
                    {
                        float norm = Mathf.Clamp01((lowestHeader - 0.03f) / Mathf.Max(0.1f, ceilingHeight));
                        _subTexelCeiling[rowOffset + px] = (byte)Mathf.Clamp(Mathf.RoundToInt(norm * 255f), 0, 254);
                    }
                }
            }
        }

        private static bool IsPermeableFogProp(Collider col)
        {
            if (col == null) return false;
            string n = col.name;
            if (n.Contains("Glass") || n.Contains("Window")) return true;
            // See-through wire cages / chain-link fences (Floor 11) & open shelving/racks/cabinets (Floor 4 Records, Floor 5)
            if (n.StartsWith("Fence_") || n.StartsWith("Cage_") || n.StartsWith("Shelf_") ||
                n.StartsWith("Rack_") || n.StartsWith("ArchiveShelf") || n.StartsWith("Bookshelf") ||
                n.StartsWith("TallCabinet"))
                return true;
            var r = col.GetComponentInChildren<Renderer>(true);
            if (r != null && r.sharedMaterial != null && r.sharedMaterial.name.Contains("ChainLink"))
                return true;
            return false;
        }

        private static bool IsOpaqueFogOccluder(Collider col)
        {
            if (col == null || col.isTrigger) return false;
            if (IsPermeableFogProp(col)) return false;
            string n = col.name;
            // Freestanding interior hero machines/props (e.g. F17 Turbine drums, F15 Telescope, F18 planters/benches)
            // should NOT stamp coarse rectangular vertical walls slicing straight across open smoke!
            if (n.StartsWith("Turbine") || n.StartsWith("Tele_") || n.StartsWith("Pit_") || n.StartsWith("Planter_") || n.StartsWith("Bench_") || n.StartsWith("Pole") || n.StartsWith("Standing"))
                return false;
            // Open Elevator doorway pocket doors must not narrow the doorway sightline into smoke!
            // Keep InteriorJamb_L / InteriorJamb_R / COP_BackingFrame solid so fog NEVER paints over cabin metal framing.
            if (n == "Door_Left" || n == "Door_Right")
                return false;
            return IsSolidWallCollider(col);
        }

        private void CheckEdgeSegment(Vector3 origin, Vector3 dir, float dist, ref bool hitWall, ref DoorController foundDoor, ref ExitStairsKickOpen foundKickDoor)
        {
            var hits = Physics.RaycastAll(origin, dir, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null) continue;

                var kick = col.GetComponentInParent<ExitStairsKickOpen>();
                if (kick != null)
                {
                    foundKickDoor = kick;
                    continue;
                }

                var door = col.GetComponentInParent<DoorController>();
                if (door != null)
                {
                    foundDoor = door;
                    continue;
                }

                if (IsSolidWallCollider(col))
                    hitWall = true;
            }
        }

        private static bool IsSolidWallCollider(Collider col)
        {
            if (col == null || col.isTrigger) return false;
            if (col.GetComponentInParent<PlayerController>() != null) return false;
            if (col.GetComponentInParent<DoorController>() != null) return false;
            if (col.GetComponentInParent<ExitStairsKickOpen>() != null) return false;
            if (col.GetComponentInParent<LightSwitch>() != null) return false;
            if (col.GetComponentInParent<FogVent>() != null) return false;
            if (col.GetComponentInParent<ElevatorButton>() != null) return false;
            if (IsPermeableFogProp(col)) return false;

            string cn = col.name;
            if (cn.StartsWith("Turbine") || cn.StartsWith("Tele_") || cn.StartsWith("Planter_") || cn.StartsWith("Bench_") || cn.StartsWith("Standing"))
                return false;

            Bounds b = col.bounds;
            if (b.size.y < 1.8f && b.min.y < 0.2f) return false;
            if (b.min.y > 1.25f) return false;
            return true;
        }

        public void ActivateFog()
        {
            if (_isActive) return;
            _isActive = true;
            _remainingDrain = MaxDrainSeconds;
            _ventSeedIndices.Clear();

            // Enable low creeping ground-mist mode whenever the floor uses floor-mounted vents!
            bool anyFloorVent = false;
            for (int i = 0; i < vents.Count; i++)
                if (vents[i] != null && vents[i].IsFloorVent) { anyFloorVent = true; break; }
            _floorSpreadMode = anyFloorVent;
            Shader.SetGlobalFloat(FloorSpreadModeId, _floorSpreadMode ? 1f : 0f);

            for (int i = 0; i < vents.Count; i++)
            {
                var vent = vents[i];
                if (vent == null) continue;
                vent.SetActive(true);

                Vector3 emitPos = vent.GetEmitWorldPosition();
                int vx = WorldToGridX(emitPos.x);
                int vz = WorldToGridZ(emitPos.z);
                if (InBounds(vx, vz))
                {
                    int idx = vz * gridWidth + vx;
                    if (!_cells[idx].blocked && !_cells[idx].safeZone)
                    {
                        _ventSeedIndices.Add(idx);
                        _cells[idx].fill = Mathf.Max(_cells[idx].fill, 0.98f);
                        _cells[idx].nextFill = _cells[idx].fill;
                        // Pre-seed open adjacent cells smoothly (wider radial pooling for floor vents!)
                        float adjSeed = vent.IsFloorVent ? 0.44f : 0.28f;
                        for (int d = 0; d < 4; d++)
                        {
                            if (!_cells[idx].IsEdgeOpen(d)) continue;
                            int nIdx = (vz + DirZ[d]) * gridWidth + (vx + DirX[d]);
                            if (!_cells[nIdx].blocked && !_cells[nIdx].safeZone)
                            {
                                _cells[nIdx].fill = Mathf.Max(_cells[nIdx].fill, adjSeed);
                                _cells[nIdx].nextFill = _cells[nIdx].fill;
                            }
                        }
                    }
                }
            }

            if (_fogLoopSource != null && !_fogLoopSource.isPlaying)
                _fogLoopSource.Play();

            UploadDensityTexture();
            _uploadTimer = 0f;
        }

        [MethodReload]
        public void Update()
        {
            if (!_isActive || _cells == null)
                return;

            float dt = Time.deltaTime;
            StepFloodFill(dt);
            EvaluatePlayerDrain(dt);

            _uploadTimer += dt;
            if (_uploadTimer >= DensityUploadInterval)
            {
                _uploadTimer = 0f;
                UploadDensityTexture();
            }

            if (FloodedCellCount > 0)
            {
                UpdateShaderLights();
                RenderVolumetricBox();
            }
        }

        private void StepFloodFill(float dt)
        {
            float spreadSpeed = config != null ? config.fogSpreadSpeed : 2.1f;
            float doorDelay = config != null ? config.closedDoorDelaySeconds : 2.5f;

            for (int i = 0; i < _ventSeedIndices.Count; i++)
            {
                int idx = _ventSeedIndices[i];
                _cells[idx].fill = Mathf.Min(1f, _cells[idx].fill + spreadSpeed * dt);
            }

            for (int i = 0; i < _cells.Length; i++)
                _cells[i].nextFill = _cells[i].fill;

            int flooded = 0;

            for (int z = 0; z < gridDepth; z++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    int idx = z * gridWidth + x;
                    ref Cell c = ref _cells[idx];
                    if (c.blocked || c.safeZone) continue;

                    if (c.fill > 0.05f) flooded++;
                    if (c.fill >= 0.999f) continue;

                    bool canFillFromAnyNeighbor = false;
                    float bestSeepPreview = 0f;

                    for (int d = 0; d < 4; d++)
                    {
                        if (!c.IsEdgeOpen(d)) continue;

                        int nx = x + DirX[d];
                        int nz = z + DirZ[d];
                        int nIdx = nz * gridWidth + nx;
                        float neighborFill = _cells[nIdx].fill;

                        if (neighborFill < 0.85f) continue;

                        ExitStairsKickOpen kickDoor = c.GetEdgeKickDoor(d);
                        if (kickDoor != null)
                            continue; // Hold fog strictly inside the floor threshold (never flood the stairwell/abyss camera!)

                        DoorController door = c.GetEdgeDoor(d);
                        if (door != null && !door.IsOpen && !c.IsEdgeBreached(d))
                        {
                            float hold = c.GetEdgeHold(d) + dt;
                            c.SetEdgeHold(d, hold);
                            door.NotifyFogPressing();

                            if (hold >= doorDelay)
                            {
                                c.SetEdgeBreached(d, true);
                                canFillFromAnyNeighbor = true;
                            }
                            else
                            {
                                bestSeepPreview = Mathf.Max(bestSeepPreview, Mathf.Clamp01(hold / Mathf.Max(0.1f, doorDelay)) * 0.16f);
                            }
                        }
                        else
                        {
                            canFillFromAnyNeighbor = true;
                            break;
                        }
                    }

                    if (canFillFromAnyNeighbor)
                    {
                        float delta = spreadSpeed * 0.85f * dt;
                        c.nextFill = Mathf.Min(1f, Mathf.Max(c.fill, c.fill + delta));
                    }
                    else if (bestSeepPreview > c.nextFill)
                    {
                        c.nextFill = bestSeepPreview;
                    }
                }
            }

            for (int i = 0; i < _cells.Length; i++)
                _cells[i].fill = _cells[i].nextFill;

            FloodedCellCount = flooded;
        }

        private void UploadDensityTexture()
        {
            if (_densityTexture == null || _densityPixels == null) return;

            int texW = gridWidth * SubRes;

            for (int z = 0; z < gridDepth; z++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    int idx = z * gridWidth + x;
                    ref Cell c = ref _cells[idx];

                    float fC = (c.blocked || c.safeZone) ? 0f : c.fill;

                    // Neighbor fills ONLY across open, unobstructed edges (closed doors & walls strictly block blending!)
                    float fE = CanBlendAcrossEdge(ref c, 0) ? _cells[idx + 1].fill : fC;
                    float fW = CanBlendAcrossEdge(ref c, 1) ? _cells[idx - 1].fill : fC;
                    float fN = CanBlendAcrossEdge(ref c, 2) ? _cells[idx + gridWidth].fill : fC;
                    float fS = CanBlendAcrossEdge(ref c, 3) ? _cells[idx - gridWidth].fill : fC;

                    int baseX = x * SubRes;
                    int baseZ = z * SubRes;

                    // Dynamically seal closed Exit Stairs doorway sub-texels so fog NEVER paints over the shut steel door!
                    bool sealKickE = c.GetEdgeKickDoor(0) != null && !c.GetEdgeKickDoor(0).IsOpen;
                    bool sealKickW = c.GetEdgeKickDoor(1) != null && !c.GetEdgeKickDoor(1).IsOpen;
                    bool sealKickN = c.GetEdgeKickDoor(2) != null && !c.GetEdgeKickDoor(2).IsOpen;
                    bool sealKickS = c.GetEdgeKickDoor(3) != null && !c.GetEdgeKickDoor(3).IsOpen;

                    for (int sz = 0; sz < SubRes; sz++)
                    {
                        // Smooth weight toward North (sz=3) or South (sz=0) neighbor along open corridors
                        float vz = sz == 0 ? Mathf.Lerp(fC, fS, 0.38f)
                                 : (sz == SubRes - 1 ? Mathf.Lerp(fC, fN, 0.38f) : fC);

                        int rowOffset = (baseZ + sz) * texW + baseX;
                        for (int sx = 0; sx < SubRes; sx++)
                        {
                            float vx = sx == 0 ? Mathf.Lerp(fC, fW, 0.38f)
                                     : (sx == SubRes - 1 ? Mathf.Lerp(fC, fE, 0.38f) : fC);

                            float val = (vx + vz) * 0.5f;
                            byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(val * 255f), 0, 255);
                            // G = 255 on solid wall sub-texels + dynamically closed Exit Stairs doors
                            // B = overhead header height limit (255 = full ceiling, <240 = doorway header lintel)
                            int pIdx = rowOffset + sx;
                            byte wallByte = (_subTexelWall != null && pIdx < _subTexelWall.Length)
                                ? _subTexelWall[pIdx]
                                : (c.blocked ? (byte)255 : (byte)0);
                            if ((sealKickE && sx == SubRes - 1) || (sealKickW && sx == 0) ||
                                (sealKickN && sz == SubRes - 1) || (sealKickS && sz == 0))
                                wallByte = 255;

                            byte ceilByte = (_subTexelCeiling != null && pIdx < _subTexelCeiling.Length)
                                ? _subTexelCeiling[pIdx]
                                : (byte)255;
                            _densityPixels[pIdx] = new Color32(b, wallByte, ceilByte, 255);
                        }
                    }
                }
            }

            _densityTexture.SetPixels32(_densityPixels);
            _densityTexture.Apply(false);
        }

        /// <summary>
        /// Immediately refreshes density texture after an Exit Stairs door opens or slams shut,
        /// keeping fog strictly visible inside an open doorway and cleanly blocked when shut.
        /// </summary>
        public void ForceRefreshDensity()
        {
            if (_cells == null) return;
            UploadDensityTexture();
            if (FloodedCellCount > 0)
            {
                UpdateShaderLights();
                RenderVolumetricBox();
            }
        }

        /// <summary>
        /// Ensures dense fog is visibly surging toward the Floor 13 Exit Stairs doorway during the
        /// panic door-slam cutscene beat, without ever spawning fog past the threshold onto the stairs.
        /// </summary>
        public void SurgeFogTowardDoorwayForClimax(Vector3 doorWorldPos)
        {
            if (_cells == null) return;
            if (!_isActive) ActivateFog();

            int floodedBoost = 0;
            for (int z = 0; z < gridDepth; z++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    int idx = z * gridWidth + x;
                    ref Cell c = ref _cells[idx];
                    if (c.blocked || c.safeZone) continue;

                    Vector3 cw = GridToWorldCenter(x, z, 1.0f);
                    float dx = cw.x - doorWorldPos.x; // Strictly inside Floor 13 (+X side of door!)
                    float dz = Mathf.Abs(cw.z - doorWorldPos.z);
                    if (dx < -0.02f && dz <= 8.0f)
                    {
                        // Keep stairwell landing & ascending stairs crystal clear!
                        c.fill = 0f;
                        c.nextFill = 0f;
                        continue;
                    }
                    if (dx >= 0.05f && dx <= 7.0f && dz <= 3.6f)
                    {
                        // Feather right behind the open doorway so smoke billows organically instead of a flat slab
                        float t = Mathf.Clamp01((dx - 0.35f) / 5.0f);
                        float target = Mathf.Lerp(0.46f, 0.94f, t);
                        if (c.fill < target)
                        {
                            c.fill = target;
                            c.nextFill = target;
                        }
                    }
                    if (c.fill > 0.05f) floodedBoost++;
                }
            }

            FloodedCellCount = Mathf.Max(FloodedCellCount, floodedBoost);
            UploadDensityTexture();
            UpdateShaderLights();
            RenderVolumetricBox();
        }

        private static bool CanBlendAcrossEdge(ref Cell c, int dir)
        {
            if (!c.IsEdgeOpen(dir)) return false;
            var kick = c.GetEdgeKickDoor(dir);
            if (kick != null && !kick.IsOpen) return false;
            var door = c.GetEdgeDoor(dir);
            if (door != null && !door.IsOpen && !c.IsEdgeBreached(dir)) return false;
            return true;
        }

        private void UpdateShaderLights()
        {
            var activeMat = ActiveFogMaterial;
            if (activeMat == null) return;

            if (_flashlightSpot != null && _flashlightSpot.enabled)
            {
                Transform ft = _flashlightSpot.transform;
                float cosOuter = Mathf.Cos(_flashlightSpot.spotAngle * 0.5f * Mathf.Deg2Rad);
                float cosInner = Mathf.Cos(_flashlightSpot.innerSpotAngle * 0.5f * Mathf.Deg2Rad);
                activeMat.SetVector(FlashlightPosId, new Vector4(ft.position.x, ft.position.y, ft.position.z, 1f));
                activeMat.SetVector(FlashlightDirId, new Vector4(ft.forward.x, ft.forward.y, ft.forward.z, _flashlightSpot.range));
                activeMat.SetVector(FlashlightConeId, new Vector4(cosOuter, cosInner, _flashlightSpot.intensity, 0f));
                activeMat.SetColor(FlashlightColorId, _flashlightSpot.color);
            }
            else
            {
                activeMat.SetVector(FlashlightPosId, Vector4.zero);
            }

            int count = 0;
            for (int i = 0; i < _trackedPointLights.Count && count < MaxFogLights; i++)
            {
                var l = _trackedPointLights[i];
                if (l == null || !l.enabled || l.intensity <= 0.01f) continue;

                Vector3 p = l.transform.position;
                _lightPosRangeBuffer[count] = new Vector4(p.x, p.y, p.z, l.range);
                // Soft-cap scatter intensity so bright EXIT signs cast a subtle eerie halo inside smoke
                // instead of flooding the entire Elevator doorway with flat solid green!
                float cap = l.name.Contains("Exit") ? 0.55f : 1.6f;
                float scatterInt = Mathf.Min(l.intensity, cap);
                Color c = l.color * scatterInt;
                _lightColorBuffer[count] = new Vector4(c.r, c.g, c.b, 1f);
                count++;
            }

            activeMat.SetInt(FogLightCountId, count);
            activeMat.SetVectorArray(FogLightPosRangeId, _lightPosRangeBuffer);
            activeMat.SetVectorArray(FogLightColorsId, _lightColorBuffer);
        }

        private void SyncVolumeRenderer(Vector3 center, Vector3 size)
        {
            if (_volumeGo == null)
            {
                _volumeGo = new GameObject("VolumetricFogVolume");
                _volumeGo.transform.SetParent(transform, false);
                _volumeMf = _volumeGo.AddComponent<MeshFilter>();
                _volumeMr = _volumeGo.AddComponent<MeshRenderer>();
                _volumeMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _volumeMr.receiveShadows = false;
                _volumeMr.enabled = false;
            }
            _volumeGo.transform.position = center;
            _volumeGo.transform.rotation = Quaternion.identity;
            _volumeGo.transform.localScale = size;
            _volumeMf.sharedMesh = _volumeBoxMesh;
            _volumeMr.sharedMaterial = ActiveFogMaterial;
        }

        private void RenderVolumetricBox()
        {
            var activeMat = ActiveFogMaterial;
            if (activeMat == null || _volumeBoxMesh == null) return;
            if (_volumeMr == null)
            {
                Vector3 volSize = new Vector3(gridWidth * cellSize, ceilingHeight, gridDepth * cellSize);
                SyncVolumeRenderer(gridOrigin + volSize * 0.5f, volSize);
            }
            if (_volumeMr != null)
            {
                _volumeMr.sharedMaterial = activeMat;
                _volumeMr.enabled = true;
            }
        }

        private void EvaluatePlayerDrain(float dt)
        {
            if (playerTransform == null) return;
            var glm = GameLoopManager.Instance;
            if (glm != null && glm.CurrentPhase != FloorPhase.Escape)
            {
                _playerInFog = false;
                UpdateFogAudio(0f, false);
                return;
            }

            bool inSafeZone = elevator != null && elevator.IsInsideSafeZone(playerTransform.position);
            float cellFill = inSafeZone ? 0f : SampleFogAtWorldPosition(playerTransform.position);
            _playerInFog = !inSafeZone && cellFill >= 0.35f;

            if (_playerInFog && !_cutscenePaused)
            {
                _remainingDrain = Mathf.Max(0f, _remainingDrain - dt);
                glm?.NotifyPlayerDrainChanged(NormalizedHealth, true);

                if (_remainingDrain <= 0f)
                    glm?.TriggerPlayerDeath();
                else
                    glm?.NotifyPlayerInFog(NormalizedHealth);
            }
            else
            {
                glm?.NotifyPlayerDrainChanged(NormalizedHealth, false);
            }

            float nearestFogFactor = ComputeProximityFactor(playerTransform.position);
            UpdateFogAudio(nearestFogFactor, _playerInFog);
        }

        private void UpdateFogAudio(float proximity, bool inFog)
        {
            if (_fogLoopSource != null)
            {
                float targetVol = (Mathf.Lerp(0.06f, 0.52f, proximity) + (inFog ? 0.25f : 0f)) * _audioVolumeMultiplier * GameSettingsManager.AmbienceVolumeScale;
                _fogLoopSource.volume = Mathf.Lerp(_fogLoopSource.volume, targetVol, Time.deltaTime * 4f);
            }

            if (_heartbeatSource != null)
            {
                float missingHealth = 1f - NormalizedHealth;
                bool playBeat = (inFog || missingHealth > 0.2f) && _audioVolumeMultiplier > 0.001f;
                if (playBeat && !_heartbeatSource.isPlaying)
                    _heartbeatSource.Play();

                float targetBeatVol = playBeat ? Mathf.Lerp(0.12f, 0.85f, Mathf.Max(missingHealth, inFog ? 0.4f : 0f)) * _audioVolumeMultiplier * GameSettingsManager.SfxVolumeScale : 0f;
                _heartbeatSource.volume = Mathf.Lerp(_heartbeatSource.volume, targetBeatVol, Time.deltaTime * 5f);
                _heartbeatSource.pitch = Mathf.Lerp(0.9f, 1.55f, missingHealth);
            }
        }

        private float ComputeProximityFactor(Vector3 worldPos)
        {
            int cx = WorldToGridX(worldPos.x);
            int cz = WorldToGridZ(worldPos.z);
            float maxNearby = 0f;

            for (int dz = -4; dz <= 4; dz++)
            {
                for (int dx = -4; dx <= 4; dx++)
                {
                    int nx = cx + dx;
                    int nz = cz + dz;
                    if (!InBounds(nx, nz)) continue;
                    float f = _cells[nz * gridWidth + nx].fill;
                    if (f > 0.05f)
                    {
                        float dist = Mathf.Sqrt(dx * dx + dz * dz);
                        float prox = f * Mathf.Clamp01(1f - dist / 5.5f);
                        if (prox > maxNearby) maxNearby = prox;
                    }
                }
            }
            return maxNearby;
        }

        public float SampleFogAtWorldPosition(Vector3 worldPos)
        {
            int x = WorldToGridX(worldPos.x);
            int z = WorldToGridZ(worldPos.z);
            if (!InBounds(x, z)) return 0f;
            return _cells[z * gridWidth + x].fill;
        }

        private int WorldToGridX(float wx) => Mathf.FloorToInt((wx - gridOrigin.x) / cellSize);
        private int WorldToGridZ(float wz) => Mathf.FloorToInt((wz - gridOrigin.z) / cellSize);
        private bool InBounds(int x, int z) => x >= 0 && x < gridWidth && z >= 0 && z < gridDepth;

        private Vector3 GridToWorldCenter(int x, int z, float y)
        {
            return new Vector3(
                gridOrigin.x + (x + 0.5f) * cellSize,
                gridOrigin.y + y,
                gridOrigin.z + (z + 0.5f) * cellSize
            );
        }

        private static Mesh BuildUnitCubeMesh()
        {
            var mesh = new Mesh { name = "VolumetricFogBoundsCube" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, -0.5f),
                new Vector3( 0.5f, -0.5f, -0.5f),
                new Vector3( 0.5f,  0.5f, -0.5f),
                new Vector3(-0.5f,  0.5f, -0.5f),
                new Vector3(-0.5f, -0.5f,  0.5f),
                new Vector3( 0.5f, -0.5f,  0.5f),
                new Vector3( 0.5f,  0.5f,  0.5f),
                new Vector3(-0.5f,  0.5f,  0.5f)
            };
            mesh.triangles = new[]
            {
                0, 2, 1, 0, 3, 2, // Back
                5, 7, 4, 5, 6, 7, // Front
                4, 3, 0, 4, 7, 3, // Left
                1, 6, 5, 1, 2, 6, // Right
                3, 6, 2, 3, 7, 6, // Top
                4, 1, 5, 4, 0, 1  // Bottom
            };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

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
            public float speedVariation; // Deterministic organic wave irregularity (0.78..1.24)

            public bool edgeOpen0, edgeOpen1, edgeOpen2, edgeOpen3;
            public DoorController edgeDoor0, edgeDoor1, edgeDoor2, edgeDoor3;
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
        private float _remainingDrain;
        private bool _playerInFog;
        private float _uploadTimer;
        private const float DensityUploadInterval = 0.05f; // 20 Hz GPU upload prevents PCIe spikes at high FPS

        // Volumetric Raymarch resources
        private Texture2D _densityTexture;
        private Color32[] _densityPixels;
        private float[] _densityWork;
        private float[] _densityBlur;
        private Mesh _volumeBoxMesh;
        private Matrix4x4 _volumeMatrix;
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

        private AudioSource _fogLoopSource;
        private AudioSource _heartbeatSource;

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
                _densityTexture = new Texture2D(texW, texH, TextureFormat.R8, false, true)
                {
                    name = "FogDensityVolume",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                _densityPixels = new Color32[texW * texH];
                _densityWork = new float[texW * texH];
                _densityBlur = new float[texW * texH];
            }

            System.Array.Clear(_densityPixels, 0, _densityPixels.Length);
            _densityTexture.SetPixels32(_densityPixels);
            _densityTexture.Apply(false);

            if (_volumeBoxMesh == null) _volumeBoxMesh = BuildUnitCubeMesh();
            Vector3 volSize = new Vector3(gridWidth * cellSize, ceilingHeight, gridDepth * cellSize);
            Vector3 volCenter = gridOrigin + volSize * 0.5f;
            _volumeMatrix = Matrix4x4.TRS(volCenter, Quaternion.identity, volSize);

            if (fogCellMaterial != null)
            {
                fogCellMaterial.SetTexture(DensityTexId, _densityTexture);
                fogCellMaterial.SetVector(VolumeMinId, gridOrigin);
                fogCellMaterial.SetVector(VolumeMaxId, gridOrigin + volSize);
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
            if (elevator != null)
            {
                var l = elevator.GetComponentInChildren<Light>(true);
                if (l != null) _trackedPointLights.Add(l);
            }
        }

        private void SetupVolumeResources()
        {
            int texW = gridWidth * SubRes;
            int texH = gridDepth * SubRes;

            _densityTexture = new Texture2D(texW, texH, TextureFormat.R8, false, true)
            {
                name = "FogDensityVolume",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _densityPixels = new Color32[texW * texH];
            _densityWork = new float[texW * texH];
            _densityBlur = new float[texW * texH];
            _densityTexture.SetPixels32(_densityPixels);
            _densityTexture.Apply(false);

            _volumeBoxMesh = BuildUnitCubeMesh();
            Vector3 volSize = new Vector3(gridWidth * cellSize, ceilingHeight, gridDepth * cellSize);
            Vector3 volCenter = gridOrigin + volSize * 0.5f;
            _volumeMatrix = Matrix4x4.TRS(volCenter, Quaternion.identity, volSize);

            if (fogCellMaterial != null)
            {
                fogCellMaterial.SetTexture(DensityTexId, _densityTexture);
                fogCellMaterial.SetVector(VolumeMinId, gridOrigin);
                fogCellMaterial.SetVector(VolumeMaxId, gridOrigin + volSize);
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

        private void ApplyMaterialColors()
        {
            if (fogCellMaterial == null || config == null) return;
            fogCellMaterial.SetColor(DarkCoreColorId, config.fogBodyColor);
            fogCellMaterial.SetColor(RimScatterColorId, config.fogEdgeColor);
        }

        public void BakeGrid()
        {
            _cells = new Cell[gridWidth * gridDepth];
            Bounds safeBounds = elevator != null ? elevator.GetSafeZoneWorldBounds() : new Bounds(Vector3.one * 9999f, Vector3.zero);

            Vector3 centerCheckExtents = new Vector3(cellSize * 0.25f, 0.45f, cellSize * 0.25f);
            for (int z = 0; z < gridDepth; z++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    int idx = z * gridWidth + x;
                    float hash = Mathf.Sin(x * 12.9898f + z * 78.233f) * 43758.5453f;
                    float frac = hash - Mathf.Floor(hash);
                    _cells[idx].speedVariation = Mathf.Lerp(0.78f, 1.24f, frac);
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

                        CheckEdgeSegment(from, dir / dist, dist, ref hitWall, ref foundDoor);
                        if (!hitWall && foundDoor == null)
                            CheckEdgeSegment(to, -(dir / dist), dist, ref hitWall, ref foundDoor);

                        if (foundDoor != null)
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
        }

        private void CheckEdgeSegment(Vector3 origin, Vector3 dir, float dist, ref bool hitWall, ref DoorController foundDoor)
        {
            var hits = Physics.RaycastAll(origin, dir, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null) continue;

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
            if (col.GetComponentInParent<LightSwitch>() != null) return false;
            if (col.GetComponentInParent<FogVent>() != null) return false;
            if (col.GetComponentInParent<ElevatorButton>() != null) return false;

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
                        // Start low and spill outward organically instead of popping in as a tall vertical block
                        _cells[idx].fill = Mathf.Max(_cells[idx].fill, 0.34f);
                        _cells[idx].nextFill = _cells[idx].fill;
                    }
                }
            }

            if (_fogLoopSource != null && !_fogLoopSource.isPlaying)
                _fogLoopSource.Play();

            _uploadTimer = DensityUploadInterval; // Upload immediately on activation frame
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
                _cells[idx].fill = Mathf.Min(1f, _cells[idx].fill + spreadSpeed * 0.65f * dt);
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

                    if (c.fill > 0.04f) flooded++;
                    if (c.fill >= 0.999f) continue;

                    float maxDrivingFill = 0f;
                    float flux = 0f;
                    float bestSeepPreview = 0f;

                    // Continuous cardinal diffusion (replaces rigid binary 0.85 threshold!)
                    for (int d = 0; d < 4; d++)
                    {
                        if (!c.IsEdgeOpen(d)) continue;

                        int nx = x + DirX[d];
                        int nz = z + DirZ[d];
                        int nIdx = nz * gridWidth + nx;
                        float neighborFill = _cells[nIdx].fill;
                        if (neighborFill < 0.14f) continue;

                        DoorController door = c.GetEdgeDoor(d);
                        if (door != null && !door.IsOpen && !c.IsEdgeBreached(d))
                        {
                            if (neighborFill < 0.45f) continue;
                            float hold = c.GetEdgeHold(d) + dt;
                            c.SetEdgeHold(d, hold);
                            door.NotifyFogPressing();

                            if (hold >= doorDelay)
                            {
                                c.SetEdgeBreached(d, true);
                                if (neighborFill > maxDrivingFill) maxDrivingFill = neighborFill;
                                flux += Mathf.Max(0f, neighborFill - c.fill);
                            }
                            else
                            {
                                bestSeepPreview = Mathf.Max(bestSeepPreview, Mathf.Clamp01(hold / Mathf.Max(0.1f, doorDelay)) * 0.14f);
                            }
                        }
                        else
                        {
                            if (neighborFill > maxDrivingFill) maxDrivingFill = neighborFill;
                            flux += Mathf.Max(0f, neighborFill - c.fill);
                        }
                    }

                    // Diagonal open-corner flow (only when both intermediate cardinal paths are clear & unblocked — ZERO wall bleed!)
                    if (x + 1 < gridWidth && z + 1 < gridDepth) AddDiagFlow(ref c, idx, x + 1, z + 1, 0, 2, ref maxDrivingFill, ref flux);
                    if (x - 1 >= 0 && z + 1 < gridDepth) AddDiagFlow(ref c, idx, x - 1, z + 1, 1, 2, ref maxDrivingFill, ref flux);
                    if (x + 1 < gridWidth && z - 1 >= 0) AddDiagFlow(ref c, idx, x + 1, z - 1, 0, 3, ref maxDrivingFill, ref flux);
                    if (x - 1 >= 0 && z - 1 >= 0) AddDiagFlow(ref c, idx, x - 1, z - 1, 1, 3, ref maxDrivingFill, ref flux);

                    if (maxDrivingFill > 0.01f && flux > 0f)
                    {
                        // Organic rate matches preset speed (slow eerie creep on Floor 3!) with rounded leading edge
                        float driving = Mathf.Clamp01(maxDrivingFill + 0.12f);
                        float rate = spreadSpeed * c.speedVariation * Mathf.Lerp(0.18f, 0.56f, driving);
                        c.nextFill = Mathf.Min(1f, Mathf.Max(c.fill, c.fill + rate * dt * Mathf.Clamp(flux, 0.14f, 0.85f)));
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

        private void AddDiagFlow(ref Cell c, int idx, int dx, int dz, int dirA, int dirB, ref float maxDrivingFill, ref float flux)
        {
            if (!CanBlendAcrossEdge(ref c, dirA) || !CanBlendAcrossEdge(ref c, dirB)) return;
            int nIdxA = idx + DirZ[dirA] * gridWidth + DirX[dirA];
            int nIdxB = idx + DirZ[dirB] * gridWidth + DirX[dirB];
            if (!CanBlendAcrossEdge(ref _cells[nIdxA], dirB) || !CanBlendAcrossEdge(ref _cells[nIdxB], dirA)) return;

            int dIdx = dz * gridWidth + dx;
            if (_cells[dIdx].blocked || _cells[dIdx].safeZone) return;
            float df = _cells[dIdx].fill;
            if (df < 0.18f) return;

            if (df > maxDrivingFill) maxDrivingFill = df * 0.95f;
            flux += Mathf.Max(0f, df - c.fill) * 0.48f;
        }

        private void UploadDensityTexture()
        {
            if (_densityTexture == null || _densityPixels == null) return;

            int texW = gridWidth * SubRes;
            int texH = gridDepth * SubRes;
            if (_densityWork == null || _densityWork.Length != texW * texH)
            {
                _densityWork = new float[texW * texH];
                _densityBlur = new float[texW * texH];
            }

            // Pass 1: Edge-aware C0-continuous corner bilinear fill (eliminates flat 1m square plateaus with 0% wall bleed!)
            for (int z = 0; z < gridDepth; z++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    int idx = z * gridWidth + x;
                    ref Cell c = ref _cells[idx];
                    int baseX = x * SubRes;
                    int baseZ = z * SubRes;

                    if (c.blocked || c.safeZone)
                    {
                        for (int sz = 0; sz < SubRes; sz++)
                        {
                            int rowOffset = (baseZ + sz) * texW + baseX;
                            for (int sx = 0; sx < SubRes; sx++)
                                _densityWork[rowOffset + sx] = 0f;
                        }
                        continue;
                    }

                    float fC = c.fill;
                    float cSW = ComputeCornerFill(x, z, -1, -1, 1, 3, fC);
                    float cSE = ComputeCornerFill(x, z, 1, -1, 0, 3, fC);
                    float cNW = ComputeCornerFill(x, z, -1, 1, 1, 2, fC);
                    float cNE = ComputeCornerFill(x, z, 1, 1, 0, 2, fC);

                    for (int sz = 0; sz < SubRes; sz++)
                    {
                        float v = (sz + 0.5f) / SubRes;
                        int rowOffset = (baseZ + sz) * texW + baseX;
                        for (int sx = 0; sx < SubRes; sx++)
                        {
                            float u = (sx + 0.5f) / SubRes;
                            float bot = Mathf.Lerp(cSW, cSE, u);
                            float top = Mathf.Lerp(cNW, cNE, u);
                            _densityWork[rowOffset + sx] = Mathf.Lerp(bot, top, v);
                        }
                    }
                }
            }

            // Pass 2: Lightweight edge-aware smoothing strictly over open nonzero texels (0% bleed into blocked wall texels!)
            for (int py = 0; py < texH; py++)
            {
                int row = py * texW;
                for (int px = 0; px < texW; px++)
                {
                    int i = row + px;
                    float center = _densityWork[i];
                    if (center <= 0.0001f)
                    {
                        _densityBlur[i] = 0f;
                        continue;
                    }

                    float sum = center * 2.0f;
                    float w = 2.0f;
                    if (px > 0 && _densityWork[i - 1] > 0.0001f) { sum += _densityWork[i - 1]; w += 1f; }
                    if (px + 1 < texW && _densityWork[i + 1] > 0.0001f) { sum += _densityWork[i + 1]; w += 1f; }
                    if (py > 0 && _densityWork[i - texW] > 0.0001f) { sum += _densityWork[i - texW]; w += 1f; }
                    if (py + 1 < texH && _densityWork[i + texW] > 0.0001f) { sum += _densityWork[i + texW]; w += 1f; }

                    _densityBlur[i] = sum / w;
                }
            }

            for (int i = 0; i < _densityPixels.Length; i++)
            {
                byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(_densityBlur[i] * 255f), 0, 255);
                _densityPixels[i] = new Color32(b, 0, 0, 255);
            }

            _densityTexture.SetPixels32(_densityPixels);
            _densityTexture.Apply(false);
        }

        private float ComputeCornerFill(int x, int z, int ox, int oz, int dirX, int dirZ, float fC)
        {
            int idx = z * gridWidth + x;
            ref Cell c = ref _cells[idx];
            float sum = fC;
            float count = 1f;

            bool openX = CanBlendAcrossEdge(ref c, dirX);
            bool openZ = CanBlendAcrossEdge(ref c, dirZ);

            if (openX)
            {
                int nx = x + ox;
                if (InBounds(nx, z))
                {
                    int nIdx = z * gridWidth + nx;
                    if (!_cells[nIdx].blocked && !_cells[nIdx].safeZone) { sum += _cells[nIdx].fill; count += 1f; }
                }
            }
            if (openZ)
            {
                int nz = z + oz;
                if (InBounds(x, nz))
                {
                    int nIdx = nz * gridWidth + x;
                    if (!_cells[nIdx].blocked && !_cells[nIdx].safeZone) { sum += _cells[nIdx].fill; count += 1f; }
                }
            }
            if (openX && openZ && InBounds(x + ox, z + oz))
            {
                int nIdxX = z * gridWidth + (x + ox);
                int nIdxZ = (z + oz) * gridWidth + x;
                if (CanBlendAcrossEdge(ref _cells[nIdxX], dirZ) && CanBlendAcrossEdge(ref _cells[nIdxZ], dirX))
                {
                    int dIdx = (z + oz) * gridWidth + (x + ox);
                    if (!_cells[dIdx].blocked && !_cells[dIdx].safeZone) { sum += _cells[dIdx].fill; count += 1f; }
                }
            }

            return sum / count;
        }

        private static bool CanBlendAcrossEdge(ref Cell c, int dir)
        {
            if (!c.IsEdgeOpen(dir)) return false;
            var door = c.GetEdgeDoor(dir);
            if (door != null && !door.IsOpen && !c.IsEdgeBreached(dir)) return false;
            return true;
        }

        private void UpdateShaderLights()
        {
            if (fogCellMaterial == null) return;

            if (_flashlightSpot != null && _flashlightSpot.enabled)
            {
                Transform ft = _flashlightSpot.transform;
                float cosOuter = Mathf.Cos(_flashlightSpot.spotAngle * 0.5f * Mathf.Deg2Rad);
                float cosInner = Mathf.Cos(_flashlightSpot.innerSpotAngle * 0.5f * Mathf.Deg2Rad);
                fogCellMaterial.SetVector(FlashlightPosId, new Vector4(ft.position.x, ft.position.y, ft.position.z, 1f));
                fogCellMaterial.SetVector(FlashlightDirId, new Vector4(ft.forward.x, ft.forward.y, ft.forward.z, _flashlightSpot.range));
                fogCellMaterial.SetVector(FlashlightConeId, new Vector4(cosOuter, cosInner, _flashlightSpot.intensity, 0f));
                fogCellMaterial.SetColor(FlashlightColorId, _flashlightSpot.color);
            }
            else
            {
                fogCellMaterial.SetVector(FlashlightPosId, Vector4.zero);
            }

            int count = 0;
            for (int i = 0; i < _trackedPointLights.Count && count < MaxFogLights; i++)
            {
                var l = _trackedPointLights[i];
                if (l == null || !l.enabled || l.intensity <= 0.01f) continue;

                Vector3 p = l.transform.position;
                _lightPosRangeBuffer[count] = new Vector4(p.x, p.y, p.z, l.range);
                // Soft-compress high-intensity strobe beacons so dark smoke stays ominous instead of blowing out pink!
                float clampedIntensity = Mathf.Min(l.intensity, 1.85f);
                Color c = l.color * clampedIntensity;
                _lightColorBuffer[count] = new Vector4(c.r, c.g, c.b, 1f);
                count++;
            }

            fogCellMaterial.SetInt(FogLightCountId, count);
            fogCellMaterial.SetVectorArray(FogLightPosRangeId, _lightPosRangeBuffer);
            fogCellMaterial.SetVectorArray(FogLightColorsId, _lightColorBuffer);
        }

        private void RenderVolumetricBox()
        {
            if (fogCellMaterial == null || _volumeBoxMesh == null) return;
            Graphics.DrawMesh(_volumeBoxMesh, _volumeMatrix, fogCellMaterial, 0);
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

            if (_playerInFog)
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
                float targetVol = Mathf.Lerp(0.06f, 0.52f, proximity) + (inFog ? 0.25f : 0f);
                _fogLoopSource.volume = Mathf.Lerp(_fogLoopSource.volume, targetVol, Time.deltaTime * 4f);
            }

            if (_heartbeatSource != null)
            {
                float missingHealth = 1f - NormalizedHealth;
                bool playBeat = inFog || missingHealth > 0.2f;
                if (playBeat && !_heartbeatSource.isPlaying)
                    _heartbeatSource.Play();

                float targetBeatVol = playBeat ? Mathf.Lerp(0.12f, 0.85f, Mathf.Max(missingHealth, inFog ? 0.4f : 0f)) : 0f;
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

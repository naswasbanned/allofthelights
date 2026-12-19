using System.Collections.Generic;
using Unity.Pipeline.MethodReload;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Airtight 2D grid flood-fill fog wave originating strictly from FogVent grilles and flowing
    /// through open corridors and doorways (4-directional edge-tested against walls & doors).
    /// Closed doors hold back fog for config.closedDoorDelaySeconds; elevator cabin SafeZone never floods.
    /// </summary>
    public class FogFloodFillSystem : MonoBehaviour
    {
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

            // Per-edge wall & door passability (indices 0..3 = E, W, N, S)
            public bool edgeOpen0;
            public bool edgeOpen1;
            public bool edgeOpen2;
            public bool edgeOpen3;

            public DoorController edgeDoor0;
            public DoorController edgeDoor1;
            public DoorController edgeDoor2;
            public DoorController edgeDoor3;

            public float edgeHold0;
            public float edgeHold1;
            public float edgeHold2;
            public float edgeHold3;

            public bool edgeBreached0;
            public bool edgeBreached1;
            public bool edgeBreached2;
            public bool edgeBreached3;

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

        private Mesh _quadMesh;
        private readonly List<Matrix4x4> _renderMatrices = new List<Matrix4x4>(2048);
        private readonly List<float> _renderFills = new List<float>(2048);
        private readonly Matrix4x4[] _batchMatrices = new Matrix4x4[1023];
        private readonly float[] _batchFills = new float[1023];
        private MaterialPropertyBlock _mpb;
        private static readonly int FillPropId = Shader.PropertyToID("_Fill");
        private static readonly int BodyColorPropId = Shader.PropertyToID("_BodyColor");
        private static readonly int EdgeColorPropId = Shader.PropertyToID("_EdgeColor");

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

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _quadMesh = BuildQuadMesh();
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
            if (vents.Count == 0) vents.AddRange(FindObjectsByType<FogVent>(FindObjectsSortMode.None));
            if (doors.Count == 0) doors.AddRange(FindObjectsByType<DoorController>(FindObjectsSortMode.None));

            ApplyMaterialColors();
            BakeGrid();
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
            fogCellMaterial.SetColor(BodyColorPropId, config.fogBodyColor);
            fogCellMaterial.SetColor(EdgeColorPropId, config.fogEdgeColor);
        }

        public void BakeGrid()
        {
            _cells = new Cell[gridWidth * gridDepth];
            Bounds safeBounds = elevator != null ? elevator.GetSafeZoneWorldBounds() : new Bounds(Vector3.one * 9999f, Vector3.zero);

            // Pass 1: Detect SafeZone cells & solid-interior blocked cells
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

                    // Check if cell has a floor beneath it (prevents flooding outside building footprint!)
                    if (!Physics.Raycast(new Vector3(center.x, 1.0f, center.z), Vector3.down, 2.0f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        _cells[idx].blocked = true;
                        continue;
                    }

                    // Solid wall/column filling the center of the cell (checked at mid-upper height 1.55m so low desks don't block fog)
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

            // Pass 2: Airtight Edge Passability — raycast between every adjacent cardinal pair (catches thin walls on grid boundaries!)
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

                        // Check both directions along the edge so backfaces of thin walls/doors can never be missed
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
                {
                    hitWall = true;
                }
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

            // Low furniture / desks / ducts with clearance do not seal a room airtight; full walls & locked stair doors do
            Bounds b = col.bounds;
            if (b.size.y < 1.8f && b.min.y < 0.2f) return false; // low table/desk/cubicle divider
            if (b.min.y > 1.25f) return false; // overhead duct/header/ceiling fixture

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

                // Seed ONLY the single exact walkable cell directly in front of the vent grille!
                Vector3 emitPos = vent.GetEmitWorldPosition();
                int vx = WorldToGridX(emitPos.x);
                int vz = WorldToGridZ(emitPos.z);
                if (InBounds(vx, vz))
                {
                    int idx = vz * gridWidth + vx;
                    if (!_cells[idx].blocked && !_cells[idx].safeZone)
                    {
                        _ventSeedIndices.Add(idx);
                        _cells[idx].fill = Mathf.Max(_cells[idx].fill, 0.75f);
                        _cells[idx].nextFill = _cells[idx].fill;
                    }
                }
            }

            if (_fogLoopSource != null && !_fogLoopSource.isPlaying)
                _fogLoopSource.Play();
        }

        [MethodReload]
        public void Update()
        {
            if (!_isActive || _cells == null)
                return;

            float dt = Time.deltaTime;
            StepFloodFill(dt);
            EvaluatePlayerDrain(dt);
            RenderFogCells();
        }

        private void StepFloodFill(float dt)
        {
            float spreadSpeed = config != null ? config.fogSpreadSpeed : 2.1f;
            float doorDelay = config != null ? config.closedDoorDelaySeconds : 2.5f;

            // Continuously pump fog strictly from the registered vent-outlet cells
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

                    // Check ONLY passable cardinal edges (zero wall-clipping, zero diagonal corner leaks!)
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
                                bestSeepPreview = Mathf.Max(bestSeepPreview, Mathf.Clamp01(hold / Mathf.Max(0.1f, doorDelay)) * 0.18f);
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
                {
                    glm?.TriggerPlayerDeath();
                }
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

        private void RenderFogCells()
        {
            if (fogCellMaterial == null || _quadMesh == null) return;

            _renderMatrices.Clear();
            _renderFills.Clear();

            // Strictly <= 0.96 * cellSize rotated at 45°/135° so half-projection (0.34m) stays strictly inside 0.25m walls (0.375m) -> ZERO visual wall bleed!
            float quadWidth = cellSize * 0.96f;
            float fullHeight = ceilingHeight * 0.94f;
            Quaternion rotA = Quaternion.Euler(0f, 45f, 0f);
            Quaternion rotB = Quaternion.Euler(0f, 135f, 0f);
            Quaternion rotFloor = Quaternion.Euler(90f, 0f, 0f);
            Vector3 floorScale = new Vector3(cellSize * 0.94f, cellSize * 0.94f, 1f);

            for (int z = 0; z < gridDepth; z++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    float fill = _cells[z * gridWidth + x].fill;
                    if (fill <= 0.03f) continue;

                    float h = Mathf.Lerp(0.45f, fullHeight, Mathf.Sqrt(fill));
                    Vector3 center = GridToWorldCenter(x, z, h * 0.5f);
                    Vector3 scale = new Vector3(quadWidth, h, 1f);

                    _renderMatrices.Add(Matrix4x4.TRS(center, rotA, scale));
                    _renderFills.Add(fill);

                    _renderMatrices.Add(Matrix4x4.TRS(center, rotB, scale));
                    _renderFills.Add(fill);

                    // Low hugging floor mist sheet contained inside cell
                    _renderMatrices.Add(Matrix4x4.TRS(GridToWorldCenter(x, z, 0.14f), rotFloor, floorScale));
                    _renderFills.Add(fill * 0.9f);
                }
            }

            int total = _renderMatrices.Count;
            int offset = 0;
            while (offset < total)
            {
                int batchCount = Mathf.Min(1023, total - offset);
                for (int i = 0; i < batchCount; i++)
                {
                    _batchMatrices[i] = _renderMatrices[offset + i];
                    _batchFills[i] = _renderFills[offset + i];
                }

                _mpb.Clear();
                _mpb.SetFloatArray(FillPropId, _batchFills);
                Graphics.DrawMeshInstanced(_quadMesh, 0, fogCellMaterial, _batchMatrices, batchCount, _mpb);
                offset += batchCount;
            }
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

        private static Mesh BuildQuadMesh()
        {
            var mesh = new Mesh { name = "FogQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Data-driven definition of a single building floor (Hotel Lobby, Floor 1, Floor 2, Secret Floor, etc.).
    /// Paired with a self-contained floor layout prefab aligned to the persistent Elevator doorway at (-14, 0, -6).
    /// </summary>
    [CreateAssetMenu(fileName = "FloorDef", menuName = "All of the Lights/Floor Definition")]
    public class FloorDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public string floorId = "floor_1";
        [Tooltip("Short code shown on the digital elevator indicator (e.g. L, 1, 2, ?).")]
        public string floorDisplayCode = "1";
        public string floorTitle = "Floor 1";
        [TextArea(2, 3)]
        public string description = "Standard night shift floor.";

        [Header("Progression & Behavior")]
        [Tooltip("If true, this floor is a calm opening/hub (no switches required, no fog, elevator immediately unlocked).")]
        public bool isSafeLobby = false;
        [Tooltip("If false (e.g. Tutorial Floors 1-2), turning off the last switch unlocks the elevator with NO fog threat.")]
        public bool enableFog = true;
        public FloorConfigSO floorConfig;
        public GameObject layoutPrefab;

        [Header("Volumetric Fog Grid Bounds")]
        public Vector3 fogGridOrigin = new Vector3(-18f, 0f, -11f);
        public int fogGridWidth = 33;
        public int fogGridDepth = 24;
        public float fogCellSize = 1.0f;
        public float fogCeilingHeight = 3.2f;

        [Header("Optional Spawn Override")]
        public bool overrideSpawnPoint = false;
        public Vector3 spawnWorldPosition = new Vector3(-12.2f, 0.05f, -6.0f);
        public float spawnYaw = 90f;
    }
}

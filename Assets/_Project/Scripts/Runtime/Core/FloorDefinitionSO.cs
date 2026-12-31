using UnityEngine;

namespace AllOfTheLights
{
    public enum OutdoorFogMood
    {
        None,
        Day,
        Dusk,
        Night,
        Golden,
        PureWhite
    }

    public enum WatcherMode
    {
        None,
        IntroRoom,
        Roaming
    }

    public enum FloorPostFilterPreset
    {
        None,
        BackroomsGrainy,
        SuburbanNostalgic,
        PoolroomsShinyBlue,
        BrutalistSwitchCanyon,
        CavePlayground,
        DeadMallPastel,
        CrimsonWaitingRoom,
        InfiniteWhiteAtrium
    }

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
        [Tooltip("If false (e.g. Tutorial Floors 1-2 & Outdoor Act 4 floors), turning off the last switch unlocks the elevator with NO fog threat.")]
        public bool enableFog = true;
        [Tooltip("If true (Outdoor sunlit Act 4 floors), flipping all switches plays generator-down SFX & turns off lamps but keeps natural daylight bright (no auto-flashlight).")]
        public bool preserveDaylightOnEscape = false;
        [Tooltip("If true (Indoor floors with floor grates), volumetric fog hugs the ground first and creeps upward from floor vents.")]
        public bool useFloorFogMode = false;

        [Header("Outdoor Distance Fog")]
        [Tooltip("Native URP ExponentialSquared distance fog mood for outdoor floors only. Keep None on all indoor floors (incl. F17 Turbine & F18 Outer Lobby).")]
        public OutdoorFogMood outdoorFogMood = OutdoorFogMood.None;
        [Tooltip("If true (Floor 14 reveal), switches outdoor fog to Linear so the player area stays clear while bottom void and far horizon remain foggy.")]
        public bool clearPlayerAreaOutdoorFog = false;
        [Tooltip("Distance (m) where near-clear outdoor Linear fog begins ramping in.")]
        public float outdoorFogStartDistance = 28f;
        [Tooltip("Distance (m) where near-clear outdoor Linear fog reaches full opacity.")]
        public float outdoorFogEndDistance = 108f;

        [Header("Optional Indoor Distance Haze (e.g. Act 5 Floor 1)")]
        [Tooltip("Applies subtle native URP ExponentialSquared haze without touching volumetric fog or outdoor presets.")]
        public bool useIndoorDistanceFog = false;
        public Color indoorFogColor = new Color(0.60f, 0.56f, 0.28f, 1f);
        public float indoorFogDensity = 0.042f;
        [Tooltip("Optional per-floor visual post-processing filter overlay (Act 5 signature looks).")]
        public FloorPostFilterPreset postFilterPreset = FloorPostFilterPreset.None;
        [Header("Act 5 Relocating Persistent Elevator")]
        [Tooltip("Hides the persistent core-loop Elevator (legacy standalone exit lifts). Leave FALSE when using useRelocatingElevator.")]
        public bool hidePersistentElevator = false;
        [Tooltip("Uses the EXACT real persistent Elevator model & COP button panel, relocated to entry/exit wall pockets.")]
        public bool useRelocatingElevator = false;
        public bool elevatorHasEntryAnchor = false;
        public Vector3 elevatorEntryWorldPos = new Vector3(-15.5f, 0f, -6.0f);
        public float elevatorEntryWorldYaw = 0f;
        public Vector3 elevatorExitWorldPos = new Vector3(-15.5f, 0f, -6.0f);
        public float elevatorExitWorldYaw = 0f;

        public FloorConfigSO floorConfig;
        public GameObject layoutPrefab;

        [Header("Volumetric Fog Grid Bounds")]
        public Vector3 fogGridOrigin = new Vector3(-18f, 0f, -11f);
        public int fogGridWidth = 33;
        public int fogGridDepth = 24;
        public float fogCellSize = 1.0f;
        public float fogCeilingHeight = 3.2f;

        [Header("Elevator Panel Behavior")]
        [Tooltip("Short label printed on this floor's physical elevator button cap (e.g. L, 1, 2, ?, 13).")]
        public string panelButtonLabel = "1";
        [Tooltip("If true, this floor button is hidden at run start and dynamically expands onto the panel when unlocked by story.")]
        public bool hiddenUntilUnlocked = false;
        [Tooltip("Story twist: when this floor unlocks and the player steps into the lift, the target button presses ITSELF.")]
        public bool autoSelectNextFloor = false;
        [Tooltip("Delay (seconds) after stepping inside the lift before the story button auto-presses itself.")]
        public float autoSelectDelay = 0.75f;
        [Tooltip("Optional override destination floor index (-1 = next floor in sequence).")]
        public int overrideTargetFloorIndex = -1;
        [Tooltip("When true, the target button pulses an eerie anomaly red-amber glow instead of calm safe emerald.")]
        public bool panelAnomalyPulse = false;

        [Header("Act 3 / Story Override Hooks")]
        [Tooltip("When true, pressing Lobby 'L' button on the elevator flashes red and refuses/locks out (UPD-004).")]
        public bool lockOutLobbyButton = false;
        [Tooltip("When true (Lobby? reveal onward through Act 3), all existing elevator floor buttons turn into '?' with ONE big combined click trigger (no extra rows added!).")]
        public bool useWildcardQuestionPanel = false;
        [Tooltip("When true (Floor 13 Climax / Idea #3), turning off the last switch jams the elevator closed instead of opening it.")]
        public bool jamElevatorOnEscape = false;
        [Tooltip("When true (Floor 13 Climax / Idea #3), turning off the last switch unlocks the Emergency Exit Stairs door for kick-open.")]
        public bool unlockExitStairsOnEscape = false;
        [Tooltip("When true (Floor 19 Climax / Idea #7), completing the final elevator ride plays the False Ground-Floor 'G' Freefall sequence instead of a normal ride.")]
        public bool freeFallClimaxOnCloses = false;

        [Header("Optional Spawn Override")]
        public bool overrideSpawnPoint = false;
        public Vector3 spawnWorldPosition = new Vector3(-12.2f, 0.05f, -6.0f);
        public float spawnYaw = 90f;

        [Header("The Watcher Entity (Non-Hostile Darkness Swarm)")]
        [Tooltip("None = disabled, IntroRoom = Floor 10 sealed barricade room sequence, Roaming = Act 3 F11-F13 darkened-spot clusters.")]
        public WatcherMode watcherMode = WatcherMode.None;

        [Header("Act 5 / Story HUD Overrides")]
        [Tooltip("When > 0 (e.g. 1000 on Floor 22 False 1,000-Switch Canyon), HUD displays X / 1000 until the real master switches complete.")]
        public int fakeSwitchTotalOverride = 0;
    }
}

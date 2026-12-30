using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Builds the Multi-Floor Campaign Scene (Act 1: Hotel Lobby + Floors 1–4, Act 2: Floors 5–9 + Fake-Return Brick Lobby)
    /// using real CC0 PBR textures (ambientCG 1K Albedo + NormalGL) and Zero-Light-Leak standards.
    /// </summary>
    public static partial class GreyboxCoreLoopBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Greybox_CoreLoop.unity";
        private const string MatDir = "Assets/_Project/Materials";
        private const string SoDir = "Assets/_Project/ScriptableObjects";
        private const string FloorSoDir = "Assets/_Project/ScriptableObjects/Floors";
        private const string NarrSoDir = "Assets/_Project/ScriptableObjects/Narrator";
        private const string PrefabDir = "Assets/_Project/Prefabs/Floors";
        private const float WallH = 3.2f;
        private const float WallT = 0.25f;

        private static ArtAssetGenerator.GeneratedTextures _tex;

        // Act 1 Materials (CC0 PBR Matte Liminal)
        private static Material _matFloor;
        private static Material _matCarpetLobby;
        private static Material _matWall;
        private static Material _matWallAccentAero;
        private static Material _matTrim;
        private static Material _matCeiling;
        private static Material _matDoor;
        private static Material _matFrame;
        private static Material _matElevator;
        private static Material _matProp;
        private static Material _matGlass;
        private static Material _matVent;
        private static Material _matFixture;
        private static Material _matEmissiveGeneric;
        private static Material _matExitSignFace;
        private static Material _matStairsLockedFace;
        private static Material _matHotelSignFace;
        private static Material _matHighlight;
        private static Material _matFogCell;

        // Act 2 Uncanny Office & Climax Materials (CC0 PBR)
        private static Material _matFloorAct2;
        private static Material _matTilesDirtyAct2;
        private static Material _matWallAct2;
        private static Material _matCeilingAct2;
        private static Material _matDoorAct2;
        private static Material _matRustAct2;
        private static Material _matDarkMetalAct2;
        private static Material _matBrickWall;
        private static Material _matBloodDecal;
        private static Material _matBloodPrintsDecal;
        private static Material _matMonsterDark;
        private static Material _matMonsterEye;
        private static Material _matWarmMug;

        // Act 3 Brutalist Lockdown Materials (Floors 10–13)
        private static Material _matBrutalistWall;
        private static Material _matPlankWood;
        private static Material _matChainLink;
        private static Material _matStairsOpenFace;

        // HD Weathered Poison Wall Vent (uploaded Unity_WallVent_Poison_Prop.zip)
        private static GameObject _hdVentModel;
        private static Material _matWallVentGrille;
        private static Material _matVentDarkInterior;

        // Active material swap context so CreateWallSegment/CreateDoor/CreateWindowWall can build clean Act 1 OR Act 2 geometry!
        private static Material _activeWallMat;
        private static Material _activeDoorMat;
        private static Material _activeAccentMat;
        private static float _activeWallH = WallH;

        private static void UseAct1Theme()
        {
            _activeWallMat = _matWall;
            _activeDoorMat = _matDoor;
            _activeAccentMat = _matWallAccentAero;
            _activeWallH = WallH;
        }

        private static void UseAct2Theme(float wallHeight = WallH)
        {
            _activeWallMat = _matWallAct2;
            _activeDoorMat = _matDoorAct2;
            _activeAccentMat = _matRustAct2;
            _activeWallH = wallHeight;
        }

        [MenuItem("All of the Lights/Build Multi-Floor Prototype Scene")]
        public static void BuildScene()
        {
            EnsureDirectories();
            _tex = ArtAssetGenerator.GenerateAll();
            CreateMaterials();
            CreateAct4Materials();
            PrepareAct4BlenderModels();
            BuildReusablePropPrefabs();
            PrepareSwitchAssets();
            PrepareHdVentAssets();
            PrepareStandingSwitchAssets();

            var configs = CreateFloorConfigPresets();
            var narratorLines = CreateNarratorLines();

            // 1. Build & save Act 1 (Lobby + Floors 1–4) and Act 2 (Floors 5–9 + Fake-Return Brick Lobby)
            UseAct1Theme();
            var lobbyPrefab = BuildAndSaveHotelLobbyPrefab();
            var floor1Prefab = BuildAndSaveFloor1Prefab();
            var floor2Prefab = BuildAndSaveFloor2Prefab();
            var floor3Prefab = BuildAndSaveFloor3Prefab();
            var floor4Prefab = BuildAndSaveFloor4Prefab();

            var floor5Prefab = BuildAndSaveFloor5Prefab();
            var floor6Prefab = BuildAndSaveFloor6Prefab();
            var floor7Prefab = BuildAndSaveFloor7Prefab();
            var floor8Prefab = BuildAndSaveFloor8Prefab();
            var floor9Prefab = BuildAndSaveFloor9Prefab();
            var floor9BLobbyPrefab = BuildAndSaveFloor9BFakeLobbyPrefab();
            var floor10Prefab = BuildAndSaveFloor10Prefab();
            var floor11Prefab = BuildAndSaveFloor11Prefab();
            var floor12Prefab = BuildAndSaveFloor12Prefab();
            var floor13Prefab = BuildAndSaveFloor13Prefab();
            // Act 4 ("The Reveal", Floors 14–19 — user-picked options from Google Sheet)
            var floor14Prefab = BuildAndSaveFloor14Prefab();
            var floor15Prefab = BuildAndSaveFloor15Prefab();
            var floor16Prefab = BuildAndSaveFloor16Prefab();
            var floor17Prefab = BuildAndSaveFloor17Prefab();
            var floor18Prefab = BuildAndSaveFloor18Prefab();
            var floor19Prefab = BuildAndSaveFloor19Prefab();
            UseAct1Theme();

            // 2. Create FloorDefinitionSO sequence: Hotel Lobby -> Floor 1 (Tutorial) -> Floor 2 (Tutorial) -> Floor 3 (First Slow Fog!)
            var defLobby = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_00_HotelLobby.asset", d =>
            {
                d.floorId = "lobby";
                d.floorDisplayCode = "L";
                d.floorTitle = "Hotel Lobby";
                d.description = "Calm opening lobby. Walk into the elevator to ride up to Floor 1.";
                d.isSafeLobby = true;
                d.enableFog = false;
                d.panelButtonLabel = "L";
                d.hiddenUntilUnlocked = false;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = false;
                d.floorConfig = configs.lobby;
                d.layoutPrefab = lobbyPrefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -14f);
                d.fogGridWidth = 28;
                d.fogGridDepth = 18;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = true;
                d.spawnWorldPosition = new Vector3(1.5f, 0.05f, -6.0f);
                d.spawnYaw = -90f;
            });

            var defFloor1 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_01_Floor1.asset", d =>
            {
                d.floorId = "floor_1";
                d.floorDisplayCode = "1";
                d.floorTitle = "Floor 1";
                d.description = "Normal tutorial shift: 6 switch zones, bi-directional doors, NO fog.";
                d.isSafeLobby = false;
                d.enableFog = false;
                d.panelButtonLabel = "1";
                d.hiddenUntilUnlocked = false;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = false;
                d.floorConfig = configs.act1Slow;
                d.layoutPrefab = floor1Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -11f);
                d.fogGridWidth = 33;
                d.fogGridDepth = 24;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            var defFloor2 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_02_Floor2.asset", d =>
            {
                d.floorId = "floor_2";
                d.floorDisplayCode = "2";
                d.floorTitle = "Floor 2";
                d.description = "Clean normal Atrium Loop wing: 8 switch zones, NO fog, NO uncanny props yet.";
                d.isSafeLobby = false;
                d.enableFog = false;
                d.panelButtonLabel = "2";
                d.hiddenUntilUnlocked = false;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = false;
                d.floorConfig = configs.act1Slow;
                d.layoutPrefab = floor2Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -13f);
                d.fogGridWidth = 33;
                d.fogGridDepth = 26;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            var defFloor3 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_03_Floor3.asset", d =>
            {
                d.floorId = "floor_3";
                d.floorDisplayCode = "3";
                d.floorTitle = "Floor 3";
                d.description = "First introduction of slow creeping dark volumetric fog (0.65 c/s) with widened vent warning signage.";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.panelButtonLabel = "3";
                d.hiddenUntilUnlocked = false;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = false;
                d.floorConfig = configs.act1Slow;
                d.layoutPrefab = floor3Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -11f);
                d.fogGridWidth = 33;
                d.fogGridDepth = 24;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            var defFloor4 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_04_Floor4.asset", d =>
            {
                d.floorId = "floor_4";
                d.floorDisplayCode = "4";
                d.floorTitle = "Floor 4 · Records";
                d.description = "Act 1 Closer (Option B): Records Room (8 switches). Returning to the lift reveals a chair facing the elevator door.";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.panelButtonLabel = "4";
                d.hiddenUntilUnlocked = false;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = false;
                d.floorConfig = configs.act1Floor4;
                d.layoutPrefab = floor4Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -11f);
                d.fogGridWidth = 33;
                d.fogGridDepth = 24;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            var defFloor5 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_05_Floor5.asset", d =>
            {
                d.floorId = "floor_5";
                d.floorDisplayCode = "5";
                d.floorTitle = "Floor 5 · Proportions";
                d.description = "Act 2 Opener (Option C): Tall Zig-Zag S-Corridor (3.70m walls, 2.72m doors), desks facing walls, blood stain by switch.";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.panelButtonLabel = "5";
                d.hiddenUntilUnlocked = false;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = false;
                d.floorConfig = configs.act2Med;
                d.layoutPrefab = floor5Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -11f);
                d.fogGridWidth = 33;
                d.fogGridDepth = 24;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = 3.70f;
                d.overrideSpawnPoint = false;
            });

            var defFloor6 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_06_Floor6.asset", d =>
            {
                d.floorId = "floor_6";
                d.floorDisplayCode = "6";
                d.floorTitle = "Floor 6 · Uncanny Hall";
                d.description = "Act 2 (Option A): H-Shaped Twin Wings + Glass Skybridge, stacked chair towers, flickering green lights, blood drag closet.";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.panelButtonLabel = "6";
                d.hiddenUntilUnlocked = false;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = false;
                d.floorConfig = configs.act2Med;
                d.layoutPrefab = floor6Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -13f);
                d.fogGridWidth = 33;
                d.fogGridDepth = 26;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            var defFloor7 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_07_Floor7.asset", d =>
            {
                d.floorId = "floor_7";
                d.floorDisplayCode = "7";
                d.floorTitle = "Floor 7 · Shadows";
                d.description = "Act 2 (Option C): Staggered Pillar Shadow Hall + 6 Perimeter Alcoves, mannequin silhouettes (self-driven dread).";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.panelButtonLabel = "7";
                d.hiddenUntilUnlocked = false;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = false;
                d.floorConfig = configs.act2Dark;
                d.layoutPrefab = floor7Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -12f);
                d.fogGridWidth = 33;
                d.fogGridDepth = 24;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            var defFloor8 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_08_Floor8.asset", d =>
            {
                d.floorId = "floor_8";
                d.floorDisplayCode = "8";
                d.floorTitle = "Floor 8 · Upside-Down";
                d.description = "Act 2 (Option B): Twin Giant Conference Pavilions with upside-down ceiling furniture, ceiling blood prints, relocating switch.";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.panelButtonLabel = "8";
                d.hiddenUntilUnlocked = false;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = false;
                d.floorConfig = configs.act2Fast;
                d.layoutPrefab = floor8Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -13f);
                d.fogGridWidth = 33;
                d.fogGridDepth = 26;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            var defFloor9 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_09_Floor9.asset", d =>
            {
                d.floorId = "floor_9";
                d.floorDisplayCode = "9";
                d.floorTitle = "Floor 9 · Collapse";
                d.description = "Act 2 Climax (Option C): 30m 3-Stage West-to-East Progressive Collapse (Clean -> Uncanny -> Blood-Stained Ruin) + auto-pressed L.";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.panelButtonLabel = "9";
                d.hiddenUntilUnlocked = false;
                d.autoSelectNextFloor = true;
                d.autoSelectDelay = 0.75f;
                d.overrideTargetFloorIndex = 10; // Story twist: "L" button presses itself to lure player into Fake Lobby!
                d.panelAnomalyPulse = true;
                d.floorConfig = configs.act2Fast;
                d.layoutPrefab = floor9Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -11f);
                d.fogGridWidth = 36;
                d.fogGridDepth = 22;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            var defFloor9BLobby = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_10_FakeLobby.asset", d =>
            {
                d.floorId = "lobby_return";
                d.floorDisplayCode = "L";
                d.floorTitle = "Lobby? (Act 2 End)";
                d.description = "Floor 9 Dev Note Climax: Looks like Hotel Lobby, turns exit into BRICKS. Pressing 'L' refuses & dynamic button '10' forces Act 3!";
                d.isSafeLobby = true;
                d.enableFog = false;
                d.panelButtonLabel = "?";
                d.hiddenUntilUnlocked = true;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = 11; // Routes straight into Act 3 Floor 10!
                d.panelAnomalyPulse = true;
                d.lockOutLobbyButton = true;
                d.useWildcardQuestionPanel = true;
                d.jamElevatorOnEscape = false;
                d.unlockExitStairsOnEscape = false;
                d.floorConfig = configs.lobby;
                d.layoutPrefab = floor9BLobbyPrefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -14f);
                d.fogGridWidth = 28;
                d.fogGridDepth = 18;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            // Act 3 ("The Realization", Floors 10–13, UPD-004..UPD-008)
            var defFloor10 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_11_Floor10.asset", d =>
            {
                d.floorId = "floor_10";
                d.floorDisplayCode = "10";
                d.floorTitle = "Floor 10 · Barricade";
                d.description = "Act 3 Opener (UPD-005): Brutalist courtyard with diagonal wood-boarded shortcuts forcing long detours. Fast fog.";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.panelButtonLabel = "10";
                d.hiddenUntilUnlocked = true;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = true;
                d.lockOutLobbyButton = true;
                d.useWildcardQuestionPanel = true;
                d.jamElevatorOnEscape = false;
                d.unlockExitStairsOnEscape = false;
                d.floorConfig = configs.act3Fast10;
                d.layoutPrefab = floor10Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -11f);
                d.fogGridWidth = 33;
                d.fogGridDepth = 24;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            var defFloor11 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_12_Floor11.asset", d =>
            {
                d.floorId = "floor_11";
                d.floorDisplayCode = "11";
                d.floorTitle = "Floor 11 · Cages";
                d.description = "Act 3 (UPD-006): Chain-Link Labyrinth (10 switches). See switches & fog through cages; padlocked gates force loops.";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.panelButtonLabel = "11";
                d.hiddenUntilUnlocked = true;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = true;
                d.lockOutLobbyButton = true;
                d.useWildcardQuestionPanel = true;
                d.jamElevatorOnEscape = false;
                d.unlockExitStairsOnEscape = false;
                d.floorConfig = configs.act3Fast11;
                d.layoutPrefab = floor11Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -11f);
                d.fogGridWidth = 33;
                d.fogGridDepth = 24;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            var defFloor12 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_13_Floor12.asset", d =>
            {
                d.floorId = "floor_12";
                d.floorDisplayCode = "12";
                d.floorTitle = "Floor 12 · Spiral";
                d.description = "Act 3 (UPD-007): Concentric No-Exit Spiral (9 switches) with dual-vent fast fog squeezing from Core Vault & NE.";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.panelButtonLabel = "12";
                d.hiddenUntilUnlocked = true;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = true;
                d.lockOutLobbyButton = true;
                d.useWildcardQuestionPanel = true;
                d.jamElevatorOnEscape = false;
                d.unlockExitStairsOnEscape = false;
                d.floorConfig = configs.act3Spiral12;
                d.layoutPrefab = floor12Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -11f);
                d.fogGridWidth = 33;
                d.fogGridDepth = 24;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            var defFloor13 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_14_Floor13.asset", d =>
            {
                d.floorId = "floor_13";
                d.floorDisplayCode = "13";
                d.floorTitle = "Floor 13 · Exit Stairs";
                d.description = "Act 3 Climax (UPD-008 / Idea #3): Elevator jams shut on last switch! Kick open Exit Stairs -> impossible abyss -> sprint UP to Act 4.";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.panelButtonLabel = "13";
                d.hiddenUntilUnlocked = true;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = true;
                d.lockOutLobbyButton = true;
                d.useWildcardQuestionPanel = true;
                d.jamElevatorOnEscape = true;
                d.unlockExitStairsOnEscape = true;
                d.floorConfig = configs.act3Climax13;
                d.layoutPrefab = floor13Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -11f);
                d.fogGridWidth = 33;
                d.fogGridDepth = 24;
                d.fogCellSize = 1.0f;
                d.fogCeilingHeight = WallH;
                d.overrideSpawnPoint = false;
            });

            // Act 4 ("The Reveal", Floors 14–19) — vast 72m–92m liminal exploration maps, 3–5 switches, wildcard '?' panel (prepares Act 5!)
            // Outdoor sunlit floors (F14-F16): NO fog, daylight stays bright after final switch!
            // Indoor floors (F17-F18): floor-mounted grates with ground-hugging creeping mist!
            // Outdoor dusk floor (F19): NO fog, NO sunlight, natural cobra-head lamps!
            var defFloor14 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_15_Floor14.asset", d =>
            {
                d.floorId = "floor_14";
                d.floorDisplayCode = "?";
                d.floorTitle = "Floor 14 · The Great Reveal";
                d.description = "Act 4 Opener (Option A): Vast 72x56m overgrown sunlit canyon atrium (3 switches, outdoor — no fog, daylight persists).";
                d.isSafeLobby = false;
                d.enableFog = false;
                d.preserveDaylightOnEscape = true;
                d.useFloorFogMode = false;
                d.outdoorFogMood = OutdoorFogMood.Day;
                d.panelButtonLabel = "?";
                d.hiddenUntilUnlocked = true;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = true;
                d.lockOutLobbyButton = true;
                d.useWildcardQuestionPanel = true;
                d.jamElevatorOnEscape = false;
                d.unlockExitStairsOnEscape = false;
                d.freeFallClimaxOnCloses = false;
                d.floorConfig = configs.act4Reveal14;
                d.layoutPrefab = floor14Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -28f);
                d.fogGridWidth = 40;
                d.fogGridDepth = 32;
                d.fogCellSize = 2.0f;
                d.fogCeilingHeight = 7.5f;
                d.overrideSpawnPoint = true;
                d.spawnWorldPosition = new Vector3(-10.8f, 0.05f, -7.8f);
                d.spawnYaw = 68f;
            });

            var defFloor15 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_16_Floor15.asset", d =>
            {
                d.floorId = "floor_15";
                d.floorDisplayCode = "?";
                d.floorTitle = "Floor 15 · Shattered Observatory";
                d.description = "Act 4 (Option C): Colossal 52m octagonal glass rotunda & giant derelict telescope (4 standing switches, outdoor — no fog, daylight persists).";
                d.isSafeLobby = false;
                d.enableFog = false;
                d.preserveDaylightOnEscape = true;
                d.useFloorFogMode = false;
                d.outdoorFogMood = OutdoorFogMood.Day;
                d.panelButtonLabel = "?";
                d.hiddenUntilUnlocked = true;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = true;
                d.lockOutLobbyButton = true;
                d.useWildcardQuestionPanel = true;
                d.jamElevatorOnEscape = false;
                d.unlockExitStairsOnEscape = false;
                d.freeFallClimaxOnCloses = false;
                d.floorConfig = configs.act4Observatory15;
                d.layoutPrefab = floor15Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -28f);
                d.fogGridWidth = 38;
                d.fogGridDepth = 32;
                d.fogCellSize = 2.0f;
                d.fogCeilingHeight = 8.5f;
                d.overrideSpawnPoint = false;
            });

            var defFloor16 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_17_Floor16.asset", d =>
            {
                d.floorId = "floor_16";
                d.floorDisplayCode = "?";
                d.floorTitle = "Floor 16 · Vertigo Scaffolding";
                d.description = "Act 4 (Option B — Idea #1): Vast 76x62m three-island concrete towers & 20m skybridges (4 standing switches, outdoor — no fog, daylight persists).";
                d.isSafeLobby = false;
                d.enableFog = false;
                d.preserveDaylightOnEscape = true;
                d.useFloorFogMode = false;
                d.outdoorFogMood = OutdoorFogMood.Day;
                d.panelButtonLabel = "?";
                d.hiddenUntilUnlocked = true;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = true;
                d.lockOutLobbyButton = true;
                d.useWildcardQuestionPanel = true;
                d.jamElevatorOnEscape = false;
                d.unlockExitStairsOnEscape = false;
                d.freeFallClimaxOnCloses = false;
                d.floorConfig = configs.act4Scaffold16;
                d.layoutPrefab = floor16Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -32f);
                d.fogGridWidth = 42;
                d.fogGridDepth = 34;
                d.fogCellSize = 2.0f;
                d.fogCeilingHeight = 7.0f;
                d.overrideSpawnPoint = false;
            });

            var defFloor17 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_18_Floor17.asset", d =>
            {
                d.floorId = "floor_17";
                d.floorDisplayCode = "?";
                d.floorTitle = "Floor 17 · The Turbine Hall";
                d.description = "Act 4 (Option A): Vast 84x38x18m hydroelectric cathedral with floor-grate creeping fog & standing switches (5 switches).";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.preserveDaylightOnEscape = false;
                d.useFloorFogMode = true;
                d.outdoorFogMood = OutdoorFogMood.None;
                d.panelButtonLabel = "?";
                d.hiddenUntilUnlocked = true;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = true;
                d.lockOutLobbyButton = true;
                d.useWildcardQuestionPanel = true;
                d.jamElevatorOnEscape = false;
                d.unlockExitStairsOnEscape = false;
                d.freeFallClimaxOnCloses = false;
                d.floorConfig = configs.act4Turbine17;
                d.layoutPrefab = floor17Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -20f);
                d.fogGridWidth = 46;
                d.fogGridDepth = 22;
                d.fogCellSize = 2.0f;
                d.fogCeilingHeight = 10.5f;
                d.overrideSpawnPoint = false;
            });

            var defFloor18 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_19_Floor18.asset", d =>
            {
                d.floorId = "floor_18";
                d.floorDisplayCode = "?";
                d.floorTitle = "Floor 18 · The Outer Lobby";
                d.description = "Act 4 (Option A): Colossal 92x34m golden-dawn colonnade with floor-grate creeping mist & receding false exit (4 switches).";
                d.isSafeLobby = false;
                d.enableFog = true;
                d.preserveDaylightOnEscape = false;
                d.useFloorFogMode = true;
                d.outdoorFogMood = OutdoorFogMood.None;
                d.panelButtonLabel = "?";
                d.hiddenUntilUnlocked = true;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = true;
                d.lockOutLobbyButton = true;
                d.useWildcardQuestionPanel = true;
                d.jamElevatorOnEscape = false;
                d.unlockExitStairsOnEscape = false;
                d.freeFallClimaxOnCloses = false;
                d.floorConfig = configs.act4OuterLobby18;
                d.layoutPrefab = floor18Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -18f);
                d.fogGridWidth = 50;
                d.fogGridDepth = 20;
                d.fogCellSize = 2.0f;
                d.fogCeilingHeight = 8.0f;
                d.overrideSpawnPoint = false;
            });

            var defFloor19 = CreateOrUpdateFloorDef($"{FloorSoDir}/FloorDef_20_Floor19.asset", d =>
            {
                d.floorId = "floor_19";
                d.floorDisplayCode = "?";
                d.floorTitle = "Floor 19 · False Ground Floor";
                d.description = "Act 4 Climax (Option B — Idea #7): Vast 76x64m dusk mega-roof & 48m helipad (3 standing switches, outdoor dusk — no fog).";
                d.isSafeLobby = false;
                d.enableFog = false;
                d.preserveDaylightOnEscape = false;
                d.useFloorFogMode = false;
                d.outdoorFogMood = OutdoorFogMood.Dusk;
                d.panelButtonLabel = "?";
                d.hiddenUntilUnlocked = true;
                d.autoSelectNextFloor = false;
                d.overrideTargetFloorIndex = -1;
                d.panelAnomalyPulse = true;
                d.lockOutLobbyButton = true;
                d.useWildcardQuestionPanel = true;
                d.jamElevatorOnEscape = false;
                d.unlockExitStairsOnEscape = false;
                d.freeFallClimaxOnCloses = true;
                d.floorConfig = configs.act4Climax19;
                d.layoutPrefab = floor19Prefab;
                d.fogGridOrigin = new Vector3(-18f, 0f, -34f);
                d.fogGridWidth = 42;
                d.fogGridDepth = 36;
                d.fogCellSize = 2.0f;
                d.fogCeilingHeight = 6.0f;
                d.overrideSpawnPoint = false;
            });

            // 3. Build master persistent scene (Elevator + Player + FogSystem + Narrator + GameLoopManager + HUD)
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = configs.lobby.ambientLitSky;
            RenderSettings.ambientEquatorColor = configs.lobby.ambientLitEquator;
            RenderSettings.ambientGroundColor = configs.lobby.ambientLitGround;
            RenderSettings.fog = false;

            var floorSequence = new List<FloorDefinitionSO>
            {
                defLobby, defFloor1, defFloor2, defFloor3, defFloor4,
                defFloor5, defFloor6, defFloor7, defFloor8, defFloor9, defFloor9BLobby,
                defFloor10, defFloor11, defFloor12, defFloor13,
                defFloor14, defFloor15, defFloor16, defFloor17, defFloor18, defFloor19
            };

            var elevator = BuildPersistentElevator(null, configs.lobby, floorSequence);
            var (player, interactor, flashlight) = BuildPlayer(defLobby.spawnWorldPosition, Quaternion.Euler(0f, defLobby.spawnYaw, 0f), configs.lobby);
            BuildPostProcessingVolume();

            var floorContainer = new GameObject("ActiveFloorContainer").transform;
            var systemsGo = new GameObject("CoreLoopSystems");

            var fogSystem = systemsGo.AddComponent<FogFloodFillSystem>();
            fogSystem.Configure(
                defLobby.fogGridOrigin, defLobby.fogGridWidth, defLobby.fogGridDepth, defLobby.fogCellSize, WallH,
                configs.lobby, _matFogCell, player.transform, elevator,
                new List<FogVent>(), new List<DoorController>());
            {
                var legacyMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_HorrorFogCell_Legacy.mat");
                if (legacyMat != null)
                {
                    var soFog = new SerializedObject(fogSystem);
                    soFog.FindProperty("legacyFogMaterial").objectReferenceValue = legacyMat;
                    soFog.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var narrator = systemsGo.AddComponent<NarratorController>();
            narrator.SetLines(narratorLines);
            narrator.SetEnabled(false); // UPD-002: Dumped for self-driven story pivot

            var outdoorFog = systemsGo.AddComponent<OutdoorDistanceFogController>();

            var loopManager = systemsGo.AddComponent<GameLoopManager>();
            loopManager.ConfigureMultiFloor(
                floorSequence,
                floorContainer,
                player,
                interactor,
                flashlight,
                fogSystem,
                elevator,
                narrator);
            {
                var soLoop = new SerializedObject(loopManager);
                soLoop.FindProperty("outdoorFog").objectReferenceValue = outdoorFog;
                soLoop.ApplyModifiedPropertiesWithoutUndo();
            }
            loopManager.ConfigureCustomAudio(
                new[]
                {
                    LoadPcmAudioClip("Assets/_Project/Audio/SFX/SFX_Footstep_01.wav"),
                    LoadPcmAudioClip("Assets/_Project/Audio/SFX/SFX_Footstep_02.wav"),
                    LoadPcmAudioClip("Assets/_Project/Audio/SFX/SFX_Footstep_03.wav"),
                    LoadPcmAudioClip("Assets/_Project/Audio/SFX/SFX_Footstep_04.wav")
                },
                LoadPcmAudioClip("Assets/_Project/Audio/SFX/SFX_Door.wav"),
                LoadPcmAudioClip("Assets/_Project/Audio/SFX/SFX_GasRelease.wav"),
                LoadPcmAudioClip("Assets/_Project/Audio/SFX/SFX_PowerDown.wav"),
                LoadPcmAudioClip("Assets/_Project/Audio/SFX/SFX_ElevatorDing.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_ElevatorRide_Loop.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_FogHiss_Loop.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_QuietOffice_Loop.wav"),
                LoadPcmAudioClip("Assets/_Project/Audio/SFX/SFX_Heartbeat_Loop.wav"));

            systemsGo.AddComponent<CoreLoopHUD>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            systemsGo.AddComponent<InGameFloorPreviewTool>();
#endif

            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Always re-attach the BlendSwap #88445 first-person arms & flashlight viewmodel
            // so rebuilding the scene can never drop the player's hands or animations!
            string vmResult = PlayerViewmodelInstaller.InstallAll();
            Debug.Log($"[GreyboxCoreLoopBuilder] Re-installed viewmodel: {vmResult}");

            Debug.Log($"[GreyboxCoreLoopBuilder] Built Act 1–4 (Lobby + F1–F19) with CC0 PBR textures & bespoke Act 4 vistas at {ScenePath}.");
        }

        // =========================================================================
        // PREFAB 0: HOTEL LOBBY (L) — Calm night-time opening, ZERO switches/fog
        // =========================================================================
        private static GameObject BuildAndSaveHotelLobbyPrefab()
        {
            var root = new GameObject("Floor_HotelLobby_Layout");
            var env = new GameObject("Environment").transform; env.SetParent(root.transform, false);
            var props = new GameObject("Props").transform; props.SetParent(root.transform, false);
            var lights = new GameObject("LobbyLights").transform; lights.SetParent(root.transform, false);
            var moonRoot = new GameObject("Moonlight").transform; moonRoot.SetParent(root.transform, false);
            var moonList = new List<Light>();

            // Grand Hotel Lobby Footprint: X = -14..+6, Z = -13..+1 (20m x 14m); west edge stops at -14.12 so it never Z-fights CabinFloor
            CreateBox("FloorSlab", env, new Vector3(-3.91f, -0.1f, -6f), new Vector3(20.42f, 0.2f, 14.6f), _matFloor);
            CreateBox("CeilingSlab", env, new Vector3(-3.91f, WallH + 0.1f, -6f), new Vector3(20.42f, 0.2f, 14.6f), _matCeiling);

            // West wall (X = -14) with openings strictly aligned to persistent Elevator (-7..-5) & Exit Stairs (-3.8..-2.4)
            CreateWallSegment("Wall_West_S", env, -13f, -7.0f, -14f, false, addAeroStripe: true);
            CreateWallSegment("Wall_West_Mid", env, -5.0f, -3.8f, -14f, false);
            CreateWallSegment("Wall_West_N", env, -2.4f, 1.0f, -14f, false, addAeroStripe: true);
            CreateBox("Header_Elevator", env, new Vector3(-14f, 2.8f, -6.0f), new Vector3(WallT - 0.008f, 0.8f, 2.04f), _matWall);
            CreateBox("Header_Elevator_Crown", env, new Vector3(-14f, WallH - 0.037f, -6.0f), new Vector3(WallT + 0.020f, 0.074f, 2.04f), _matTrim, collider: false);
            CreateBox("Header_Stairs", env, new Vector3(-14f, 2.75f, -3.1f), new Vector3(WallT - 0.008f, 0.9f, 1.44f), _matWall);
            CreateBox("Header_Stairs_Crown", env, new Vector3(-14f, WallH - 0.037f, -3.1f), new Vector3(WallT + 0.020f, 0.074f, 1.44f), _matTrim, collider: false);
            BuildLockedExitStairs(env);

            // East grand entrance facade (X = +6) — tall moonlit hotel glass panes
            CreateWallSegment("Wall_East_S", env, -13f, -10.5f, 6f, false, addAeroStripe: true);
            CreateWindowWall("GlassFacade_East_S", env, moonRoot, new Vector3(6f, 0f, -8.5f), 4.0f, false, Vector3.left, moonList);
            CreateWallSegment("Wall_East_Mid", env, -6.5f, -5.5f, 6f, false);
            CreateWindowWall("GlassFacade_East_N", env, moonRoot, new Vector3(6f, 0f, -3.5f), 4.0f, false, Vector3.left, moonList);
            CreateWallSegment("Wall_East_N", env, -1.5f, 1.0f, 6f, false, addAeroStripe: true);

            // South & North walls with moonlight windows (outer corners mitered cleanly by ±WallT*0.5f)
            CreateWallSegment("Wall_South_W", env, -14.125f, -10f, -13f, true, addAeroStripe: true);
            CreateWindowWall("Window_South_Lobby", env, moonRoot, new Vector3(-7.0f, 0f, -13f), 6.0f, true, Vector3.forward, moonList);
            CreateWallSegment("Wall_South_E", env, -4f, 6.125f, -13f, true, addAeroStripe: true);

            CreateWallSegment("Wall_North_W", env, -14.125f, -6f, 1f, true, addAeroStripe: true);
            CreateWindowWall("Window_North_Lobby", env, moonRoot, new Vector3(-3.0f, 0f, 1f), 6.0f, true, Vector3.back, moonList);
            CreateWallSegment("Wall_North_E", env, 0f, 6.125f, 1f, true, addAeroStripe: true);

            // Sleek architectural lobby columns framing the sightline straight to the Elevator!
            Vector3[] colPos = { new(-9.5f, 1.6f, -9.2f), new(-9.5f, 1.6f, -2.8f), new(-2.5f, 1.6f, -9.2f), new(-2.5f, 1.6f, -2.8f) };
            for (int i = 0; i < colPos.Length; i++)
            {
                CreateBox($"Column_{i + 1}", props, colPos[i], new Vector3(0.55f, WallH, 0.55f), _matWall);
                CreateBox($"ColumnBase_{i + 1}", props, new Vector3(colPos[i].x, 0.08f, colPos[i].z), new Vector3(0.62f, 0.16f, 0.62f), _matTrim, collider: false);
                CreateBox($"ColumnStripe_{i + 1}", props, new Vector3(colPos[i].x, 1.12f, colPos[i].z), new Vector3(0.58f, 0.06f, 0.58f), _matWallAccentAero, collider: false);
            }

            // Hotel Check-In Reception Desk (North side of lobby) with glowing "HOTEL" sign centered in opening frame
            CreateBox("ReceptionDesk_Base", props, new Vector3(-7.2f, 0.54f, -0.8f), new Vector3(5.2f, 1.08f, 1.15f), _matWall);
            CreateBox("ReceptionDesk_Counter", props, new Vector3(-7.2f, 1.10f, -0.8f), new Vector3(5.35f, 0.06f, 1.25f), _matTrim, collider: false);
            CreateBox("ReceptionDesk_AeroTrim", props, new Vector3(-7.2f, 0.90f, -1.40f), new Vector3(5.1f, 0.07f, 0.04f), _matWallAccentAero, collider: false);
            // Reception PC props from reusable DeskAndPC set (top surface = 1.13m)
            EnsurePropsLoaded();
            SpawnReusableProp(_props.monitor, "Reception_Monitor", props, new Vector3(-7.4f, 1.13f, -0.92f), Quaternion.identity, keepColliders: false);
            SpawnReusableProp(_props.keyboard, "Reception_Keyboard", props, new Vector3(-7.4f, 1.13f, -0.60f), Quaternion.identity, keepColliders: false);
            SpawnReusableProp(_props.mouse, "Reception_Mouse", props, new Vector3(-7.05f, 1.13f, -0.60f), Quaternion.identity, keepColliders: false);
            var hotelPlate = GameObject.CreatePrimitive(PrimitiveType.Quad);
            hotelPlate.name = "HotelSignPlate";
            hotelPlate.transform.SetParent(props, false);
            hotelPlate.transform.localPosition = new Vector3(-7.2f, 2.35f, 0.80f);
            hotelPlate.transform.localRotation = Quaternion.identity; // Quad faces -Z straight into the lobby!
            hotelPlate.transform.localScale = new Vector3(2.2f, 0.55f, 1f);
            hotelPlate.GetComponent<Renderer>().sharedMaterial = _matHotelSignFace;
            Object.DestroyImmediate(hotelPlate.GetComponent<Collider>());

            // Symmetrical hotel lounge benches & runner rug flanked cleanly by non-overlapping Aero guide strips (zero floor Z-fighting!)
            CreateBox("LoungeBench_S", props, new Vector3(-6.0f, 0.25f, -11.4f), new Vector3(3.4f, 0.50f, 0.72f), _matTrim);
            CreateBox("LoungeBench_S_Top", props, new Vector3(-6.0f, 0.52f, -11.4f), new Vector3(3.5f, 0.06f, 0.78f), _matWallAccentAero, collider: false);
            CreateBox("LobbyRug_Center", props, new Vector3(-6.5f, 0.008f, -6.0f), new Vector3(8.5f, 0.016f, 3.0f), _matCarpetLobby, collider: false);
            CreateBox("LobbyGuideStrip_L", props, new Vector3(-7.875f, 0.004f, -7.68f), new Vector3(11.25f, 0.008f, 0.06f), _matWallAccentAero, collider: false);
            CreateBox("LobbyGuideStrip_R", props, new Vector3(-7.875f, 0.004f, -4.32f), new Vector3(11.25f, 0.008f, 0.06f), _matWallAccentAero, collider: false);

            // Warm, welcoming hotel lobby ceiling lights leading the eye toward the Elevator
            Vector3[] lobbyLights = { new(-11.2f, 3.08f, -6.0f), new(-6.0f, 3.08f, -6.0f), new(-0.5f, 3.08f, -6.0f), new(-6.0f, 3.08f, -1.6f) };
            for (int i = 0; i < lobbyLights.Length; i++)
            {
                CreateBox($"LobbyFixHousing_{i + 1}", lights, lobbyLights[i] + new Vector3(0f, 0.05f, 0f), new Vector3(1.55f, 0.08f, 0.62f), _matTrim, collider: false);
                var fix = CreateBox($"LobbyFix_{i + 1}", lights, lobbyLights[i], new Vector3(1.40f, 0.06f, 0.48f), _matFixture, collider: false);
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", ArtPalette.LightElevatorCabin);
                mpb.SetColor("_EmissionColor", ArtPalette.LightElevatorCabin * 2.15f);
                fix.GetComponent<Renderer>().SetPropertyBlock(mpb);

                var lGo = new GameObject($"LobbyLight_{i + 1}");
                lGo.transform.SetParent(lights, false); // Unscaled parent! Never parent a Spot light under a flattened Fixture box.
                lGo.transform.localPosition = lobbyLights[i] + new Vector3(0f, -0.10f, 0f);
                lGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var l = lGo.AddComponent<Light>();
                LightingStandards.ApplyZeroLeakSpot(
                    l,
                    Color.Lerp(ArtPalette.LightOffice, ArtPalette.LightElevatorCabin, 0.55f),
                    21.0f,
                    12.5f,
                    LightingStandards.LobbySpotAngle,
                    LightingStandards.LobbyInnerSpotAngle,
                    LightShadows.Soft,
                    UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
            }

            // Custom spawn inside lobby looking straight West toward Elevator (L)
            var spawnGo = new GameObject("SpawnPoint_Lobby").transform;
            spawnGo.SetParent(root.transform, false);
            spawnGo.localPosition = new Vector3(1.5f, 0.05f, -6.0f);
            spawnGo.localRotation = Quaternion.Euler(0f, -90f, 0f);

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(null, null, null, null, moonList, spawnGo);

            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_HotelLobby.prefab");
        }

        // =========================================================================
        // =========================================================================
        // PREFAB 1: FLOOR 1 (1) — LINEAR 5-SWITCH GUIDED TUTORIAL (Blender-Approved)
        // Straight 32.6m corporate wing teaching every core verb naturally:
        //   Vestibule -> S1 (Walk & Switch) -> S2 (Open Glass Door) ->
        //   S3 (Crouch under Half-Lowered Security Rolling Shutter) ->
        //   S4 (Dark Inspection Room: Flashlight F) -> S5 (Final Electrical Bay)
        // =========================================================================
        [MenuItem("All of the Lights/Rebuild Floor 1 Linear Tutorial Only")]
        public static void RebuildFloor1TutorialOnly()
        {
            CreateMaterials();
            BuildAndSaveFloor1Prefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GreyboxCoreLoopBuilder] Rebuilt Floor_01.prefab (Linear 5-Switch Tutorial + Security Rolling Shutter).");
        }

        private static GameObject BuildAndSaveFloor1Prefab()
        {
            EnsurePropsLoaded();
            var root = new GameObject("Floor_01_Layout");
            var env = new GameObject("Environment").transform; env.SetParent(root.transform, false);
            var doorsRoot = new GameObject("Doors").transform; doorsRoot.SetParent(root.transform, false);
            var zonesRoot = new GameObject("LightZones").transform; zonesRoot.SetParent(root.transform, false);
            var switchesRoot = new GameObject("LightSwitches").transform; switchesRoot.SetParent(root.transform, false);
            var ventsRoot = new GameObject("FogVents").transform; ventsRoot.SetParent(root.transform, false);
            var signsRoot = new GameObject("ExitSigns").transform; signsRoot.SetParent(root.transform, false);
            var propsRoot = new GameObject("Props").transform; propsRoot.SetParent(root.transform, false);
            var moonRoot = new GameObject("Moonlight").transform; moonRoot.SetParent(root.transform, false);

            var allDoors = new List<DoorController>();
            var allSwitches = new List<LightSwitch>();
            var allVents = new List<FogVent>();
            var allExitSigns = new List<ExitSignController>();
            var allMoonLights = new List<Light>();

            // Floor & Ceiling Slabs (X = -14.12 .. +18.80, Z = -9.20 .. -1.80 -> never overlaps CabinFloor!)
            CreateBox("FloorSlab", env, new Vector3(2.34f, -0.10f, -5.50f), new Vector3(32.92f, 0.20f, 7.40f), _matFloor);
            CreateBox("CeilingSlab", env, new Vector3(2.34f, WallH + 0.10f, -5.50f), new Vector3(32.92f, 0.20f, 7.40f), _matCeiling);

            // Subtle Aero Teal floor guide strips leading linearly East along the 32m tutorial corridor (zero Z-fighting >=5mm above slab)
            CreateBox("FloorGuide_Strip_S", propsRoot, new Vector3(2.10f, 0.005f, -6.75f), new Vector3(31.40f, 0.006f, 0.06f), _matWallAccentAero, collider: false);
            CreateBox("FloorGuide_Strip_N", propsRoot, new Vector3(2.10f, 0.005f, -5.25f), new Vector3(31.40f, 0.006f, 0.06f), _matWallAccentAero, collider: false);

            // West Elevator Anchor Wall (X = -14.0, Elevator Z=-6.0 with doorHalfW=1.04m per Patch #2, Stairs Z=-3.1)
            CreateWallSegment("Wall_West_S", env, -9.12f, -7.04f, -14.0f, false, addAeroStripe: true);
            CreateWallSegment("Wall_West_Mid", env, -4.96f, -3.80f, -14.0f, false, addAeroStripe: true);
            CreateWallSegment("Wall_West_N", env, -2.40f, -1.88f, -14.0f, false, addAeroStripe: true);
            CreateBox("Header_Elevator", env, new Vector3(-14.0f, 2.80f, -6.0f), new Vector3(WallT - 0.008f, 0.80f, 2.12f), _matWall);
            CreateBox("Header_Elevator_Crown", env, new Vector3(-14.0f, WallH - 0.037f, -6.0f), new Vector3(WallT + 0.020f, 0.074f, 2.12f), _matTrim, collider: false);
            CreateBox("Header_Stairs", env, new Vector3(-14.0f, 2.75f, -3.1f), new Vector3(WallT - 0.008f, 0.90f, 1.44f), _matWall);
            CreateBox("Header_Stairs_Crown", env, new Vector3(-14.0f, WallH - 0.037f, -3.1f), new Vector3(WallT + 0.020f, 0.074f, 1.44f), _matTrim, collider: false);
            BuildLockedExitStairs(env);

            // South Outer Wall (Z = -9.0) with Moonlight Window in Vestibule (X = -12.2..-9.8)
            CreateWallSegment("Wall_South_W", env, -14.125f, -12.20f, -9.0f, true, addAeroStripe: true);
            CreateWindowWall("Window_South_Vestibule", env, moonRoot, new Vector3(-11.0f, 0f, -9.0f), 2.40f, true, Vector3.forward, allMoonLights);
            CreateWallSegment("Wall_South_E", env, -9.80f, 18.725f, -9.0f, true, addAeroStripe: true);

            // North Outer Wall (Z = -2.0 in Vestibule, stepping cleanly to Z = -3.20 along the linear wing)
            CreateWallSegment("Wall_North_Vestibule", env, -14.125f, -8.38f, -2.0f, true, addAeroStripe: true);
            CreateWallSegment("Wall_North_StepIn", env, -3.32f, -1.88f, -8.50f, false, addAeroStripe: true);
            CreateWallSegment("Wall_North_Corridor", env, -8.625f, 18.725f, -3.20f, true, addAeroStripe: true);

            // Far East End Wall (X = +18.60)
            CreateWallSegment("Wall_East_End", env, -9.12f, -3.08f, 18.60f, false, addAeroStripe: true);

            // Helper for sleek framed corporate archways (zero underside Z-fighting per Patch #2!)
            void BuildLinearArch(string name, float x, float openZ0, float openZ1, float openH)
            {
                float cz = 0.5f * (openZ0 + openZ1);
                float ow = openZ1 - openZ0;
                CreateWallSegment($"{name}_S", env, -9.0f, openZ0, x, false, addAeroStripe: true);
                CreateWallSegment($"{name}_N", env, openZ1, -3.20f, x, false, addAeroStripe: true);
                CreateBox($"Header_{name}", env, new Vector3(x, openH + (WallH - openH) * 0.5f, cz), new Vector3(WallT - 0.008f, WallH - openH, ow + 0.04f), _matWall);
                CreateBox($"Header_{name}_Crown", env, new Vector3(x, WallH - 0.037f, cz), new Vector3(WallT + 0.020f, 0.074f, ow + 0.04f), _matTrim, collider: false);
                CreateBox($"ArchTrim_{name}_S", env, new Vector3(x, (openH - 0.008f) * 0.5f, openZ0 + 0.02f), new Vector3(0.28f, openH - 0.008f, 0.08f), _matElevator, collider: false);
                CreateBox($"ArchTrim_{name}_N", env, new Vector3(x, (openH - 0.008f) * 0.5f, openZ1 - 0.02f), new Vector3(0.28f, openH - 0.008f, 0.08f), _matElevator, collider: false);
                CreateBox($"ArchTrim_{name}_Top", env, new Vector3(x, openH - 0.048f, cz), new Vector3(0.286f, 0.080f, ow + 0.04f), _matElevator, collider: false);
            }

            // Partition 0->1 (X = -8.50): Open wide archway into Station 1 (Switch 1)
            BuildLinearArch("VestibuleToS1", -8.50f, -7.25f, -4.75f, 2.50f);

            // Partition 1->2 (X = -2.00): Closed Office Door + Flanking Glass Sidelights (Teaches Open Door 'E')
            CreateWallSegment("Wall_S1S2_EdgeS", env, -9.0f, -7.83f, -2.0f, false, addAeroStripe: true);
            CreateWallSegment("Wall_S1S2_EdgeN", env, -4.17f, -3.20f, -2.0f, false, addAeroStripe: true);
            CreateInteriorGlassPartition("Glass_S1S2_S", env, new Vector3(-2.0f, 0f, -7.255f), 1.15f, false);
            CreateInteriorGlassPartition("Glass_S1S2_N", env, new Vector3(-2.0f, 0f, -4.745f), 1.15f, false);
            CreateBox("Post_S1S2_S", env, new Vector3(-2.0f, WallH * 0.5f, -7.83f), new Vector3(0.28f, WallH, 0.10f), _matElevator, collider: false);
            CreateBox("Post_S1S2_N", env, new Vector3(-2.0f, WallH * 0.5f, -4.17f), new Vector3(0.28f, WallH, 0.10f), _matElevator, collider: false);
            allDoors.Add(CreateDoor("Door_F1_Office", doorsRoot, new Vector3(-2.0f, 0f, -6.0f), false, 92f));

            // Partition 2->3 (X = +4.50): Open maintenance frame into Station 3 (Security Rolling Shutter)
            BuildLinearArch("S2ToS3", 4.50f, -7.25f, -4.75f, 2.45f);

            // STATION 3 (X = +7.25): HALF-LOWERED CORPORATE SECURITY ROLLING SHUTTER (Teaches Crouch 'Ctrl'!)
            // 15 individual aluminum slats + vertical guide tracks + overhead roller hood + rubber bottom seal + amber control box
            {
                float sx = 7.25f;
                float z0 = -7.38f, z1 = -4.62f, cz = -6.0f, openW = z1 - z0; // 2.76m wide
                float clearY = 1.28f; // Standing player (1.80m) MUST crouch (~0.95m) cleanly underneath!

                CreateWallSegment("Wall_Shutter_S", env, -9.0f, z0, sx, false, addAeroStripe: true);
                CreateWallSegment("Wall_Shutter_N", env, z1, -3.20f, sx, false, addAeroStripe: true);
                CreateBox("Header_Shutter", env, new Vector3(sx, 2.93f, cz), new Vector3(WallT - 0.008f, 0.54f, openW + 0.04f), _matWall);

                var shRoot = new GameObject("SecurityRollingShutter_F1").transform;
                shRoot.SetParent(doorsRoot, false);

                // Vertical steel guide tracks & overhead roller drum hood
                CreateBox("Shutter_Track_S", shRoot, new Vector3(sx, 1.36f, z0 + 0.02f), new Vector3(0.13f, 2.72f, 0.08f), _matTrim, collider: false);
                CreateBox("Shutter_Track_N", shRoot, new Vector3(sx, 1.36f, z1 - 0.02f), new Vector3(0.13f, 2.72f, 0.08f), _matTrim, collider: false);
                CreateBox("Shutter_HoodBox", shRoot, new Vector3(sx, 2.93f, cz), new Vector3(0.34f, 0.54f, openW + 0.12f), _matElevator, collider: false);
                CreateBox("Shutter_HoodBotTrim", shRoot, new Vector3(sx, 2.645f, cz), new Vector3(0.36f, 0.05f, openW + 0.12f), _matTrim, collider: false);

                // Solid invisible structural blocker collider + backing core from clearY..2.66m (zero light leaks & solid crouch collision!)
                CreateBox("Shutter_SolidCore", shRoot, new Vector3(sx, 0.5f * (clearY + 2.66f), cz), new Vector3(0.024f, 2.66f - clearY, openW - 0.06f), _matTrim, collider: true, castShadows: true);

                // 15 ribbed aluminum horizontal slats (slats 5-6 use dark contrast vision-slat band!)
                int nSlats = 15;
                float slatStart = clearY + 0.055f;
                float slatPitch = (2.63f - slatStart) / nSlats;
                for (int i = 0; i < nSlats; i++)
                {
                    float sy = slatStart + (i + 0.5f) * slatPitch;
                    bool isBand = (i == 5 || i == 6);
                    CreateBox($"Shutter_Slat_{i + 1:00}", shRoot, new Vector3(sx, sy, cz), new Vector3(0.046f, slatPitch - 0.008f, openW - 0.08f), isBand ? _matTrim : _matElevator, collider: false, castShadows: false);
                }

                // Bottom T-Bar, dark rubber weather seal, slim caution strip & W/E lift handles
                CreateBox("Shutter_BottomBar", shRoot, new Vector3(sx, clearY + 0.038f, cz), new Vector3(0.072f, 0.048f, openW - 0.08f), _matElevator, collider: false);
                CreateBox("Shutter_RubberSeal", shRoot, new Vector3(sx, clearY + 0.002f, cz), new Vector3(0.052f, 0.028f, openW - 0.08f), _matTrim, collider: false);
                CreateBox("Shutter_WarnLip", shRoot, new Vector3(sx, clearY + 0.034f, cz), new Vector3(0.076f, 0.024f, openW - 0.18f), _matVent, collider: false);
                CreateBox("Shutter_Handle_W", shRoot, new Vector3(sx - 0.050f, clearY + 0.105f, cz), new Vector3(0.026f, 0.034f, 0.36f), _matTrim, collider: false);
                CreateBox("Shutter_Handle_E", shRoot, new Vector3(sx + 0.050f, clearY + 0.105f, cz), new Vector3(0.026f, 0.034f, 0.36f), _matTrim, collider: false);

                // Wall-mounted shutter key-switch control box + subtle glowing amber LED on North flanking wall
                CreateBox("Shutter_CtrlBox", shRoot, new Vector3(sx - 0.146f, 1.42f, -4.27f), new Vector3(0.056f, 0.28f, 0.22f), _matTrim, collider: false);
                CreateBox("Shutter_CtrlFace", shRoot, new Vector3(sx - 0.176f, 1.42f, -4.27f), new Vector3(0.008f, 0.20f, 0.16f), _matElevator, collider: false);
                var led = CreateBox("Shutter_CtrlAmberLED", shRoot, new Vector3(sx - 0.181f, 1.48f, -4.27f), new Vector3(0.008f, 0.04f, 0.04f), _matFixture, collider: false);
                var ambMpb = new MaterialPropertyBlock();
                ambMpb.SetColor("_BaseColor", ArtPalette.Act4HazardYellow);
                ambMpb.SetColor("_EmissionColor", ArtPalette.Act4HazardYellow * 2.4f);
                led.GetComponent<Renderer>().SetPropertyBlock(ambMpb);
            }

            // Partition 3->4 (X = +10.50): Solid Closed Door isolating Dark Flashlight Room (Station 4)
            CreateWallSegment("Wall_S3S4_S", env, -9.0f, -6.68f, 10.50f, false, addAeroStripe: true);
            CreateWallSegment("Wall_S3S4_N", env, -5.32f, -3.20f, 10.50f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F1_DarkRoom", doorsRoot, new Vector3(10.50f, 0f, -6.0f), false, 92f));

            // Partition 4->5 (X = +14.60): Open archway framing Switch 5 dead-center down the corridor!
            BuildLinearArch("S4ToS5", 14.60f, -6.90f, -5.10f, 2.40f);

            // =====================================================================
            // CLEAN ACT 1 FURNITURE & REUSABLE 3D PROPS (Patch #5 — zero cube furniture!)
            // =====================================================================
            // Vestibule Rug + Lounge Bench
            CreateBox("Vestibule_Rug", propsRoot, new Vector3(-11.20f, 0.008f, -6.0f), new Vector3(4.40f, 0.014f, 2.20f), _matCarpetLobby, collider: false);
            var benchFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Furniture_V2/Furn_LoungeBench_V2.fbx");
            if (benchFbx != null)
            {
                var b = (GameObject)PrefabUtility.InstantiatePrefab(benchFbx, propsRoot);
                b.name = "Vestibule_LoungeBench";
                b.transform.localPosition = new Vector3(-10.8f, 0f, -8.35f);
                b.transform.localRotation = Quaternion.identity;
            }

            // Station 1: Credenza/Cabinet + Potted Plant + Framed Noticeboard on South Wall
            var cabFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Furniture_V2/Furn_StorageCabinet_V2.fbx");
            if (cabFbx != null)
            {
                var c1 = (GameObject)PrefabUtility.InstantiatePrefab(cabFbx, propsRoot);
                c1.name = "S1_StorageCabinet";
                c1.transform.localPosition = new Vector3(-5.30f, 0f, -8.45f);
                c1.transform.localRotation = Quaternion.identity;
            }
            var plantFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Props_Tier3/Prop_PottedPlant_V2.fbx");
            if (plantFbx != null)
            {
                var p1 = (GameObject)PrefabUtility.InstantiatePrefab(plantFbx, propsRoot);
                p1.name = "S1_PottedPlant";
                p1.transform.localPosition = new Vector3(-3.05f, 0f, -8.35f);
            }
            CreateBox("S1_NoticeFrame", propsRoot, new Vector3(-5.30f, 1.75f, -8.86f), new Vector3(2.0f, 0.80f, 0.05f), _matTrim, collider: false);
            CreateBox("S1_NoticeBoard", propsRoot, new Vector3(-5.30f, 1.75f, -8.83f), new Vector3(1.86f, 0.68f, 0.02f), _matWall, collider: false);

            // Station 2: Real Reusable Office Workstation (Desk + Chair + PC) & Storage Cabinet
            SpawnWorkstation("S2_OfficeWorkstation", propsRoot, new Vector3(1.30f, 0f, -7.85f), 0f);
            if (cabFbx != null)
            {
                var c2 = (GameObject)PrefabUtility.InstantiatePrefab(cabFbx, propsRoot);
                c2.name = "S2_FilingCabinet";
                c2.transform.localPosition = new Vector3(3.65f, 0f, -8.45f);
                c2.transform.localRotation = Quaternion.identity;
            }

            // Station 4 (Dark Flashlight Room): Clean inspection table on South side (leaves Switch 4 on North wall 100% unobstructed!)
            var deskFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Furniture_V2/Furn_OfficeDesk_V2.fbx");
            if (deskFbx != null)
            {
                var d4 = (GameObject)PrefabUtility.InstantiatePrefab(deskFbx, propsRoot);
                d4.name = "S4_InspectionDesk";
                d4.transform.localPosition = new Vector3(12.60f, 0f, -8.25f);
                d4.transform.localRotation = Quaternion.identity;
            }

            // Station 5 (Final Electrical Bay): Industrial Electrical Cabinets on South Wall
            var rackFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Furniture_V2/Furn_ServerRack_V2.fbx");
            if (rackFbx != null)
            {
                var r1 = (GameObject)PrefabUtility.InstantiatePrefab(rackFbx, propsRoot);
                r1.name = "S5_BreakerCabinet_1";
                r1.transform.localPosition = new Vector3(16.10f, 0f, -8.38f);
                var r2 = (GameObject)PrefabUtility.InstantiatePrefab(rackFbx, propsRoot);
                r2.name = "S5_BreakerCabinet_2";
                r2.transform.localPosition = new Vector3(17.45f, 0f, -8.38f);
            }

            // =====================================================================
            // 5 LINEAR TUTORIAL ZONES & FLUSH WALL SWITCHES (Patch #6 Exact Formula!)
            // WallT=0.24 -> alongX Z=-3.20 south face=-3.32 -> switch at Z=-3.38 (facing -Z)
            //            -> alongX Z=-9.00 north face=-8.88 -> switch at Z=-8.82 (facing +Z)
            //            -> alongZ X=18.60 west face=18.482 -> switch at X=18.422 (facing -X)
            // =====================================================================
            // 1. Vestibule + Entry Hall (Switch 1 — Open Hall)
            allSwitches.Add(BuildZoneAndSwitch("Entry Hall", zonesRoot, switchesRoot,
                new[] { new Vector3(-11.2f, 3.08f, -6.0f), new Vector3(-5.2f, 3.08f, -6.0f) },
                new Vector3(-5.20f, 1.45f, -3.38f), Quaternion.Euler(0f, 180f, 0f)));

            // 2. Closed Office (Switch 2 — Behind Closed Door w/ Glass Sidelights)
            allSwitches.Add(BuildZoneAndSwitch("Security Office", zonesRoot, switchesRoot,
                new[] { new Vector3(1.2f, 3.08f, -6.0f) },
                new Vector3(1.60f, 1.45f, -3.38f), Quaternion.Euler(0f, 180f, 0f)));

            // 3. Shutter Passage (Switch 3 — Beyond Half-Lowered Security Rolling Shutter)
            allSwitches.Add(BuildZoneAndSwitch("Shutter Passage", zonesRoot, switchesRoot,
                new[] { new Vector3(5.6f, 3.08f, -6.0f), new Vector3(9.1f, 3.08f, -6.0f) },
                new Vector3(9.40f, 1.45f, -8.82f), Quaternion.identity));

            // 4. Dark Inspection Room (Switch 4 — Intentionally Dim Room teaching Flashlight [F]!)
            allSwitches.Add(BuildZoneAndSwitch("Dark Inspection Room", zonesRoot, switchesRoot,
                new[] { new Vector3(12.5f, 3.08f, -6.0f) },
                new Vector3(12.80f, 1.45f, -3.38f), Quaternion.Euler(0f, 180f, 0f),
                ArtPalette.LightElevatorCabin, 2.2f));

            // 5. Electrical Bay (Switch 5 — Far East End facing straight down the 32m escape corridor!)
            allSwitches.Add(BuildZoneAndSwitch("Electrical Bay", zonesRoot, switchesRoot,
                new[] { new Vector3(16.6f, 3.08f, -6.0f) },
                new Vector3(18.422f, 1.45f, -6.00f), Quaternion.Euler(0f, -90f, 0f)));

            // Calm distant ambient intercom hum (hushes cleanly at >=50% switches OFF!)
            var humGo = new GameObject("IntercomHum_F1");
            humGo.transform.SetParent(propsRoot, false);
            humGo.transform.localPosition = new Vector3(-5.2f, 2.7f, -6.0f);
            humGo.AddComponent<AmbientHumSource>().Configure(110f, 0.07f, 18f, is3D: true);

            // Aligned overhead EXIT signs guiding straight back West to the Elevator!
            allExitSigns.Add(BuildExitSign("ExitSign_F1_Bay", signsRoot, new Vector3(14.20f, 2.75f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F1_Shutter", signsRoot, new Vector3(4.10f, 2.75f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F1_Entry", signsRoot, new Vector3(-8.10f, 2.75f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F1_Elevator", signsRoot, new Vector3(-13.55f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);

            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_01.prefab");
        }

        // =========================================================================
        // PREFAB 2: FLOOR 2 (2) — Clean Normal Atrium Loop Tutorial (NO fog, NO uncanny props)
        // =========================================================================
        private static GameObject BuildAndSaveFloor2Prefab()
        {
            var root = new GameObject("Floor_02_Layout");
            var env = new GameObject("Environment").transform; env.SetParent(root.transform, false);
            var doorsRoot = new GameObject("Doors").transform; doorsRoot.SetParent(root.transform, false);
            var zonesRoot = new GameObject("LightZones").transform; zonesRoot.SetParent(root.transform, false);
            var switchesRoot = new GameObject("LightSwitches").transform; switchesRoot.SetParent(root.transform, false);
            var ventsRoot = new GameObject("FogVents").transform; ventsRoot.SetParent(root.transform, false);
            var signsRoot = new GameObject("ExitSigns").transform; signsRoot.SetParent(root.transform, false);
            var propsRoot = new GameObject("Props").transform; propsRoot.SetParent(root.transform, false);
            var moonRoot = new GameObject("Moonlight").transform; moonRoot.SetParent(root.transform, false);

            var allDoors = new List<DoorController>();
            var allSwitches = new List<LightSwitch>();
            var allVents = new List<FogVent>();
            var allExitSigns = new List<ExitSignController>();
            var allMoonLights = new List<Light>();

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 0f), new Vector3(28.36f, 0.2f, 24.5f), _matFloor);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, WallH + 0.1f, 0f), new Vector3(28.36f, 0.2f, 24.5f), _matCeiling);

            CreateWallSegment("Wall_West_S", env, -12f, -7.0f, -14f, false, addAeroStripe: true);
            CreateWallSegment("Wall_West_Mid", env, -5.0f, -3.8f, -14f, false);
            CreateWallSegment("Wall_West_N", env, -2.4f, 12f, -14f, false);
            CreateBox("Header_Elevator", env, new Vector3(-14f, 2.8f, -6.0f), new Vector3(WallT - 0.008f, 0.8f, 2.04f), _matWall);
            CreateBox("Header_Elevator_Crown", env, new Vector3(-14f, WallH - 0.037f, -6.0f), new Vector3(WallT + 0.020f, 0.074f, 2.04f), _matTrim, collider: false);
            CreateBox("Header_Stairs", env, new Vector3(-14f, 2.75f, -3.1f), new Vector3(WallT - 0.008f, 0.9f, 1.44f), _matWall);
            CreateBox("Header_Stairs_Crown", env, new Vector3(-14f, WallH - 0.037f, -3.1f), new Vector3(WallT + 0.020f, 0.074f, 1.44f), _matTrim, collider: false);
            BuildLockedExitStairs(env);

            CreateWallSegment("Wall_East_S", env, -12f, -2f, 14f, false);
            CreateWindowWall("Window_East_Atrium", env, moonRoot, new Vector3(14f, 0f, 0f), 4.0f, false, Vector3.left, allMoonLights);
            CreateWallSegment("Wall_East_N", env, 2f, 12f, 14f, false);

            CreateWallSegment("Wall_South_W", env, -14.125f, -4f, -12f, true);
            CreateWindowWall("Window_South_Suite", env, moonRoot, new Vector3(-2f, 0f, -12f), 4.0f, true, Vector3.forward, allMoonLights);
            CreateWallSegment("Wall_South_E", env, 0f, 14.125f, -12f, true);

            CreateWallSegment("Wall_North_W", env, -14.125f, 0f, 12f, true);
            CreateWindowWall("Window_North_Suite", env, moonRoot, new Vector3(2f, 0f, 12f), 4.0f, true, Vector3.back, allMoonLights);
            CreateWallSegment("Wall_North_E", env, 4f, 14.125f, 12f, true);

            // Elevator Vestibule (X = -14..-7, Z = -10..-2) with flush brushed-steel Arch Portal (zero corner notch!)
            CreateWallSegment("Wall_Lobby_S", env, -14.125f, -6.875f, -10f, true, addAeroStripe: true);
            CreateWallSegment("Wall_Lobby_N", env, -14.125f, -6.875f, -2f, true, addAeroStripe: true);
            CreateWallSegment("Wall_Lobby_Arch_S", env, -10f, -6.88f, -7f, false, addAeroStripe: true);
            CreateWallSegment("Wall_Lobby_Arch_N", env, -4.8f, -2f, -7f, false, addAeroStripe: true);
            CreateBox("Header_LobbyArch", env, new Vector3(-7f, 2.8f, -5.84f), new Vector3(WallT - 0.008f, 0.8f, 2.14f), _matWall);
            CreateBox("Header_LobbyArch_Crown", env, new Vector3(-7f, WallH - 0.037f, -5.84f), new Vector3(WallT + 0.020f, 0.074f, 2.14f), _matTrim, collider: false);
            CreateBox("ArchTrim_S", env, new Vector3(-7f, 1.2f, -6.84f), new Vector3(0.31f, 2.4f, 0.08f), _matElevator, collider: false);
            CreateBox("ArchTrim_N", env, new Vector3(-7f, 1.2f, -4.84f), new Vector3(0.31f, 2.4f, 0.08f), _matElevator, collider: false);
            CreateBox("ArchTrim_Top", env, new Vector3(-7f, 2.435f, -5.84f), new Vector3(0.316f, 0.084f, 2.08f), _matElevator, collider: false);

            // Clean, straight Central Glass Atrium Core with brushed-steel corner posts sealing every perpendicular glass joint!
            CreateInteriorGlassPartition("Atrium_W_S", env, new Vector3(-3f, 0f, -2.0f), 4.0f, false);
            CreateInteriorGlassPartition("Atrium_W_N", env, new Vector3(-3f, 0f, 2.0f), 4.0f, false);
            CreateInteriorGlassPartition("Atrium_E_S", env, new Vector3(5f, 0f, -2.0f), 4.0f, false);
            CreateInteriorGlassPartition("Atrium_E_N", env, new Vector3(5f, 0f, 2.0f), 4.0f, false);
            CreateInteriorGlassPartition("Atrium_S", env, new Vector3(1f, 0f, -4f), 8.0f, true);
            CreateInteriorGlassPartition("Atrium_N", env, new Vector3(1f, 0f, 4f), 8.0f, true);
            CreateBox("Atrium_Post_SW", env, new Vector3(-3f, WallH * 0.5f, -4f), new Vector3(0.30f, WallH, 0.30f), _matElevator);
            CreateBox("Atrium_Post_NW", env, new Vector3(-3f, WallH * 0.5f, 4f), new Vector3(0.30f, WallH, 0.30f), _matElevator);
            CreateBox("Atrium_Post_SE", env, new Vector3(5f, WallH * 0.5f, -4f), new Vector3(0.30f, WallH, 0.30f), _matElevator);
            CreateBox("Atrium_Post_NE", env, new Vector3(5f, WallH * 0.5f, 4f), new Vector3(0.30f, WallH, 0.30f), _matElevator);
            CreateBox("Atrium_Mullion_W", env, new Vector3(-3f, WallH * 0.5f, 0f), new Vector3(0.29f, WallH, 0.12f), _matElevator, collider: false);
            CreateBox("Atrium_Mullion_E", env, new Vector3(5f, WallH * 0.5f, 0f), new Vector3(0.29f, WallH, 0.12f), _matElevator, collider: false);
            CreateBox("Atrium_PlanterPlinth", propsRoot, new Vector3(1f, 0.55f, 0f), new Vector3(2.4f, 1.1f, 2.4f), _matTrim);
            CreateBox("Atrium_AeroRing", propsRoot, new Vector3(1f, 1.14f, 0f), new Vector3(2.5f, 0.08f, 2.5f), _matWallAccentAero, collider: false);

            // Outer Suite Rooms around the Ring Corridor (mitered cleanly into perpendicular walls!)
            CreateWallSegment("Wall_RingS_1", env, -7.125f, -4.7f, -7f, true, addAeroStripe: true);
            CreateWallSegment("Wall_RingS_2", env, -3.3f, 4.3f, -7f, true, addAeroStripe: true);
            CreateWallSegment("Wall_RingS_3", env, 5.7f, 14.125f, -7f, true, addAeroStripe: true);
            CreateWallSegment("Wall_S_Div", env, -12f, -7f, 1f, false);
            allDoors.Add(CreateDoor("Door_Suite201", doorsRoot, new Vector3(-4.0f, 0f, -7f), true, 92f));
            allDoors.Add(CreateDoor("Door_Suite202", doorsRoot, new Vector3(5.0f, 0f, -7f), true, 92f));

            CreateWallSegment("Wall_RingN_1", env, -7.125f, -2.7f, 7f, true, addAeroStripe: true);
            CreateWallSegment("Wall_RingN_2", env, -1.3f, 5.3f, 7f, true, addAeroStripe: true);
            CreateWallSegment("Wall_RingN_3", env, 6.7f, 14.125f, 7f, true, addAeroStripe: true);
            CreateWallSegment("Wall_N_Div", env, 7f, 12f, 2f, false);
            allDoors.Add(CreateDoor("Door_Suite205", doorsRoot, new Vector3(-2.0f, 0f, 7f), true, 92f));
            allDoors.Add(CreateDoor("Door_Suite206", doorsRoot, new Vector3(6.0f, 0f, 7f), true, 92f));

            CreateWallSegment("Wall_RingE_1", env, -7f, -4.2f, 8f, false, addAeroStripe: true);
            CreateWallSegment("Wall_RingE_2", env, -2.8f, 2.8f, 8f, false, addAeroStripe: true);
            CreateWallSegment("Wall_RingE_3", env, 4.2f, 7f, 8f, false, addAeroStripe: true);
            CreateWallSegment("Wall_E_Div", env, 7.875f, 14.125f, 0f, true);
            allDoors.Add(CreateDoor("Door_Suite203", doorsRoot, new Vector3(8f, 0f, -3.5f), false, 92f));
            allDoors.Add(CreateDoor("Door_Suite204", doorsRoot, new Vector3(8f, 0f, 3.5f), false, 92f));

            CreateWallSegment("Wall_WN_1", env, -2f, 3.8f, -7f, false, addAeroStripe: true);
            CreateWallSegment("Wall_WN_2", env, 5.2f, 12f, -7f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_WestLaundry", doorsRoot, new Vector3(-7f, 0f, 4.5f), false, 92f));

            // Clean corporate hotel furniture (zero uncanny/tilted props!)
            CreateBox("Prop_201_Bed", propsRoot, new Vector3(-4.5f, 0.32f, -10.5f), new Vector3(2.0f, 0.64f, 2.2f), _matWall);
            CreateBox("Prop_202_Desk", propsRoot, new Vector3(8.5f, 0.42f, -10.2f), new Vector3(2.6f, 0.84f, 1.0f), _matProp);
            // Floor 2 Option C: Single warm coffee mug left on Suite 202 desk (early Idea #10 foreshadowing!)
            BuildWarmCoffeeMug(propsRoot, new Vector3(8.1f, 0.84f, -10.05f));
            CreateBox("Prop_203_Table", propsRoot, new Vector3(11.4f, 0.42f, -3.5f), new Vector3(2.2f, 0.84f, 1.2f), _matProp);
            CreateBox("Prop_204_Cabinet", propsRoot, new Vector3(12.8f, 1.0f, 3.5f), new Vector3(0.9f, 2.0f, 2.4f), _matTrim);
            CreateBox("Prop_205_Table", propsRoot, new Vector3(-3.0f, 0.42f, 10.2f), new Vector3(2.8f, 0.84f, 1.2f), _matProp);
            CreateBox("Prop_206_Bed", propsRoot, new Vector3(8.8f, 0.32f, 10.5f), new Vector3(2.2f, 0.64f, 2.0f), _matWall);
            CreateBox("Prop_LaundryRack", propsRoot, new Vector3(-11.5f, 1.15f, 7.5f), new Vector3(1.2f, 2.3f, 3.2f), _matElevator);

            // 8 Zones & 8 One-Way Switches (kept out of elevator vestibule!)
            allSwitches.Add(BuildZoneAndSwitch("Suite 201", zonesRoot, switchesRoot, new[] { new Vector3(-4.0f, 3.08f, -9.5f) }, new Vector3(-6.82f, 1.45f, -9.8f), Quaternion.Euler(0f, 90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Suite 202", zonesRoot, switchesRoot, new[] { new Vector3(5.0f, 3.08f, -9.5f), new Vector3(10.5f, 3.08f, -9.5f) }, new Vector3(13.82f, 1.45f, -9.6f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Suite 203", zonesRoot, switchesRoot, new[] { new Vector3(11.0f, 3.08f, -3.5f) }, new Vector3(13.82f, 1.45f, -3.5f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Suite 204", zonesRoot, switchesRoot, new[] { new Vector3(11.0f, 3.08f, 3.5f) }, new Vector3(13.82f, 1.45f, 5.2f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Suite 205", zonesRoot, switchesRoot, new[] { new Vector3(-2.0f, 3.08f, 9.5f) }, new Vector3(-6.82f, 1.45f, 9.5f), Quaternion.Euler(0f, 90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Suite 206", zonesRoot, switchesRoot, new[] { new Vector3(6.5f, 3.08f, 9.5f), new Vector3(11.0f, 3.08f, 9.5f) }, new Vector3(13.82f, 1.45f, 9.5f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Linen Room", zonesRoot, switchesRoot, new[] { new Vector3(-10.5f, 3.08f, 4.5f), new Vector3(-10.5f, 3.08f, 9.2f) }, new Vector3(-13.82f, 1.45f, 4.5f), Quaternion.Euler(0f, 90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Atrium Ring", zonesRoot, switchesRoot, new[] { new Vector3(-10.5f, 3.08f, -6.0f), new Vector3(-5.0f, 3.08f, -5.5f), new Vector3(-5.0f, 3.08f, 5.5f), new Vector3(1.0f, 3.08f, -5.5f), new Vector3(1.0f, 3.08f, 5.5f), new Vector3(6.5f, 3.08f, 0.0f) }, new Vector3(7.82f, 1.45f, 0.0f), Quaternion.Euler(0f, -90f, 0f)));

            // Floor 2 is still normal tutorial — NO fog vents & NO fog!
            allExitSigns.Add(BuildExitSign("ExitSign_F2_EastRing", signsRoot, new Vector3(6.5f, 2.80f, -5.5f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F2_NorthRing", signsRoot, new Vector3(1.0f, 2.80f, 5.5f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F2_WestRing", signsRoot, new Vector3(-5.0f, 2.80f, -2.5f), Quaternion.identity));
            allExitSigns.Add(BuildExitSign("ExitSign_F2_Vestibule", signsRoot, new Vector3(-7.0f, 2.66f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F2_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);

            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_02.prefab");
        }

        // =========================================================================
        // PREFAB 3: FLOOR 3 (3) — BESPOKE Open-Plan Executive Bullpen + L-Shaped Private Wing!
        // Completely distinct from F1 T-Spine & F2 Ring Atrium; first slow creeping fog (0.65 c/s).
        // =========================================================================
        private static GameObject BuildAndSaveFloor3Prefab()
        {
            UseAct1Theme();
            var root = new GameObject("Floor_03_Layout");
            var env = new GameObject("Environment").transform; env.SetParent(root.transform, false);
            var doorsRoot = new GameObject("Doors").transform; doorsRoot.SetParent(root.transform, false);
            var zonesRoot = new GameObject("LightZones").transform; zonesRoot.SetParent(root.transform, false);
            var switchesRoot = new GameObject("LightSwitches").transform; switchesRoot.SetParent(root.transform, false);
            var ventsRoot = new GameObject("FogVents").transform; ventsRoot.SetParent(root.transform, false);
            var signsRoot = new GameObject("ExitSigns").transform; signsRoot.SetParent(root.transform, false);
            var propsRoot = new GameObject("Props").transform; propsRoot.SetParent(root.transform, false);
            var moonRoot = new GameObject("Moonlight").transform; moonRoot.SetParent(root.transform, false);

            var allDoors = new List<DoorController>();
            var allSwitches = new List<LightSwitch>();
            var allVents = new List<FogVent>();
            var allExitSigns = new List<ExitSignController>();
            var allMoonLights = new List<Light>();

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matFloor);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, WallH + 0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matCeiling);

            CreateWallSegment("Wall_West_S", env, -10f, -7.0f, -14f, false, addAeroStripe: true);
            CreateWallSegment("Wall_West_Mid", env, -5.0f, -3.8f, -14f, false);
            CreateWallSegment("Wall_West_N", env, -2.4f, 12f, -14f, false);
            CreateBox("Header_Elevator", env, new Vector3(-14f, 2.8f, -6.0f), new Vector3(WallT - 0.008f, 0.8f, 2.04f), _matWall);
            CreateBox("Header_Elevator_Crown", env, new Vector3(-14f, WallH - 0.037f, -6.0f), new Vector3(WallT + 0.020f, 0.074f, 2.04f), _matTrim, collider: false);
            CreateBox("Header_Stairs", env, new Vector3(-14f, 2.75f, -3.1f), new Vector3(WallT - 0.008f, 0.9f, 1.44f), _matWall);
            CreateBox("Header_Stairs_Crown", env, new Vector3(-14f, WallH - 0.037f, -3.1f), new Vector3(WallT + 0.020f, 0.074f, 1.44f), _matTrim, collider: false);
            BuildLockedExitStairs(env);

            CreateWallSegment("Wall_South_W", env, -14.125f, -9f, -10f, true, addAeroStripe: true);
            CreateWindowWall("Window_South_Bullpen", env, moonRoot, new Vector3(-6f, 0f, -10f), 6.0f, true, Vector3.forward, allMoonLights);
            CreateWallSegment("Wall_South_Mid", env, -3f, 7f, -10f, true, addAeroStripe: true);
            CreateWindowWall("Window_South_Director", env, moonRoot, new Vector3(9.5f, 0f, -10f), 5.0f, true, Vector3.forward, allMoonLights);
            CreateWallSegment("Wall_South_E", env, 12f, 14.125f, -10f, true);

            CreateWallSegment("Wall_North_W", env, -14.125f, -4f, 12f, true);
            CreateWindowWall("Window_North_Lounge", env, moonRoot, new Vector3(-1f, 0f, 12f), 6.0f, true, Vector3.back, allMoonLights);
            CreateWallSegment("Wall_North_E", env, 2f, 14.125f, 12f, true);
            CreateWallSegment("Wall_East", env, -10f, 12f, 14f, false);

            // Wide Open-Plan Executive Bullpen (X=-14..+4, Z=-10..+2) with 4 columns (NO vestibule box!)
            Vector3[] cols = { new(-8.5f, 1.6f, -7.8f), new(-8.5f, 1.6f, -1.2f), new(-1.5f, 1.6f, -7.8f), new(-1.5f, 1.6f, -1.2f) };
            for (int i = 0; i < cols.Length; i++)
            {
                CreateBox($"BullpenCol_{i + 1}", propsRoot, cols[i], new Vector3(0.56f, WallH, 0.56f), _matWall);
                CreateBox($"BullpenColBase_{i + 1}", propsRoot, new Vector3(cols[i].x, 0.08f, cols[i].z), new Vector3(0.62f, 0.16f, 0.62f), _matTrim, collider: false);
                CreateBox($"BullpenColStripe_{i + 1}", propsRoot, new Vector3(cols[i].x, 1.12f, cols[i].z), new Vector3(0.58f, 0.06f, 0.58f), _matWallAccentAero, collider: false);
            }

            // South-East Director Suite (X=+4..+14, Z=-10..-2)
            CreateWallSegment("Wall_Director_W1", env, -10f, -6.7f, 4f, false, addAeroStripe: true);
            CreateWallSegment("Wall_Director_W2", env, -5.3f, -2f, 4f, false, addAeroStripe: true);
            CreateWallSegment("Wall_Director_N", env, 3.875f, 14.125f, -2f, true, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F3_Director", doorsRoot, new Vector3(4f, 0f, -6.0f), false, 92f));

            // North-West Boardroom (X=-14..-6, Z=+2..+12) framed with frosted glass along Bullpen edge
            CreateInteriorGlassPartition("Glass_F3_BoardroomS", env, new Vector3(-10f, 0f, 2f), 8.0f, true);
            CreateBox("GlassPost_Boardroom_SE", env, new Vector3(-6f, WallH * 0.5f, 2f), new Vector3(0.30f, WallH, 0.30f), _matElevator);
            CreateWallSegment("Wall_Boardroom_E1", env, 2f, 4.3f, -6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_Boardroom_E2", env, 5.7f, 12f, -6f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F3_Boardroom", doorsRoot, new Vector3(-6f, 0f, 5.0f), false, -92f));

            // North-Center Executive Lounge (X=-6..+6, Z=+6..+12) forming the L-Corridor
            CreateWallSegment("Wall_Lounge_S1", env, -6.125f, -0.7f, 6f, true, addAeroStripe: true);
            CreateWallSegment("Wall_Lounge_S2", env, 0.7f, 6.125f, 6f, true, addAeroStripe: true);
            CreateWallSegment("Wall_Lounge_E", env, 6f, 12f, 6f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F3_Lounge", doorsRoot, new Vector3(0f, 0f, 6f), true, 92f));

            // Far-East Executive Pantry (X=+10..+14, Z=+2..+12) forming the North Leg of the L-Corridor (X=+6..+10)
            CreateWallSegment("Wall_Pantry_S", env, 9.875f, 14.125f, 2f, true, addAeroStripe: true);
            CreateWallSegment("Wall_Pantry_W1", env, 2f, 7.3f, 10f, false, addAeroStripe: true);
            CreateWallSegment("Wall_Pantry_W2", env, 8.7f, 12f, 10f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F3_Pantry", doorsRoot, new Vector3(10f, 0f, 8.0f), false, 92f));

            // Open-plan workstation pods & executive furniture (real reusable prefabs from Assets/_Project/Prefabs/Props!)
            SpawnWorkstation("Workstation_Bullpen_1", propsRoot, new Vector3(-5.0f, 0f, -6.5f), 0f, withChair: true, includeTower: true);
            SpawnWorkstation("Workstation_Bullpen_2", propsRoot, new Vector3(-5.0f, 0f, -2.5f), 180f, withChair: true, includeTower: true);
            SpawnWorkstation("Workstation_Bullpen_3", propsRoot, new Vector3(1.0f, 0f, -4.5f), -90f, withChair: true, includeTower: true);
            SpawnWorkstation("Workstation_Director", propsRoot, new Vector3(9.5f, 0f, -6.0f), -90f, withChair: true, includeTower: true);
            CreateBox("BoardroomTable", propsRoot, new Vector3(-10.0f, 0.42f, 7.0f), new Vector3(4.2f, 0.84f, 1.8f), _matProp);
            CreateBox("LoungeSofa", propsRoot, new Vector3(0f, 0.34f, 10.5f), new Vector3(4.6f, 0.68f, 1.0f), _matTrim);
            CreateBox("PantryCounter", propsRoot, new Vector3(13.2f, 0.48f, 6.8f), new Vector3(1.1f, 0.96f, 5.2f), _matProp);

            // 7 Zones & Switches (BullpenCol_3 East face = -1.22 -> mount at -1.160 per Patch #6!)
            allSwitches.Add(BuildZoneAndSwitch("Bullpen West", zonesRoot, switchesRoot, new[] { new Vector3(-10.5f, 3.08f, -5.5f), new Vector3(-6.0f, 3.08f, -5.5f) }, new Vector3(-1.16f, 1.45f, -7.8f), Quaternion.Euler(0f, 90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Bullpen East", zonesRoot, switchesRoot, new[] { new Vector3(-5.5f, 3.08f, -1.0f), new Vector3(0.5f, 3.08f, -4.5f), new Vector3(1.0f, 3.08f, 1.0f) }, new Vector3(3.82f, 1.45f, -3.4f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Director Suite", zonesRoot, switchesRoot, new[] { new Vector3(7.5f, 3.08f, -6.0f), new Vector3(11.5f, 3.08f, -6.0f) }, new Vector3(13.82f, 1.45f, -6.0f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Boardroom NW", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, 3.08f, 5.0f), new Vector3(-10.0f, 3.08f, 9.2f) }, new Vector3(-13.82f, 1.45f, 7.0f), Quaternion.Euler(0f, 90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Executive Lounge", zonesRoot, switchesRoot, new[] { new Vector3(-2.5f, 3.08f, 9.0f), new Vector3(2.5f, 3.08f, 9.0f) }, new Vector3(5.82f, 1.45f, 9.0f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("East Pantry", zonesRoot, switchesRoot, new[] { new Vector3(12.0f, 3.08f, 6.5f) }, new Vector3(13.82f, 1.45f, 10.2f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("L-Corridor Wing", zonesRoot, switchesRoot, new[] { new Vector3(2.0f, 3.08f, 4.0f), new Vector3(8.0f, 3.08f, 0.5f), new Vector3(8.0f, 3.08f, 5.0f), new Vector3(8.0f, 3.08f, 9.5f) }, new Vector3(6.18f, 1.45f, 10.0f), Quaternion.Euler(0f, 90f, 0f)));

            // Floor 3 Option B: Widened hazard warning signage on solid door-free L-corridor end walls!
            allVents.Add(BuildFogVent("FogVent_F3_NorthLeg", ventsRoot, new Vector3(8.0f, 2.25f, 11.84f), Quaternion.Euler(0f, 180f, 0f), wideWarningSignage: true));
            allVents.Add(BuildFogVent("FogVent_F3_EastAlcove", ventsRoot, new Vector3(13.84f, 2.25f, 0.0f), Quaternion.Euler(0f, -90f, 0f), wideWarningSignage: true));

            allExitSigns.Add(BuildExitSign("ExitSign_F3_NorthLeg", signsRoot, new Vector3(8.0f, 2.80f, 4.0f), Quaternion.identity));
            allExitSigns.Add(BuildExitSign("ExitSign_F3_MidL", signsRoot, new Vector3(2.0f, 2.80f, 3.6f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F3_Bullpen", signsRoot, new Vector3(-4.0f, 2.80f, -5.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F3_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_03.prefab");
        }

        private static GameObject SaveAndDestroyPrefab(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // Hero Persistent Elevator & Modular COP live in ElevatorBuilder.cs (partial class).

        // =========================================================================
        // ASSETS: CONFIG PRESETS, FLOOR DEFS, NARRATOR LINES
        // =========================================================================
        private struct ConfigSet
        {
            public FloorConfigSO lobby;
            public FloorConfigSO act1Slow;
            public FloorConfigSO act1Floor4;
            public FloorConfigSO act2Med;
            public FloorConfigSO act2Dark;
            public FloorConfigSO act2Fast;
            public FloorConfigSO act3Fast10;
            public FloorConfigSO act3Fast11;
            public FloorConfigSO act3Spiral12;
            public FloorConfigSO act3Climax13;
            public FloorConfigSO act4Reveal14;
            public FloorConfigSO act4Observatory15;
            public FloorConfigSO act4Scaffold16;
            public FloorConfigSO act4Turbine17;
            public FloorConfigSO act4OuterLobby18;
            public FloorConfigSO act4Climax19;
            public FloorConfigSO tenseChase;
        }

        private static ConfigSet CreateFloorConfigPresets()
        {
            var lobby = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_HotelLobby.asset", cfg =>
            {
                cfg.presetName = "Hotel_Lobby (Safe)";
                cfg.description = "Warm night hotel lobby opening. No fog, no switches.";
                cfg.fogSpreadSpeed = 0f;
                cfg.moonlightIntensity = 7.0f;
                ApplyPaletteToConfig(cfg);
                cfg.ambientLitSky = new Color(0.42f, 0.44f, 0.50f);
                cfg.ambientLitEquator = new Color(0.32f, 0.30f, 0.30f);
            });

            var slow = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act1_Slow.asset", cfg =>
            {
                cfg.presetName = "Act1_Slow (Floor 3)";
                cfg.description = "Very slow fog wave (0.65 c/s) to evoke 'what is that? nevermind'.";
                cfg.fogSpreadSpeed = 0.65f;
                cfg.closedDoorDelaySeconds = 3.0f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
            });

            var floor4 = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act1_Floor4.asset", cfg =>
            {
                cfg.presetName = "Act1_Floor4 (Records)";
                cfg.description = "Slightly firmer creeping fog (0.95 c/s) closing Act 1.";
                cfg.fogSpreadSpeed = 0.95f;
                cfg.closedDoorDelaySeconds = 2.8f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
            });

            var act2Med = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act2_Med.asset", cfg =>
            {
                cfg.presetName = "Act2_Med (Floors 5-6)";
                cfg.description = "Uncanny office ambience + medium creeping dark fog (1.20 c/s).";
                cfg.fogSpreadSpeed = 1.20f;
                cfg.closedDoorDelaySeconds = 2.6f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
                cfg.ambientLitSky = ArtPalette.AmbientAct2LitSky;
                cfg.ambientLitEquator = ArtPalette.AmbientAct2LitEquator;
                cfg.ambientLitGround = ArtPalette.AmbientAct2LitGround;
                cfg.ambientDarkSky = ArtPalette.AmbientAct2DarkSky;
                cfg.ambientDarkEquator = ArtPalette.AmbientAct2DarkEquator;
                cfg.ambientDarkGround = ArtPalette.AmbientAct2DarkGround;
                cfg.moonlightIntensity = 4.2f;
            });

            var act2Dark = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act2_Dark.asset", cfg =>
            {
                cfg.presetName = "Act2_Dark (Floor 7 Shadow Corridors)";
                cfg.description = "Deeper shadow corridors with reduced ambient + active MON-02 + 1.45 c/s fog.";
                cfg.fogSpreadSpeed = 1.45f;
                cfg.closedDoorDelaySeconds = 2.4f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
                cfg.ambientLitSky = new Color(0.18f, 0.21f, 0.22f);
                cfg.ambientLitEquator = new Color(0.12f, 0.14f, 0.15f);
                cfg.ambientLitGround = new Color(0.06f, 0.07f, 0.08f);
                cfg.ambientDarkSky = ArtPalette.AmbientAct2DarkSky;
                cfg.ambientDarkEquator = ArtPalette.AmbientAct2DarkEquator;
                cfg.ambientDarkGround = ArtPalette.AmbientAct2DarkGround;
                cfg.moonlightIntensity = 2.8f;
            });

            var act2Fast = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act2_Fast.asset", cfg =>
            {
                cfg.presetName = "Act2_Fast (Floors 8-9)";
                cfg.description = "Escalated Act 2 chase: fast flood-fill fog (1.85 c/s) + active MON-02.";
                cfg.fogSpreadSpeed = 1.85f;
                cfg.closedDoorDelaySeconds = 2.3f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
                cfg.ambientLitSky = ArtPalette.AmbientAct2LitSky;
                cfg.ambientLitEquator = ArtPalette.AmbientAct2LitEquator;
                cfg.ambientLitGround = ArtPalette.AmbientAct2LitGround;
                cfg.ambientDarkSky = ArtPalette.AmbientAct2DarkSky;
                cfg.ambientDarkEquator = ArtPalette.AmbientAct2DarkEquator;
                cfg.ambientDarkGround = ArtPalette.AmbientAct2DarkGround;
                cfg.moonlightIntensity = 3.5f;
            });

            var tense = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Tense_Chase.asset", cfg =>
            {
                cfg.presetName = "Tense_Chase (Secret Floor)";
                cfg.description = "Relentless flood-fill fog wave requiring smart route planning and closing doors.";
                cfg.fogSpreadSpeed = 3.2f;
                cfg.closedDoorDelaySeconds = 2.2f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
            });

            var act3Fast10 = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act3_F10.asset", cfg =>
            {
                cfg.presetName = "Act3_F10 (Plank Wing)";
                cfg.description = "Brutalist plank-barricaded containment wing with fast flood-fill fog (1.95 c/s).";
                cfg.fogSpreadSpeed = 1.95f;
                cfg.closedDoorDelaySeconds = 2.2f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
                cfg.ambientLitSky = ArtPalette.AmbientAct3LitSky;
                cfg.ambientLitEquator = ArtPalette.AmbientAct3LitEquator;
                cfg.ambientLitGround = ArtPalette.AmbientAct3LitGround;
                cfg.ambientDarkSky = ArtPalette.AmbientAct3DarkSky;
                cfg.ambientDarkEquator = ArtPalette.AmbientAct3DarkEquator;
                cfg.ambientDarkGround = ArtPalette.AmbientAct3DarkGround;
            });

            var act3Fast11 = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act3_F11.asset", cfg =>
            {
                cfg.presetName = "Act3_F11 (Chain-Link Maze)";
                cfg.description = "See-through wire cage labyrinth with fast fog (2.05 c/s).";
                cfg.fogSpreadSpeed = 2.05f;
                cfg.closedDoorDelaySeconds = 2.2f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
                cfg.ambientLitSky = ArtPalette.AmbientAct3LitSky;
                cfg.ambientLitEquator = ArtPalette.AmbientAct3LitEquator;
                cfg.ambientLitGround = ArtPalette.AmbientAct3LitGround;
                cfg.ambientDarkSky = ArtPalette.AmbientAct3DarkSky;
                cfg.ambientDarkEquator = ArtPalette.AmbientAct3DarkEquator;
                cfg.ambientDarkGround = ArtPalette.AmbientAct3DarkGround;
            });

            var act3Spiral12 = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act3_F12.asset", cfg =>
            {
                cfg.presetName = "Act3_F12 (No-Exit Spiral)";
                cfg.description = "Dual-vent fast fog (2.15 c/s) squeezing through a concentric concrete spiral.";
                cfg.fogSpreadSpeed = 2.15f;
                cfg.closedDoorDelaySeconds = 2.0f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
                cfg.ambientLitSky = ArtPalette.AmbientAct3LitSky;
                cfg.ambientLitEquator = ArtPalette.AmbientAct3LitEquator;
                cfg.ambientLitGround = ArtPalette.AmbientAct3LitGround;
                cfg.ambientDarkSky = ArtPalette.AmbientAct3DarkSky;
                cfg.ambientDarkEquator = ArtPalette.AmbientAct3DarkEquator;
                cfg.ambientDarkGround = ArtPalette.AmbientAct3DarkGround;
            });

            var act3Climax13 = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act3_F13.asset", cfg =>
            {
                cfg.presetName = "Act3_F13 (Exit Stairs Climax)";
                cfg.description = "Jammed elevator + fast dual-vent fog (2.25 c/s) — break open Exit Stairs!";
                cfg.fogSpreadSpeed = 2.25f;
                cfg.closedDoorDelaySeconds = 2.0f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
                cfg.ambientLitSky = ArtPalette.AmbientAct3LitSky;
                cfg.ambientLitEquator = ArtPalette.AmbientAct3LitEquator;
                cfg.ambientLitGround = ArtPalette.AmbientAct3LitGround;
                cfg.ambientDarkSky = ArtPalette.AmbientAct3DarkSky;
                cfg.ambientDarkEquator = ArtPalette.AmbientAct3DarkEquator;
                cfg.ambientDarkGround = ArtPalette.AmbientAct3DarkGround;
            });

            var act4Reveal14 = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act4_F14.asset", cfg =>
            {
                cfg.presetName = "Act4_F14 (The Great Reveal)";
                cfg.description = "Vast open-sky overgrown canyon awe beat with light fog (0.50 c/s @ 2m = 1.0 m/s).";
                cfg.fogSpreadSpeed = 0.50f;
                cfg.closedDoorDelaySeconds = 3.2f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyAct4PaletteToConfig(cfg, "day");
            });

            var act4Observatory15 = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act4_F15.asset", cfg =>
            {
                cfg.presetName = "Act4_F15 (Shattered Observatory)";
                cfg.description = "Fog drifting across vast 52m glass rotunda (0.58 c/s @ 2m = 1.16 m/s).";
                cfg.fogSpreadSpeed = 0.58f;
                cfg.closedDoorDelaySeconds = 3.0f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyAct4PaletteToConfig(cfg, "day");
            });

            var act4Scaffold16 = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act4_F16.asset", cfg =>
            {
                cfg.presetName = "Act4_F16 (Vertigo Scaffolding)";
                cfg.description = "Long 20m skybridge crossings over chasm with steady fog (0.68 c/s @ 2m = 1.36 m/s).";
                cfg.fogSpreadSpeed = 0.68f;
                cfg.closedDoorDelaySeconds = 2.8f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyAct4PaletteToConfig(cfg, "day");
            });

            var act4Turbine17 = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act4_F17.asset", cfg =>
            {
                cfg.presetName = "Act4_F17 (The Turbine Hall)";
                cfg.description = "Vast 84m turbine hall multi-vent fog (0.76 c/s @ 2m = 1.52 m/s).";
                cfg.fogSpreadSpeed = 0.76f;
                cfg.closedDoorDelaySeconds = 2.6f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyAct4PaletteToConfig(cfg, "industrial");
            });

            var act4OuterLobby18 = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act4_F18.asset", cfg =>
            {
                cfg.presetName = "Act4_F18 (The Outer Lobby)";
                cfg.description = "Receding false exit down colossal 92m golden colonnade (0.88 c/s @ 2m = 1.76 m/s).";
                cfg.fogSpreadSpeed = 0.88f;
                cfg.closedDoorDelaySeconds = 2.3f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyAct4PaletteToConfig(cfg, "golden");
            });

            var act4Climax19 = CreateOrUpdateAsset<FloorConfigSO>($"{SoDir}/FloorConfig_Act4_F19.asset", cfg =>
            {
                cfg.presetName = "Act4_F19 (False Ground Floor Climax)";
                cfg.description = "Vast dusk rooftop helipad crown (0.94 c/s @ 2m = 1.88 m/s) -> False 'G' Freefall!";
                cfg.fogSpreadSpeed = 0.94f;
                cfg.closedDoorDelaySeconds = 2.2f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyAct4PaletteToConfig(cfg, "dusk");
            });

            return new ConfigSet
            {
                lobby = lobby,
                act1Slow = slow,
                act1Floor4 = floor4,
                act2Med = act2Med,
                act2Dark = act2Dark,
                act2Fast = act2Fast,
                act3Fast10 = act3Fast10,
                act3Fast11 = act3Fast11,
                act3Spiral12 = act3Spiral12,
                act3Climax13 = act3Climax13,
                act4Reveal14 = act4Reveal14,
                act4Observatory15 = act4Observatory15,
                act4Scaffold16 = act4Scaffold16,
                act4Turbine17 = act4Turbine17,
                act4OuterLobby18 = act4OuterLobby18,
                act4Climax19 = act4Climax19,
                tenseChase = tense
            };
        }

        private static List<NarratorLineSO> CreateNarratorLines()
        {
            // Exact user-selected & custom-edited lines from Google Sheet 'Alt · Narrator' (Act 1 & Act 2)
            return new List<NarratorLineSO>
            {
                // Act 1
                CreateLine("NAR-L01", "lobby", NarratorTrigger.FloorStart, NarratorStage.Helpful,
                    "Evening! Welcome to the easiest paycheck of your life. Step in the box, press up, don't ask questions.", 0.8f, 5.0f),
                CreateLine("NAR-001", "floor_1", NarratorTrigger.FloorStart, NarratorStage.Helpful,
                    "Floor 1. Turn off the lights. Yes, literally just that. Try not to pull a muscle.", 0.6f, 4.6f),
                CreateLine("NAR-002", "floor_1", NarratorTrigger.FirstSwitch, NarratorStage.Helpful,
                    "Click. Look at you go — employee of the century already.", 0.3f, 3.6f),
                CreateLine("NAR-003", "floor_1", NarratorTrigger.LastSwitch, NarratorStage.Helpful,
                    "All six off. Gold star! Your flashlight turned itself on, how thoughtful. Now jog back.", 0.4f, 4.8f),
                CreateLine("NAR-004", "floor_2", NarratorTrigger.FloorStart, NarratorStage.Helpful,
                    "Floor 2. Bigger ring, eight switches. Same deal — turn them off and come right back.", 0.6f, 4.5f),
                CreateLine("NAR-005", "floor_2", NarratorTrigger.LastSwitch, NarratorStage.Helpful,
                    "All clear on Floor 2. Easy night, huh? Ride up to Floor 3.", 0.4f, 4.0f),
                CreateLine("NAR-006", "floor_3", NarratorTrigger.FloorStart, NarratorStage.FunnyWitty,
                    "Floor 3. Executive wing. Seven zones — try not to lose your bearings.", 0.6f, 4.4f),
                CreateLine("NAR-007", "floor_3", NarratorTrigger.LastSwitch, NarratorStage.FunnyWitty,
                    "Lights out! Go back to the elevator like usual buddy! ...wait, what is that?", 0.4f, 5.0f),
                CreateLine("NAR-008", "", NarratorTrigger.ElevatorLocked, NarratorStage.ReactiveTaunting,
                    "Ah, choosing another floor? You want a raise?", 0.1f, 3.5f),
                CreateLine("NAR-009", "", NarratorTrigger.ClosedDoorBlock, NarratorStage.ReactiveTaunting,
                    "SLAM! Haha! Did you really think thin plywood keeps the dark out? Adorable!", 0.2f, 4.4f),
                CreateLine("NAR-010", "", NarratorTrigger.PlayerInFog, NarratorStage.PersonalHostile,
                    "Deep breath! Tastes like unpaid overtime, doesn't it? Move!", 0.1f, 3.6f),
                CreateLine("NAR-011", "floor_4", NarratorTrigger.FloorStart, NarratorStage.FunnyWitty,
                    "Floor 4 — Records Room. Last normal floor on tonight's sheet. Wrap it up and we're practically done.", 0.6f, 4.8f),

                // Act 2 — The Uncanny Office
                CreateLine("NAR-A2-F5", "floor_5", NarratorTrigger.FloorStart, NarratorStage.FunnyWitty,
                    "Floor 5. Did the ceilings always feel this tall? Probably just tired eyes. Get flipping.", 0.6f, 4.8f),
                CreateLine("NAR-A2-02", "floor_6", NarratorTrigger.FloorStart, NarratorStage.ReactiveTaunting,
                    "Don't stare at the stains, it's rude. Someone forgot to clock out last Tuesday. Keep flipping switches!", 0.8f, 5.2f),
                CreateLine("NAR-A2-03", "", NarratorTrigger.MonsterSpotted, NarratorStage.PersonalHostile,
                    "Shhh! Hear that? The darker it gets, the hungrier it gets! Go on — flip another one for me!", 0.2f, 5.0f),
                CreateLine("NAR-A2-F7", "floor_7", NarratorTrigger.FloorStart, NarratorStage.ReactiveTaunting,
                    "Floor 7. Bit dim up here, isn't it? Don't mind the coat racks... if that's what they are.", 0.6f, 4.8f),
                CreateLine("NAR-A2-01", "", NarratorTrigger.SwitchMoved, NarratorStage.ReactiveTaunting,
                    "Uhh... that seemed a little TOO easy for you. Leaving the lobby switch for last? Clever! Let's move it over THERE instead.", 0.15f, 5.4f),
                CreateLine("NAR-A2-F8", "floor_8", NarratorTrigger.FloorStart, NarratorStage.ReactiveTaunting,
                    "Floor 8! Conference wing. Oh — do try not to look up. Gravity got a little creative.", 0.6f, 4.8f),
                CreateLine("NAR-A2-F9", "floor_9", NarratorTrigger.FloorStart, NarratorStage.PersonalHostile,
                    "Floor 9. Look how clean the hallway starts! Go on, walk a little deeper. Finish your shift and go home to the Lobby.", 0.6f, 5.2f),
                CreateLine("NAR-A2-LOBBY", "lobby_return", NarratorTrigger.FloorStart, NarratorStage.FunnyWitty,
                    "Back to the Lobby! You did it! Front doors are right down the hall — go on, clock out!", 0.7f, 4.8f),
                CreateLine("NAR-A2-BRICK", "lobby_return", NarratorTrigger.BrickWallReveal, NarratorStage.PersonalHostile,
                    "Oops — solid brick! Did you REALLY think the night shift was over? Get back in the elevator. We're just getting started!", 0.25f, 5.8f),
                CreateLine("NAR-END", "lobby_return", NarratorTrigger.ElevatorEscape, NarratorStage.PersonalHostile,
                    "Act 2 complete! Act 3 — The Realization — awaits upstairs.", 0.2f, 4.4f)
            };
        }

        private static NarratorLineSO CreateLine(string id, string floorId, NarratorTrigger trigger, NarratorStage stage, string text, float delay, float dur)
        {
            return CreateOrUpdateAsset<NarratorLineSO>($"{NarrSoDir}/{id}.asset", l =>
            {
                l.lineId = id;
                l.floorIdFilter = floorId;
                l.trigger = trigger;
                l.stage = stage;
                l.subtitleText = text;
                l.delaySeconds = delay;
                l.displayDuration = dur;
                l.playOncePerFloor = true;
            });
        }

        private static FloorDefinitionSO CreateOrUpdateFloorDef(string path, System.Action<FloorDefinitionSO> setup)
            => CreateOrUpdateAsset(path, setup);

        private static T CreateOrUpdateAsset<T>(string path, System.Action<T> setup) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(existing, path);
            }
            setup(existing);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static void ApplyAct4PaletteToConfig(FloorConfigSO cfg, string mood = "day")
        {
            ApplyPaletteToConfig(cfg);
            if (mood == "golden")
            {
                cfg.ambientLitSky = ArtPalette.AmbientAct4GoldSky;
                cfg.ambientLitEquator = ArtPalette.AmbientAct4GoldEquator;
                cfg.ambientLitGround = ArtPalette.AmbientAct4GoldGround;
                cfg.moonlightIntensity = 5.5f;
            }
            else if (mood == "dusk")
            {
                cfg.ambientLitSky = ArtPalette.AmbientAct4DuskSky;
                cfg.ambientLitEquator = ArtPalette.AmbientAct4DuskEquator;
                cfg.ambientLitGround = ArtPalette.AmbientAct4DuskGround;
                cfg.moonlightIntensity = 4.5f;
            }
            else if (mood == "industrial")
            {
                cfg.ambientLitSky = ArtPalette.AmbientAct4IndSky;
                cfg.ambientLitEquator = ArtPalette.AmbientAct4IndEquator;
                cfg.ambientLitGround = ArtPalette.AmbientAct4IndGround;
                cfg.moonlightIntensity = 5.0f;
            }
            else
            {
                cfg.ambientLitSky = ArtPalette.AmbientAct4LitSky;
                cfg.ambientLitEquator = ArtPalette.AmbientAct4LitEquator;
                cfg.ambientLitGround = ArtPalette.AmbientAct4LitGround;
                cfg.moonlightIntensity = 6.0f;
            }
            cfg.ambientDarkSky = ArtPalette.AmbientAct4DarkSky;
            cfg.ambientDarkEquator = ArtPalette.AmbientAct4DarkEquator;
            cfg.ambientDarkGround = ArtPalette.AmbientAct4DarkGround;
        }

        private static void ApplyPaletteToConfig(FloorConfigSO cfg)
        {
            cfg.ambientLitSky = ArtPalette.AmbientLitSky;
            cfg.ambientLitEquator = ArtPalette.AmbientLitEquator;
            cfg.ambientLitGround = ArtPalette.AmbientLitGround;
            cfg.ambientDarkSky = ArtPalette.AmbientDarkSky;
            cfg.ambientDarkEquator = ArtPalette.AmbientDarkEquator;
            cfg.ambientDarkGround = ArtPalette.AmbientDarkGround;
            cfg.fogBodyColor = ArtPalette.FogBody;
            cfg.fogEdgeColor = ArtPalette.FogEdge;
            cfg.moonlightIntensity = 6.2f;
            cfg.flashlightIntensity = 42f;
            cfg.flashlightRange = 24f;
            cfg.flashlightSpotAngle = 60f;
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scenePath)
                {
                    scenes[i].enabled = true;
                    EditorBuildSettings.scenes = scenes.ToArray();
                    return;
                }
            }
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureDirectories()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(SoDir);
            Directory.CreateDirectory(FloorSoDir);
            Directory.CreateDirectory(NarrSoDir);
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        }

        // =========================================================================
        // MATERIALS & GEOMETRY HELPERS (unchanged Art Bible fidelity)
        // =========================================================================
        private static void CreateMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

            // Act 1 — Clean, tidy Matte Liminal PBR (Tiles107 clean modern tile for Lobby & Floors 1-4; dirty Tiles141 moved to Act 2!)
            _matFloor = CreateOrUpdateMat($"{MatDir}/Mat_Floor.mat", urpLit, ArtPalette.FloorLinoleum, 0.09f, 0.0f,
                baseMap: _tex.PbrAct2DirtyTiles.Albedo != null ? _tex.PbrAct2DirtyTiles.Albedo : _tex.FloorTiles,
                normalMap: _tex.PbrAct2DirtyTiles.Normal, bumpScale: 0.26f, tiling: new Vector2(12f, 10f), matteDiffuse: true);

            _matCarpetLobby = CreateOrUpdateMat($"{MatDir}/Mat_CarpetLobby.mat", urpLit, ArtPalette.CarpetLobbySlate, 0.04f, 0.0f,
                baseMap: _tex.PbrAct1Carpet.Albedo, normalMap: _tex.PbrAct1Carpet.Normal, bumpScale: 0.55f, tiling: new Vector2(5f, 2f), matteDiffuse: true);

            _matWall = CreateOrUpdateMat($"{MatDir}/Mat_Wall.mat", urpLit, ArtPalette.WallSterileWhite, 0.05f, 0.0f,
                baseMap: _tex.PbrAct1Wall.Albedo != null ? _tex.PbrAct1Wall.Albedo : _tex.WallPlaster,
                normalMap: _tex.PbrAct1Wall.Normal, bumpScale: 0.32f, tiling: new Vector2(2.5f, 1.2f), matteDiffuse: true);

            _matWallAccentAero = CreateOrUpdateMat($"{MatDir}/Mat_WallAccentAero.mat", urpLit, ArtPalette.WallAccentAero, 0.14f, 0.0f, matteDiffuse: true);
            _matTrim = CreateOrUpdateMat($"{MatDir}/Mat_Trim.mat", urpLit, ArtPalette.WallTrimCharcoal, 0.10f, 0.0f, matteDiffuse: true);

            _matCeiling = CreateOrUpdateMat($"{MatDir}/Mat_Ceiling.mat", urpLit, ArtPalette.CeilingAcoustic, 0.04f, 0.0f,
                baseMap: _tex.PbrAct1Ceiling.Albedo != null ? _tex.PbrAct1Ceiling.Albedo : _tex.CeilingGrid,
                normalMap: _tex.PbrAct1Ceiling.Normal, bumpScale: 0.45f, tiling: new Vector2(10f, 8f), matteDiffuse: true);

            _matDoor = CreateOrUpdateMat($"{MatDir}/Mat_Door.mat", urpLit, ArtPalette.DoorWoodSlate, 0.14f, 0.0f,
                baseMap: _tex.PbrAct1DoorWood.Albedo, normalMap: _tex.PbrAct1DoorWood.Normal, bumpScale: 0.38f, tiling: new Vector2(1f, 1.6f), matteDiffuse: true);

            _matFrame = CreateOrUpdateMat($"{MatDir}/Mat_DoorFrame.mat", urpLit, ArtPalette.WallTrimCharcoal, 0.22f, 0.28f,
                baseMap: _tex.PbrAct2DarkMetal.Albedo, normalMap: _tex.PbrAct2DarkMetal.Normal, bumpScale: 0.28f);

            _matElevator = CreateOrUpdateMat($"{MatDir}/Mat_ElevatorMetal.mat", urpLit, ArtPalette.MetalBrushed, 0.46f, 0.72f,
                baseMap: _tex.PbrAct1Steel.Albedo, normalMap: _tex.PbrAct1Steel.Normal, bumpScale: 0.25f, tiling: new Vector2(1.5f, 1.5f));

            _matProp = CreateOrUpdateMat($"{MatDir}/Mat_Prop.mat", urpLit, ArtPalette.PropMutedSlate, 0.12f, 0.02f,
                baseMap: _tex.PbrAct1DoorWood.Albedo, normalMap: _tex.PbrAct1DoorWood.Normal, bumpScale: 0.22f, matteDiffuse: true);

            _matVent = CreateOrUpdateMat($"{MatDir}/Mat_VentWarning.mat", urpLit, Color.white, 0.16f, 0.08f, baseMap: _tex.HazardStripes, tiling: new Vector2(3.0f, 0.28f), matteDiffuse: true);
            _matFixture = CreateOrUpdateMat($"{MatDir}/Mat_FixtureEmissive.mat", urpLit, ArtPalette.LightOffice, 0.10f, 0.0f, enableEmission: true, matteDiffuse: true);
            _matEmissiveGeneric = CreateOrUpdateMat($"{MatDir}/Mat_EmissivePanel.mat", urpLit, ArtPalette.UiTextPrimary, 0.16f, 0.0f, enableEmission: true, matteDiffuse: true);

            // Act 2 — Uncanny Office CC0 PBR Materials (dirty weathered Tiles141 moved from Act 1 + damp Concrete033 + stained Plaster002!)
            _matFloorAct2 = CreateOrUpdateMat($"{MatDir}/Mat_Floor_Act2.mat", urpLit, ArtPalette.FloorUncannyConcrete, 0.08f, 0.0f,
                baseMap: _tex.PbrAct2Floor.Albedo, normalMap: _tex.PbrAct2Floor.Normal, bumpScale: 0.52f, tiling: new Vector2(10f, 8f), matteDiffuse: true);

            _matTilesDirtyAct2 = CreateOrUpdateMat($"{MatDir}/Mat_TilesDirty_Act2.mat", urpLit, ArtPalette.FloorUncannyConcrete, 0.10f, 0.0f,
                baseMap: _tex.PbrAct1Floor.Albedo, normalMap: _tex.PbrAct1Floor.Normal, bumpScale: 0.50f, tiling: new Vector2(12f, 10f), matteDiffuse: true);

            _matWallAct2 = CreateOrUpdateMat($"{MatDir}/Mat_Wall_Act2.mat", urpLit, ArtPalette.WallUncannyPlaster, 0.04f, 0.0f,
                baseMap: _tex.PbrAct2Wall.Albedo, normalMap: _tex.PbrAct2Wall.Normal, bumpScale: 0.46f, tiling: new Vector2(2.4f, 1.2f), matteDiffuse: true);

            _matCeilingAct2 = CreateOrUpdateMat($"{MatDir}/Mat_Ceiling_Act2.mat", urpLit, ArtPalette.CeilingUncanny, 0.04f, 0.0f,
                baseMap: _tex.PbrAct1Ceiling.Albedo, normalMap: _tex.PbrAct1Ceiling.Normal, bumpScale: 0.50f, tiling: new Vector2(10f, 8f), matteDiffuse: true);

            _matDoorAct2 = CreateOrUpdateMat($"{MatDir}/Mat_Door_Act2.mat", urpLit, ArtPalette.DoorUncannyDark, 0.10f, 0.0f,
                baseMap: _tex.PbrAct1DoorWood.Albedo, normalMap: _tex.PbrAct1DoorWood.Normal, bumpScale: 0.55f, tiling: new Vector2(1f, 1.6f), matteDiffuse: true);

            _matRustAct2 = CreateOrUpdateMat($"{MatDir}/Mat_Rust_Act2.mat", urpLit, ArtPalette.RustUncannyTint, 0.08f, 0.15f,
                baseMap: _tex.PbrAct2Rust.Albedo, normalMap: _tex.PbrAct2Rust.Normal, bumpScale: 0.60f, tiling: new Vector2(3f, 1f), matteDiffuse: true);

            _matDarkMetalAct2 = CreateOrUpdateMat($"{MatDir}/Mat_DarkMetal_Act2.mat", urpLit, ArtPalette.WallTrimCharcoal, 0.24f, 0.45f,
                baseMap: _tex.PbrAct2DarkMetal.Albedo, normalMap: _tex.PbrAct2DarkMetal.Normal, bumpScale: 0.42f);

            _matBrickWall = CreateOrUpdateMat($"{MatDir}/Mat_BrickWall.mat", urpLit, ArtPalette.BrickUncannyTint, 0.06f, 0.0f,
                baseMap: _tex.PbrBrickWall.Albedo, normalMap: _tex.PbrBrickWall.Normal, bumpScale: 0.68f, tiling: new Vector2(3.5f, 2.2f), matteDiffuse: true);

            _matBloodDecal = CreateOrUpdateMat($"{MatDir}/Mat_BloodStain.mat", urpLit, Color.white, 0.14f, 0.0f,
                transparent: true, baseMap: _tex.BloodStain, matteDiffuse: true, alphaClipCutoff: 0.18f);

            _matBloodPrintsDecal = CreateOrUpdateMat($"{MatDir}/Mat_BloodPrints.mat", urpLit, Color.white, 0.14f, 0.0f,
                transparent: true, baseMap: _tex.BloodPrints, tiling: new Vector2(1f, 3f), matteDiffuse: true, alphaClipCutoff: 0.22f);

            _matMonsterDark = CreateOrUpdateMat($"{MatDir}/Mat_MonsterDark.mat", urpLit, ArtPalette.MonsterDarkBody, 0.06f, 0.0f, matteDiffuse: true);
            _matMonsterEye = CreateOrUpdateMat($"{MatDir}/Mat_MonsterEye.mat", urpLit, ArtPalette.MonsterEyeGlow, 0.10f, 0.0f, enableEmission: true, matteDiffuse: true);
            _matMonsterEye.SetColor("_EmissionColor", ArtPalette.MonsterEyeGlow * 2.2f);
            _matWarmMug = CreateOrUpdateMat($"{MatDir}/Mat_WarmMug.mat", urpLit, ArtPalette.LightElevatorCabin, 0.22f, 0.0f, enableEmission: true, matteDiffuse: true);
            _matWarmMug.SetColor("_EmissionColor", ArtPalette.LightElevatorCabin * 0.22f);

            _matExitSignFace = CreateOrUpdateMat($"{MatDir}/Mat_ExitSignFace.mat", urpLit, Color.white, 0.18f, 0f, baseMap: _tex.ExitSign, enableEmission: true, emissionMap: _tex.ExitSign, matteDiffuse: true);
            _matExitSignFace.SetColor("_EmissionColor", ArtPalette.SignalSafeExitIdle);

            _matStairsLockedFace = CreateOrUpdateMat($"{MatDir}/Mat_StairsLockedFace.mat", urpLit, Color.white, 0.18f, 0f, baseMap: _tex.StairsLocked, enableEmission: true, emissionMap: _tex.StairsLocked, matteDiffuse: true);
            _matStairsLockedFace.SetColor("_EmissionColor", ArtPalette.SignalDanger * 1.35f);

            _matStairsOpenFace = CreateOrUpdateMat($"{MatDir}/Mat_StairsOpenFace.mat", urpLit, Color.white, 0.18f, 0f, baseMap: _tex.StairsOpen, enableEmission: true, emissionMap: _tex.StairsOpen, matteDiffuse: true);
            _matStairsOpenFace.SetColor("_EmissionColor", ArtPalette.SignalSafeExit * 1.85f);

            // Act 3 Brutalist Lockdown Materials (Concrete033 raw brutalist, weathered barricade timber, alpha-cutout chain-link!)
            _matBrutalistWall = CreateOrUpdateMat($"{MatDir}/Mat_BrutalistWall.mat", urpLit, ArtPalette.WallBrutalistConcrete, 0.06f, 0.0f,
                baseMap: _tex.PbrAct2Floor.Albedo, normalMap: _tex.PbrAct2Floor.Normal, bumpScale: 0.62f, tiling: new Vector2(3.0f, 1.5f), matteDiffuse: true);

            _matPlankWood = CreateOrUpdateMat($"{MatDir}/Mat_PlankWood.mat", urpLit, Color.white, 0.08f, 0.0f,
                baseMap: _tex.WoodPlanks, normalMap: _tex.PbrAct1DoorWood.Normal, bumpScale: 0.45f, tiling: new Vector2(1.5f, 1f), matteDiffuse: true);

            _matChainLink = CreateOrUpdateMat($"{MatDir}/Mat_ChainLink.mat", urpLit, Color.white, 0.35f, 0.15f,
                transparent: false, baseMap: _tex.ChainLink, tiling: new Vector2(6f, 6f), alphaClipCutoff: 0.30f);
            _matChainLink.SetFloat("_Cull", 0f); // Render chain-link diamond wire from BOTH sides!
            EditorUtility.SetDirty(_matChainLink);

            _matHotelSignFace = CreateOrUpdateMat($"{MatDir}/Mat_HotelSignFace.mat", urpLit, Color.white, 0.18f, 0f, baseMap: _tex.HotelSign, enableEmission: true, emissionMap: _tex.HotelSign, matteDiffuse: true);
            _matHotelSignFace.SetColor("_EmissionColor", ArtPalette.LightElevatorCabin * 1.45f);

            // Lighting-accurate architectural glass: NO self-emission AND NO fake ambient horizon gradient!
            // Still catches crisp specular highlights from actual ceiling spotlights & flashlight beams.
            _matGlass = CreateOrUpdateMat($"{MatDir}/Mat_GlassMoonlight.mat", urpLit, ArtPalette.GlassAeroTint, 0.78f, 0.06f, transparent: true, enableEmission: false, matteDiffuse: true);
            _matGlass.DisableKeyword("_EMISSION");
            _matGlass.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(_matGlass);

            Shader highlightShader = Shader.Find("AllOfTheLights/ThroughWallHighlight");
            _matHighlight = CreateOrUpdateCustomMat($"{MatDir}/Mat_ThroughWallHighlight.mat", highlightShader != null ? highlightShader : urpLit);
            _matHighlight.SetColor("_BaseColor", ArtPalette.SignalHighlight);

            Shader fogShader = Shader.Find("AllOfTheLights/VolumetricHorrorFog");
            _matFogCell = CreateOrUpdateCustomMat($"{MatDir}/Mat_HorrorFogCell.mat", fogShader != null ? fogShader : urpLit);
            _matFogCell.SetColor("_DarkCoreColor", ArtPalette.FogBody);
            _matFogCell.SetColor("_RimScatterColor", ArtPalette.FogEdge);
            _matFogCell.SetFloat("_DensityScale", 4.2f);
            _matFogCell.SetFloat("_NoiseScale", 0.95f);
            _matFogCell.SetFloat("_DriftSpeed", 0.24f);
            _matFogCell.SetFloat("_FlashlightScatter", 0.36f);
            _matFogCell.SetFloat("_PointLightScatter", 0.72f);
            // Stage A: URP's bundled 64x64 blue noise (already referenced by PC_RPAsset) for per-pixel ray jitter
            var blueNoise = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath("e3d24661c1e055f45a7560c033dbb837"));
            if (blueNoise != null) _matFogCell.SetTexture("_BlueNoiseTex", blueNoise);
            _matFogCell.SetFloat("_UseBlueNoise", blueNoise != null ? 1f : 0f);
            _matFogCell.SetFloat("_TargetStepLength", 0.20f);
            _matFogCell.SetFloat("_MinSteps", 12f);
            _matFogCell.SetFloat("_MaxSteps", 128f);
            _matFogCell.SetFloat("_TransmittanceCutoff", 0.01f);
            _matFogCell.SetFloat("_WallMaskSoftness", 1.0f);
            _matFogCell.renderQueue = -1;

            Shader legacyFogShader = Shader.Find("AllOfTheLights/VolumetricHorrorFogLegacy");
            if (legacyFogShader != null)
            {
                var legacyMat = CreateOrUpdateCustomMat($"{MatDir}/Mat_HorrorFogCell_Legacy.mat", legacyFogShader);
                legacyMat.SetColor("_DarkCoreColor", ArtPalette.FogBody);
                legacyMat.SetColor("_RimScatterColor", ArtPalette.FogEdge);
                legacyMat.SetFloat("_DensityScale", 4.2f);
                legacyMat.SetFloat("_NoiseScale", 0.95f);
                legacyMat.SetFloat("_DriftSpeed", 0.24f);
                legacyMat.SetFloat("_FlashlightScatter", 0.36f);
                legacyMat.SetFloat("_PointLightScatter", 0.72f);
                legacyMat.renderQueue = -1;
            }

            UseAct1Theme();
        }

        private static Material CreateOrUpdateMat(string path, Shader shader, Color baseColor, float smoothness, float metallic, bool transparent = false, bool enableEmission = false, Texture2D baseMap = null, Vector2? tiling = null, Texture2D emissionMap = null, bool matteDiffuse = false, Texture2D normalMap = null, float bumpScale = 0.4f, float alphaClipCutoff = 0f)
        {
            var mat = CreateOrUpdateCustomMat(path, shader);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_EnvironmentReflections", matteDiffuse ? 0f : 1f);
            if (matteDiffuse) mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            else mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            if (baseMap != null)
            {
                mat.SetTexture("_BaseMap", baseMap);
                if (tiling.HasValue) mat.SetTextureScale("_BaseMap", tiling.Value);
            }
            if (normalMap != null)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
                if (tiling.HasValue) mat.SetTextureScale("_BumpMap", tiling.Value);
            }
            else
            {
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
                mat.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            if (alphaClipCutoff > 0f)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", alphaClipCutoff);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetFloat("_SpecularHighlights", 0f);
                mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            else
            {
                mat.SetFloat("_AlphaClip", 0f);
                mat.DisableKeyword("_ALPHATEST_ON");
            }
            if (enableEmission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (emissionMap != null) mat.SetTexture("_EmissionMap", emissionMap);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateCustomMat(string path, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else if (mat.shader != shader) mat.shader = shader;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // CRITICAL PATCH: Structural boxes (collider == true) cast TwoSided shadows to prevent backface light leaks.
        // Pass castShadows = false only for translucent glass panes or decorative trims/fixtures/plaques.
        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true, bool? castShadows = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = mat;
            bool shouldCast = castShadows ?? collider;
            rend.shadowCastingMode = shouldCast ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            if (!collider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            return go;
        }

        private static void CreateWallSegment(string name, Transform parent, float start, float end, float fixedCoord, bool alongX, bool addAeroStripe = false, Material wallOverride = null)
        {
            float len = Mathf.Abs(end - start);
            if (len <= 0.01f) return;
            float mid = (start + end) * 0.5f;
            float h = _activeWallH;
            Material wallMat = wallOverride != null ? wallOverride : (_activeWallMat != null ? _activeWallMat : _matWall);
            Material accentMat = _activeAccentMat != null ? _activeAccentMat : _matWallAccentAero;

            // Art Bible Sec 5: Deterministic axis separation between alongX & alongZ walls/trims + 2mm end-cap trim inset eliminates ALL corner & end-cap Z-fighting!
            float wallT = alongX ? WallT : WallT - 0.004f;
            float trimLen = Mathf.Max(0.01f, len - 0.004f);

            Vector3 pos = alongX ? new Vector3(mid, h * 0.5f, fixedCoord) : new Vector3(fixedCoord, h * 0.5f, mid);
            Vector3 scale = alongX ? new Vector3(len, h, wallT) : new Vector3(wallT, h, len);
            CreateBox(name, parent, pos, scale, wallMat);

            float baseH = alongX ? 0.122f : 0.118f;
            float baseT = alongX ? WallT + 0.032f : WallT + 0.026f;
            Vector3 basePos = alongX ? new Vector3(mid, baseH * 0.5f, fixedCoord) : new Vector3(fixedCoord, baseH * 0.5f, mid);
            Vector3 baseScale = alongX ? new Vector3(trimLen, baseH, baseT) : new Vector3(baseT, baseH, trimLen);
            CreateBox($"{name}_Baseboard", parent, basePos, baseScale, _matTrim, collider: false);

            float crownH = alongX ? 0.082f : 0.078f;
            float crownT = alongX ? WallT + 0.032f : WallT + 0.026f;
            Vector3 crownPos = alongX ? new Vector3(mid, h - crownH * 0.5f, fixedCoord) : new Vector3(fixedCoord, h - crownH * 0.5f, mid);
            Vector3 crownScale = alongX ? new Vector3(trimLen, crownH, crownT) : new Vector3(crownT, crownH, trimLen);
            CreateBox($"{name}_Crown", parent, crownPos, crownScale, _matTrim, collider: false);

            if (addAeroStripe)
            {
                float stripeH = alongX ? 0.056f : 0.052f;
                float stripeT = alongX ? WallT + 0.024f : WallT + 0.018f;
                Vector3 stripePos = alongX ? new Vector3(mid, 1.12f, fixedCoord) : new Vector3(fixedCoord, 1.12f, mid);
                Vector3 stripeScale = alongX ? new Vector3(trimLen, stripeH, stripeT) : new Vector3(stripeT, stripeH, trimLen);
                CreateBox($"{name}_AeroStripe", parent, stripePos, stripeScale, accentMat, collider: false);
            }
        }

        private static void CreateInteriorGlassPartition(string name, Transform parent, Vector3 centerBase, float width, bool alongX)
        {
            float wallH = _activeWallH;
            Material wallMat = _activeWallMat != null ? _activeWallMat : _matWall;
            // Collinear overlap (+0.04m width, -0.004m depth) seals seam cracks inside flanking walls with ZERO Z-fighting!
            float bodyT = (alongX ? WallT : WallT - 0.004f) - 0.004f;
            float baseH = alongX ? 0.118f : 0.114f;
            float baseT = (alongX ? WallT + 0.032f : WallT + 0.026f) - 0.004f;
            float crownH = alongX ? 0.078f : 0.074f;
            float crownT = (alongX ? WallT + 0.032f : WallT + 0.026f) - 0.004f;
            float frameH = alongX ? 0.062f : 0.058f;
            float frameT = (alongX ? WallT + 0.024f : WallT + 0.018f) - 0.002f;
            float glassT = alongX ? 0.062f : 0.058f;
            float overlapW = width + 0.04f;
            float headH = Mathf.Max(0.30f, wallH - 2.42f);

            Vector3 sillScale = alongX ? new Vector3(overlapW, 0.92f, bodyT) : new Vector3(bodyT, 0.92f, overlapW);
            Vector3 glassScale = alongX ? new Vector3(width + 0.01f, 1.50f, glassT) : new Vector3(glassT, 1.50f, width + 0.01f);
            Vector3 headScale = alongX ? new Vector3(overlapW, headH, bodyT) : new Vector3(bodyT, headH, overlapW);
            Vector3 frameScale = alongX ? new Vector3(overlapW, frameH, frameT) : new Vector3(frameT, frameH, overlapW);
            Vector3 baseScale = alongX ? new Vector3(overlapW, baseH, baseT) : new Vector3(baseT, baseH, overlapW);
            Vector3 crownScale = alongX ? new Vector3(overlapW, crownH, crownT) : new Vector3(crownT, crownH, overlapW);

            CreateBox($"{name}_Sill", parent, centerBase + new Vector3(0f, 0.46f, 0f), sillScale, wallMat);
            CreateBox($"{name}_Baseboard", parent, centerBase + new Vector3(0f, baseH * 0.5f, 0f), baseScale, _matTrim, collider: false);
            CreateBox($"{name}_FrameBot", parent, centerBase + new Vector3(0f, 0.93f, 0f), frameScale, _matElevator, collider: false);
            // Translucent glass MUST NOT cast opaque shadows so light shines cleanly through panes!
            CreateBox($"{name}_Glass", parent, centerBase + new Vector3(0f, 1.67f, 0f), glassScale, _matGlass, collider: true, castShadows: false);
            CreateBox($"{name}_FrameTop", parent, centerBase + new Vector3(0f, 2.43f, 0f), frameScale, _matElevator, collider: false);
            CreateBox($"{name}_Header", parent, centerBase + new Vector3(0f, 2.42f + headH * 0.5f, 0f), headScale, wallMat);
            CreateBox($"{name}_Crown", parent, centerBase + new Vector3(0f, wallH - crownH * 0.5f, 0f), crownScale, _matTrim, collider: false);
        }

        private static void CreateWindowWall(string name, Transform envParent, Transform moonParent, Vector3 centerBase, float width, bool alongX, Vector3 inwardDir, List<Light> moonLights)
        {
            float wallH = _activeWallH;
            Material wallMat = _activeWallMat != null ? _activeWallMat : _matWall;
            // Collinear overlap (+0.04m width, -0.004m depth) seals seam cracks inside flanking walls with ZERO Z-fighting!
            float bodyT = (alongX ? WallT : WallT - 0.004f) - 0.004f;
            float baseH = alongX ? 0.118f : 0.114f;
            float baseT = (alongX ? WallT + 0.032f : WallT + 0.026f) - 0.004f;
            float crownH = alongX ? 0.078f : 0.074f;
            float crownT = (alongX ? WallT + 0.032f : WallT + 0.026f) - 0.004f;
            float frameH = alongX ? 0.062f : 0.058f;
            float frameT = (alongX ? WallT + 0.028f : WallT + 0.022f) - 0.002f;
            float overlapW = width + 0.04f;
            float headH = Mathf.Max(0.30f, wallH - 2.55f);

            Vector3 sillScale = alongX ? new Vector3(overlapW, 0.95f, bodyT) : new Vector3(bodyT, 0.95f, overlapW);
            Vector3 glassScale = alongX ? new Vector3(width + 0.01f, 1.6f, 0.08f) : new Vector3(0.08f, 1.6f, width + 0.01f);
            Vector3 headScale = alongX ? new Vector3(overlapW, headH, bodyT) : new Vector3(bodyT, headH, overlapW);
            Vector3 mullionScale = alongX ? new Vector3(0.07f, 1.62f, 0.14f) : new Vector3(0.14f, 1.62f, 0.07f);
            Vector3 baseScale = alongX ? new Vector3(overlapW, baseH, baseT) : new Vector3(baseT, baseH, overlapW);
            Vector3 crownScale = alongX ? new Vector3(overlapW, crownH, crownT) : new Vector3(crownT, crownH, overlapW);
            Vector3 frameScale = alongX ? new Vector3(overlapW, frameH, frameT) : new Vector3(frameT, frameH, overlapW);

            CreateBox($"{name}_Sill", envParent, centerBase + new Vector3(0f, 0.475f, 0f), sillScale, wallMat);
            CreateBox($"{name}_Baseboard", envParent, centerBase + new Vector3(0f, baseH * 0.5f, 0f), baseScale, _matTrim, collider: false);
            // Exterior glass pane MUST NOT cast opaque shadows so MoonSpot streams through the window opening!
            CreateBox($"{name}_Glass", envParent, centerBase + new Vector3(0f, 1.75f, 0f), glassScale, _matGlass, collider: true, castShadows: false);
            CreateBox($"{name}_Mullion", envParent, centerBase + new Vector3(0f, 1.75f, 0f), mullionScale, _matElevator, collider: false, castShadows: true);
            CreateBox($"{name}_FrameBot", envParent, centerBase + new Vector3(0f, 0.96f, 0f), frameScale, _matElevator, collider: false, castShadows: true);
            CreateBox($"{name}_FrameTop", envParent, centerBase + new Vector3(0f, 2.55f, 0f), frameScale, _matElevator, collider: false, castShadows: true);
            CreateBox($"{name}_Header", envParent, centerBase + new Vector3(0f, 2.55f + headH * 0.5f, 0f), headScale, wallMat);
            CreateBox($"{name}_Crown", envParent, centerBase + new Vector3(0f, wallH - crownH * 0.5f, 0f), crownScale, _matTrim, collider: false);

            var moonGo = new GameObject($"{name}_MoonSpot");
            moonGo.transform.SetParent(moonParent, false);
            moonGo.transform.position = centerBase + new Vector3(0f, 2.25f, 0f) - inwardDir * 0.65f;
            moonGo.transform.rotation = Quaternion.LookRotation((inwardDir + Vector3.down * 0.48f).normalized);
            var l = moonGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                l,
                ArtPalette.LightMoon,
                7.8f,
                10.5f,
                76f,
                42f,
                LightShadows.Soft,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
            // one moon for the whole building + night sky behind the glass
            AllOfTheLights.EditorTools.WindowMoonSync.Apply(l, centerBase + new Vector3(0f, 1.75f, 0f), width, inwardDir, envParent, name);
            moonLights.Add(l);
        }

        private static DoorController CreateDoor(string name, Transform parent, Vector3 doorwayPos, bool wallAlongX, float openAngle, float doorHeight = 2.27f)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = doorwayPos;
            root.transform.rotation = wallAlongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);

            float wallH = _activeWallH;
            Material wallMat = _activeWallMat != null ? _activeWallMat : _matWall;
            Material doorMat = _activeDoorMat != null ? _activeDoorMat : _matDoor;
            Material accentMat = _activeAccentMat != null ? _activeAccentMat : _matWallAccentAero;

            // CRITICAL PATCH: Header & Crown overlap flanking walls by 2cm per side (1.44f in 1.40f opening) while recessed 4mm in depth
            float headerT = wallAlongX ? WallT - 0.004f : WallT - 0.008f;
            float crownH = wallAlongX ? 0.078f : 0.074f;
            float crownT = wallAlongX ? WallT + 0.028f : WallT + 0.022f;
            float headerH = Mathf.Max(0.25f, wallH - doorHeight);
            CreateBox("Header", root.transform, new Vector3(0f, doorHeight + headerH * 0.5f, 0f), new Vector3(1.44f, headerH, headerT), wallMat);
            CreateBox("Crown", root.transform, new Vector3(0f, wallH - crownH * 0.5f, 0f), new Vector3(1.44f, crownH, crownT), _matTrim, collider: false);
            CreateBox("Frame_L", root.transform, new Vector3(-0.71f, (doorHeight + 0.05f) * 0.5f, 0f), new Vector3(0.10f, doorHeight + 0.05f, 0.31f), _matFrame);
            CreateBox("Frame_R", root.transform, new Vector3(0.71f, (doorHeight + 0.05f) * 0.5f, 0f), new Vector3(0.10f, doorHeight + 0.05f, 0.31f), _matFrame);
            CreateBox("Frame_Top", root.transform, new Vector3(0f, doorHeight + 0.03f, 0f), new Vector3(1.52f, 0.10f, 0.314f), _matFrame, collider: false, castShadows: true);

            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = new Vector3(-0.665f, 0f, 0f);

            // CRITICAL PATCH: Bottom extends -0.025m into FloorSlab so shadow bias never leaks light under a closed door!
            float leafH = doorHeight + 0.025f;
            CreateBox("DoorLeaf", hinge, new Vector3(0.6675f, leafH * 0.5f - 0.025f, 0f), new Vector3(1.335f, leafH, 0.08f), doorMat);
            CreateBox("Kickplate_F", hinge, new Vector3(0.6675f, 0.14f, 0.045f), new Vector3(1.24f, 0.22f, 0.008f), _matElevator, collider: false);
            CreateBox("Kickplate_B", hinge, new Vector3(0.6675f, 0.14f, -0.045f), new Vector3(1.24f, 0.22f, 0.008f), _matElevator, collider: false);
            CreateBox("Handle_F", hinge, new Vector3(1.16f, 1.02f, 0.072f), new Vector3(0.16f, 0.04f, 0.06f), _matElevator, collider: false);
            CreateBox("Handle_B", hinge, new Vector3(1.16f, 1.02f, -0.072f), new Vector3(0.16f, 0.04f, 0.06f), _matElevator, collider: false);
            CreateBox("Plaque_F", hinge, new Vector3(0.6675f, Mathf.Min(doorHeight - 0.55f, 1.65f), 0.046f), new Vector3(0.28f, 0.09f, 0.008f), accentMat, collider: false);
            CreateBox("Plaque_B", hinge, new Vector3(0.6675f, Mathf.Min(doorHeight - 0.55f, 1.65f), -0.046f), new Vector3(0.28f, 0.09f, 0.008f), accentMat, collider: false);

            var controller = root.AddComponent<DoorController>();
            controller.Configure(hinge, openAngle, false, new Vector3(0f, doorHeight * 0.5f, 0f), new Vector3(1.4f, doorHeight, 0.8f));
            return controller;
        }

        private static void BuildLockedExitStairs(Transform parent)
        {
            var root = new GameObject("LockedExitStairs");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(-14.0f, 0f, -3.1f);

            // Airtight steel frame wrapping the West wall + baseboard, with oversized locked slab (zero perimeter light cracks!)
            CreateBox("StairFrame_S", root.transform, new Vector3(0f, 1.16f, -0.71f), new Vector3(0.31f, 2.32f, 0.10f), _matFrame, collider: false, castShadows: true);
            CreateBox("StairFrame_N", root.transform, new Vector3(0f, 1.16f, 0.71f), new Vector3(0.31f, 2.32f, 0.10f), _matFrame, collider: false, castShadows: true);
            CreateBox("StairFrame_Top", root.transform, new Vector3(0f, 2.30f, 0f), new Vector3(0.314f, 0.10f, 1.52f), _matFrame, collider: false, castShadows: true);
            CreateBox("StairDoor", root.transform, new Vector3(-0.04f, 1.1275f, 0f), new Vector3(0.14f, 2.305f, 1.44f), _matFrame);
            CreateBox("PushBar", root.transform, new Vector3(0.06f, 1.02f, 0f), new Vector3(0.06f, 0.08f, 1.0f), _matElevator, collider: false);

            var plate = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plate.name = "LockedSignPlate";
            plate.transform.SetParent(root.transform, false);
            plate.transform.localPosition = new Vector3(0.045f, 1.78f, 0f);
            plate.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            plate.transform.localScale = new Vector3(0.84f, 0.22f, 1f);
            plate.GetComponent<Renderer>().sharedMaterial = _matStairsLockedFace;
            Object.DestroyImmediate(plate.GetComponent<Collider>());

            var locked = root.AddComponent<LockedDoorInteractable>();
            locked.Configure("Exit Stairs — Locked");
        }

        private static LightSwitch BuildZoneAndSwitch(string zoneName, Transform zonesParent, Transform switchesParent, Vector3[] lightPositions, Vector3 switchWorldPos, Quaternion switchRot, Color? lightColor = null, float intensity = 15.5f, bool flicker = false, float range = 9.2f, float hangWireToY = -1f)
        {
            var zoneGo = new GameObject($"Zone_{zoneName}");
            zoneGo.transform.SetParent(zonesParent, false);

            var lights = new List<Light>();
            var fixtures = new List<Renderer>();
            Color lCol = lightColor ?? ArtPalette.LightOffice;

            for (int i = 0; i < lightPositions.Length; i++)
            {
                CreateBox($"FixtureHousing_{i + 1}", zoneGo.transform, lightPositions[i] + new Vector3(0f, 0.05f, 0f), new Vector3(1.24f, 0.08f, 0.54f), _matTrim, collider: false);
                var fixGo = CreateBox($"Fixture_{i + 1}", zoneGo.transform, lightPositions[i], new Vector3(1.12f, 0.06f, 0.42f), _matFixture, collider: false);
                fixtures.Add(fixGo.GetComponent<Renderer>());

                // Optional hanging rigging wires so high open-sky / tall-hall fixtures read as suspended work lights
                if (hangWireToY > lightPositions[i].y + 0.15f)
                {
                    float wireLen = hangWireToY - (lightPositions[i].y + 0.07f);
                    float wireMidY = lightPositions[i].y + 0.07f + wireLen * 0.5f;
                    CreateBox($"FixtureWire_L_{i + 1}", zoneGo.transform, new Vector3(lightPositions[i].x - 0.4f, wireMidY, lightPositions[i].z), new Vector3(0.025f, wireLen, 0.025f), _matTrim, collider: false, castShadows: false);
                    CreateBox($"FixtureWire_R_{i + 1}", zoneGo.transform, new Vector3(lightPositions[i].x + 0.4f, wireMidY, lightPositions[i].z), new Vector3(0.025f, wireLen, 0.025f), _matTrim, collider: false, castShadows: false);
                }

                var lGo = new GameObject($"Light_{i + 1}");
                lGo.transform.SetParent(zoneGo.transform, false); // Unscaled parent! Avoids squishing Spot rotation under flat Fixture mesh.
                lGo.transform.localPosition = lightPositions[i] + new Vector3(0f, -0.10f, 0f);
                lGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var l = lGo.AddComponent<Light>();
                LightingStandards.ApplyZeroLeakSpot(
                    l,
                    lCol,
                    intensity,
                    range,
                    LightingStandards.CeilingSpotAngle,
                    LightingStandards.CeilingInnerSpotAngle,
                    LightShadows.Soft,
                    UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
                lights.Add(l);
            }

            var zone = zoneGo.AddComponent<LightZone>();
            zone.Configure(zoneName, lights, fixtures);
            if (flicker)
            {
                var fl = zoneGo.AddComponent<FlickeringLightZone>();
                fl.Configure(zone, lights);
            }

            var swGo = new GameObject($"Switch_{zoneName}");
            swGo.transform.SetParent(switchesParent, false);
            swGo.transform.position = switchWorldPos;
            swGo.transform.rotation = switchRot;

            // Uploaded Industrial Toggle Switch 3D model + crisp matte off-white PBR + top green pilot LED & curved lens
            var (leverPivot, lensRend, pilotLedRend) = BuildIndustrialSwitchVisual(swGo.transform);

            // Unscaled outward-facing shadowed Spot (Patch #1: never parent under scaled SwitchVisual!)
            var indLightGo = new GameObject("IndicatorGlow");
            indLightGo.transform.SetParent(swGo.transform, false);
            indLightGo.transform.localPosition = new Vector3(0f, 0.04f, 0.11f);
            indLightGo.transform.localRotation = Quaternion.Euler(10f, 0f, 0f); // Faces away from mounting wall (+Z)
            var indLight = indLightGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                indLight,
                ArtPalette.SwitchLedGreen,
                1.05f,
                1.55f,
                LightingStandards.SwitchIndicatorSpotAngle,
                LightingStandards.SwitchIndicatorInnerSpotAngle,
                LightShadows.Hard,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow,
                LightingStandards.IndicatorShadowBias,
                LightingStandards.IndicatorShadowNormalBias);

            var col = swGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0f, 0.01f);
            col.size = new Vector3(0.42f, 0.56f, 0.28f);

            var sw = swGo.AddComponent<LightSwitch>();
            sw.Configure(zone, leverPivot, lensRend, indLight, _switchAssets.toggleClip, pilotLedRend);
            return sw;
        }

        private static void PrepareHdVentAssets()
        {
            const string ventTexDir = "Assets/_Project/Textures/FogVent";
            const string ventObjPath = "Assets/_Project/Models/FogVent/WallVent_PoisonGrille.obj";
            if (!File.Exists(ventObjPath)) return;

            ConfigureElevTexture($"{ventTexDir}/WallVent_Albedo.png", isNormal: false, isLinear: false);
            ConfigureElevTexture($"{ventTexDir}/WallVent_MetallicSmoothness.png", isNormal: false, isLinear: true);
            ConfigureElevTexture($"{ventTexDir}/WallVent_Normal.png", isNormal: true, isLinear: true);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            _matWallVentGrille = CreateOrUpdatePackedMetalMat(
                $"{MatDir}/Mat_WallVentGrille.mat", urpLit,
                Color.white,
                LoadTex($"{ventTexDir}/WallVent_Albedo.png"),
                LoadTex($"{ventTexDir}/WallVent_MetallicSmoothness.png"),
                LoadTex($"{ventTexDir}/WallVent_Normal.png"),
                bumpScale: 0.72f, tiling: Vector2.one, metallicMul: 0.90f, smoothnessMul: 0.85f);

            _matVentDarkInterior = CreateOrUpdateMat(
                $"{MatDir}/Mat_VentDarkInterior.mat", urpLit,
                new Color(0.04f, 0.04f, 0.04f, 1f), smoothness: 0.12f, metallic: 0.0f, matteDiffuse: true);

            AssetDatabase.ImportAsset(ventObjPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(ventObjPath) as ModelImporter;
            if (importer != null)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                importer.isReadable = true;
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_WallVentGrille"), _matWallVentGrille);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_VentDarkInterior"), _matVentDarkInterior);
                importer.SaveAndReimport();
            }
            _hdVentModel = AssetDatabase.LoadAssetAtPath<GameObject>(ventObjPath);
        }

        private static FogVent BuildFogVent(string name, Transform parent, Vector3 pos, Quaternion rot, bool wideWarningSignage = false)
        {
            if (_hdVentModel == null) PrepareHdVentAssets();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            // Uploaded HD weathered rusted twin-louver wall vent (32cm x 32cm x 1.5cm -> scaled 3.25x = 1.04m x 1.04m x 0.05m flush!)
            if (_hdVentModel != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(_hdVentModel);
                inst.name = "Vent_HD_Grille";
                inst.transform.SetParent(go.transform, false);
                inst.transform.localPosition = new Vector3(0f, 0f, -0.042f); // Flush against solid wall behind!
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 3.25f;

                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off; // Wall behind already casts TwoSided shadows!
                    var sm = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < sm.Length; i++)
                    {
                        if (sm[i] == null) continue;
                        string mn = sm[i].name.Replace(" (Instance)", "").Trim();
                        if (mn == "Mat_WallVentGrille") { sm[i] = _matWallVentGrille; changed = true; }
                        else if (mn == "Mat_VentDarkInterior") { sm[i] = _matVentDarkInterior; changed = true; }
                    }
                    if (changed) r.sharedMaterials = sm;
                }
            }

            // Pure HD weathered poison wall vent ONLY (no extra hazard bars, side trims, or beacon boxes per user request!)
            var lGo = new GameObject("WarningLight");
            lGo.transform.SetParent(go.transform, false);
            lGo.transform.localPosition = new Vector3(0f, -0.35f, 0.35f);
            lGo.transform.localRotation = Quaternion.Euler(28f, 0f, 0f); // Aims outward & down into room, illuminating erupting smoke
            var l = lGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                l,
                ArtPalette.SignalDanger,
                6.2f,
                7.8f,
                LightingStandards.VentWarningSpotAngle,
                LightingStandards.VentWarningInnerSpotAngle,
                LightShadows.Hard,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);
            l.enabled = false;

            var vent = go.AddComponent<FogVent>();
            vent.Configure(l, null);
            return vent;
        }

        private static ExitSignController BuildExitSign(string name, Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            CreateBox("SignHousing", go.transform, Vector3.zero, new Vector3(0.92f, 0.28f, 0.12f), _matTrim, collider: false);
            CreateBox("MountRod_L", go.transform, new Vector3(-0.34f, 0.26f, 0f), new Vector3(0.03f, 0.30f, 0.03f), _matElevator, collider: false);
            CreateBox("MountRod_R", go.transform, new Vector3(0.34f, 0.26f, 0f), new Vector3(0.03f, 0.30f, 0.03f), _matElevator, collider: false);
            // Double-sided un-mirrored EXIT Quads so text NEVER reads backwards ("TIXE") from either direction!
            var faceFront = GameObject.CreatePrimitive(PrimitiveType.Quad);
            faceFront.name = "SignFace";
            faceFront.transform.SetParent(go.transform, false);
            faceFront.transform.localPosition = new Vector3(0f, 0f, -0.068f);
            faceFront.transform.localRotation = Quaternion.identity;
            faceFront.transform.localScale = new Vector3(0.84f, 0.22f, 1f);
            faceFront.GetComponent<Renderer>().sharedMaterial = _matExitSignFace;
            Object.DestroyImmediate(faceFront.GetComponent<Collider>());

            var faceBack = GameObject.CreatePrimitive(PrimitiveType.Quad);
            faceBack.name = "SignFace_Back";
            faceBack.transform.SetParent(go.transform, false);
            faceBack.transform.localPosition = new Vector3(0f, 0f, 0.068f);
            faceBack.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            faceBack.transform.localScale = new Vector3(0.84f, 0.22f, 1f);
            faceBack.GetComponent<Renderer>().sharedMaterial = _matExitSignFace;
            Object.DestroyImmediate(faceBack.GetComponent<Collider>());

            var lGo = new GameObject("ExitGlow");
            lGo.transform.SetParent(go.transform, false);
            lGo.transform.localPosition = new Vector3(0f, -0.22f, 0f);
            lGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // Downward Spot prevents emerald bleed across corridor walls
            var l = lGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                l,
                ArtPalette.SignalSafeExit,
                2.6f,
                4.6f,
                LightingStandards.ExitSignSpotAngle,
                LightingStandards.ExitSignInnerSpotAngle,
                LightShadows.Hard,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);
            l.enabled = false;

            var ctrl = go.AddComponent<ExitSignController>();
            ctrl.Configure(faceFront.GetComponent<Renderer>(), l, faceBack.GetComponent<Renderer>());
            return ctrl;
        }

        private static (PlayerController, PlayerInteractor, FlashlightController) BuildPlayer(Vector3 spawnPos, Quaternion spawnRot, FloorConfigSO preset)
        {
            var playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            playerGo.layer = 2; // Ignore Raycast
            playerGo.transform.position = spawnPos;
            playerGo.transform.rotation = spawnRot;

            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = preset.standHeight;
            cc.radius = 0.34f;
            cc.center = new Vector3(0f, preset.standHeight * 0.5f, 0f);
            cc.stepOffset = 0.25f;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, preset.standCameraY, 0f);

            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 72f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 380f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ArtPalette.CameraBackdropDark;

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();

            var flashGo = new GameObject("Flashlight");
            flashGo.transform.SetParent(playerGo.transform, false);
            var spot = flashGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                spot,
                ArtPalette.LightFlashlight,
                preset.flashlightIntensity,
                preset.flashlightRange,
                58f,
                24f,
                LightShadows.Soft,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh,
                LightingStandards.FlashlightShadowBias,
                LightingStandards.FlashlightShadowNormalBias,
                0.10f);
            spot.enabled = false;

            var flashlight = flashGo.AddComponent<FlashlightController>();
            flashlight.SetConfig(preset);
            var pc = playerGo.AddComponent<PlayerController>();
            pc.SetConfig(preset);
            var pi = playerGo.AddComponent<PlayerInteractor>();

            var soPc = new SerializedObject(pc);
            soPc.FindProperty("cameraPivot").objectReferenceValue = camGo.transform;
            soPc.FindProperty("config").objectReferenceValue = preset;
            soPc.ApplyModifiedPropertiesWithoutUndo();

            var soPi = new SerializedObject(pi);
            soPi.FindProperty("playerCamera").objectReferenceValue = cam;
            soPi.ApplyModifiedPropertiesWithoutUndo();

            var flashClip = LoadFlashlightClip();
            var soFc = new SerializedObject(flashlight);
            soFc.FindProperty("spotLight").objectReferenceValue = spot;
            soFc.FindProperty("followTarget").objectReferenceValue = camGo.transform;
            soFc.FindProperty("config").objectReferenceValue = preset;
            if (flashClip != null) soFc.FindProperty("toggleClip").objectReferenceValue = flashClip;
            soFc.ApplyModifiedPropertiesWithoutUndo();

            return (pc, pi, flashlight);
        }

        private static void BuildPostProcessingVolume()
        {
            var volGo = new GameObject("GlobalPostProcessVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;

            string profilePath = $"{SoDir}/GreyboxVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            if (!profile.TryGet<Tonemapping>(out var tone)) tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.38f);
            bloom.scatter.Override(0.62f);
            bloom.clamp.Override(6.5f);

            if (!profile.TryGet<Vignette>(out var vig)) vig = profile.Add<Vignette>(true);
            vig.color.Override(ArtPalette.AmbientDarkGround);
            vig.intensity.Override(0.24f);
            vig.smoothness.Override(0.45f);

            if (!profile.TryGet<ColorAdjustments>(out var ca)) ca = profile.Add<ColorAdjustments>(true);
            ca.contrast.Override(10f);
            ca.saturation.Override(-5f);

            if (!profile.TryGet<FilmGrain>(out var grain)) grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.14f);
            grain.response.Override(0.8f);

            EditorUtility.SetDirty(profile);
            vol.sharedProfile = profile;
        }
    }
}

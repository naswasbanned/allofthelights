using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AllOfTheLights.Editor
{
    public static class GreyboxCoreLoopBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Greybox_CoreLoop.unity";
        private const string MatDir = "Assets/_Project/Materials";
        private const string SoDir = "Assets/_Project/ScriptableObjects";
        private const float WallH = 3.2f;
        private const float WallT = 0.25f;

        private static ArtAssetGenerator.GeneratedTextures _tex;

        private static Material _matFloor;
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
        private static Material _matHighlight;
        private static Material _matFogCell;

        [MenuItem("All of the Lights/Build Greybox Core Loop Scene")]
        public static void BuildScene()
        {
            EnsureDirectories();
            _tex = ArtAssetGenerator.GenerateAll();
            var defaultPreset = CreateFloorConfigPresets();
            CreateMaterials();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Trilight Gradient Ambient per Docs/ART_BIBLE.md (never dead flat gray!)
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = defaultPreset.ambientLitSky;
            RenderSettings.ambientEquatorColor = defaultPreset.ambientLitEquator;
            RenderSettings.ambientGroundColor = defaultPreset.ambientLitGround;
            RenderSettings.fog = false;

            var envRoot = new GameObject("Environment").transform;
            var doorsRoot = new GameObject("Doors").transform;
            var zonesRoot = new GameObject("LightZones").transform;
            var switchesRoot = new GameObject("LightSwitches").transform;
            var ventsRoot = new GameObject("FogVents").transform;
            var signsRoot = new GameObject("ExitSigns").transform;
            var propsRoot = new GameObject("Props").transform;
            var moonRoot = new GameObject("Moonlight").transform;

            var allDoors = new List<DoorController>();
            var allSwitches = new List<LightSwitch>();
            var allVents = new List<FogVent>();
            var allExitSigns = new List<ExitSignController>();
            var allMoonLights = new List<Light>();

            // 1. Waxed Corporate Linoleum Floor & Acoustic Drop-Ceiling (X: -14..+14, Z: -10..+12)
            CreateBox("FloorSlab", envRoot, new Vector3(0f, -0.1f, 1f), new Vector3(28.5f, 0.2f, 22.5f), _matFloor);
            CreateBox("CeilingSlab", envRoot, new Vector3(0f, WallH + 0.1f, 1f), new Vector3(28.5f, 0.2f, 22.5f), _matCeiling);

            // 2. Outer Perimeter Walls (all with automatic baseboards & ceiling crown trim)
            CreateWallSegment("Wall_North_W", envRoot, -14f, -11.5f, 12f, true);
            CreateWindowWall("Window_North_BreakRoom", envRoot, moonRoot, new Vector3(-10f, 0f, 12f), 3.0f, true, Vector3.back, allMoonLights);
            CreateWallSegment("Wall_North_E", envRoot, -8.5f, 14f, 12f, true);

            CreateWallSegment("Wall_South_W", envRoot, -14f, -11.5f, -10f, true, addAeroStripe: true);
            CreateWindowWall("Window_South_Lobby", envRoot, moonRoot, new Vector3(-10f, 0f, -10f), 3.0f, true, Vector3.forward, allMoonLights);
            CreateWallSegment("Wall_South_Mid", envRoot, -8.5f, 0.5f, -10f, true, addAeroStripe: true);
            CreateWindowWall("Window_South_Reception", envRoot, moonRoot, new Vector3(2f, 0f, -10f), 3.0f, true, Vector3.forward, allMoonLights);
            CreateWallSegment("Wall_South_E", envRoot, 3.5f, 14f, -10f, true);

            CreateWallSegment("Wall_East", envRoot, -10f, 12f, 14f, false);

            CreateWallSegment("Wall_West_S", envRoot, -10f, -7.0f, -14f, false, addAeroStripe: true);
            CreateWallSegment("Wall_West_Mid", envRoot, -5.0f, -3.8f, -14f, false);
            CreateWallSegment("Wall_West_N", envRoot, -2.4f, 12f, -14f, false);
            CreateBox("Header_Elevator", envRoot, new Vector3(-14f, 2.8f, -6.0f), new Vector3(WallT, 0.8f, 2.0f), _matWall);
            CreateBox("Header_Stairs", envRoot, new Vector3(-14f, 2.75f, -3.1f), new Vector3(WallT, 0.9f, 1.4f), _matWall);

            // 3. Interior Partition Walls & Doors
            // Lobby North wall (Z = -2, X = -14..-6) with sleek Frutiger Aero aqua accent stripe
            CreateWallSegment("Wall_Lobby_North", envRoot, -14f, -6f, -2f, true, addAeroStripe: true);

            // Lobby East wall (X = -6, Z = -10..-2) — clean steel-trimmed open archway (-7.1..-4.9) to Spine Corridor
            CreateWallSegment("Wall_Lobby_East_S", envRoot, -10f, -7.1f, -6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_Lobby_East_N", envRoot, -4.9f, -2f, -6f, false, addAeroStripe: true);
            CreateBox("Header_LobbyArch", envRoot, new Vector3(-6f, 2.8f, -6.0f), new Vector3(WallT, 0.8f, 2.2f), _matWall);
            CreateBox("ArchTrim_S", envRoot, new Vector3(-6f, 1.2f, -7.08f), new Vector3(0.30f, 2.4f, 0.08f), _matElevator, collider: false);
            CreateBox("ArchTrim_N", envRoot, new Vector3(-6f, 1.2f, -4.92f), new Vector3(0.30f, 2.4f, 0.08f), _matElevator, collider: false);
            CreateBox("ArchTrim_Top", envRoot, new Vector3(-6f, 2.42f, -6.0f), new Vector3(0.30f, 0.08f, 2.24f), _matElevator, collider: false);

            // West Meeting Room / Break Room wall at X = -6 (Z = -2..+12)
            CreateWallSegment("Wall_SpineW_1", envRoot, -2f, 0.8f, -6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_SpineW_2", envRoot, 2.2f, 7.8f, -6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_SpineW_3", envRoot, 9.2f, 12f, -6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_Meeting_Break_Divider", envRoot, -14f, -6f, 5f, true);
            allDoors.Add(CreateDoor("Door_MeetingRoom", doorsRoot, new Vector3(-6f, 0f, 1.5f), false, -92f));
            allDoors.Add(CreateDoor("Door_BreakRoom", doorsRoot, new Vector3(-6f, 0f, 8.5f), false, -92f));

            // Spine East Wall at X = -2 (with Frutiger Aero frosted glass partition window into Reception!)
            CreateWallSegment("Wall_SpineE_S1", envRoot, -10f, -6.7f, -2f, false, addAeroStripe: true);
            CreateWallSegment("Wall_SpineE_S2A", envRoot, -5.3f, -4.0f, -2f, false, addAeroStripe: true);
            CreateInteriorGlassPartition("GlassPartition_Reception", envRoot, new Vector3(-2f, 0f, -2.75f), 2.5f, false);
            CreateWallSegment("Wall_SpineE_S2B", envRoot, -1.5f, -1f, -2f, false);
            allDoors.Add(CreateDoor("Door_Reception_W", doorsRoot, new Vector3(-2f, 0f, -6.0f), false, 92f));

            // North Spine East wall (Z = +3..+12)
            CreateWallSegment("Wall_SpineE_N1", envRoot, 3f, 6.8f, -2f, false, addAeroStripe: true);
            CreateWallSegment("Wall_SpineE_N2", envRoot, 8.2f, 12f, -2f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_NorthCubicles", doorsRoot, new Vector3(-2f, 0f, 7.5f), false, 92f));

            // South side of Cross Corridor (Z = -1, X = -2..+14)
            CreateWallSegment("Wall_CrossS_1", envRoot, -2f, 1.3f, -1f, true, addAeroStripe: true);
            CreateWallSegment("Wall_CrossS_2", envRoot, 2.7f, 9.3f, -1f, true, addAeroStripe: true);
            CreateWallSegment("Wall_CrossS_3", envRoot, 10.7f, 14f, -1f, true, addAeroStripe: true);
            CreateWallSegment("Wall_Reception_Archive_Divider", envRoot, -10f, -1f, 6f, false);
            allDoors.Add(CreateDoor("Door_Reception_N", doorsRoot, new Vector3(2.0f, 0f, -1f), true, 92f));
            allDoors.Add(CreateDoor("Door_Archive", doorsRoot, new Vector3(10.0f, 0f, -1f), true, 92f));

            // North side of Cross Corridor (Z = +3, X = -2..+14)
            CreateWallSegment("Wall_CrossN_1", envRoot, -2f, 1.3f, 3f, true, addAeroStripe: true);
            CreateWallSegment("Wall_CrossN_2", envRoot, 2.7f, 9.3f, 3f, true, addAeroStripe: true);
            CreateWallSegment("Wall_CrossN_3", envRoot, 10.7f, 14f, 3f, true, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_Cubicles_S", doorsRoot, new Vector3(2.0f, 0f, 3f), true, -92f));
            allDoors.Add(CreateDoor("Door_ServerRoom_S", doorsRoot, new Vector3(10.0f, 0f, 3f), true, -92f));

            // Divider between North Cubicles & NE Server Room (X = +6, Z = +3..+12)
            CreateWallSegment("Wall_Cubicle_Server_S", envRoot, 3f, 6.8f, 6f, false);
            CreateWallSegment("Wall_Cubicle_Server_N", envRoot, 8.2f, 12f, 6f, false);
            allDoors.Add(CreateDoor("Door_ServerRoom_W", doorsRoot, new Vector3(6f, 0f, 7.5f), false, 92f));

            // 4. Clean Low-Poly Corporate Furniture & Landmarks (Mirror's Edge / Portal / Frutiger Aero aesthetic)
            // Lobby glossy glass-top bench / planter accent
            CreateBox("Prop_LobbyBench_Base", propsRoot, new Vector3(-9.8f, 0.24f, -9.2f), new Vector3(2.6f, 0.48f, 0.65f), _matTrim);
            CreateBox("Prop_LobbyBench_Top", propsRoot, new Vector3(-9.8f, 0.50f, -9.2f), new Vector3(2.7f, 0.05f, 0.72f), _matWallAccentAero, collider: false);

            // Meeting room table + glass center inlay
            CreateBox("Prop_MeetingTable", propsRoot, new Vector3(-10f, 0.42f, 1.5f), new Vector3(3.6f, 0.84f, 1.4f), _matProp);
            CreateBox("Prop_MeetingTable_Glass", propsRoot, new Vector3(-10f, 0.855f, 1.5f), new Vector3(3.2f, 0.02f, 1.0f), _matGlass, collider: false);

            // Reception sleek corporate desk with aqua glass sneeze guard
            CreateBox("Prop_ReceptionDesk", propsRoot, new Vector3(2.2f, 0.52f, -5.5f), new Vector3(2.8f, 1.04f, 1.1f), _matWall);
            CreateBox("Prop_ReceptionDesk_Trim", propsRoot, new Vector3(2.2f, 1.06f, -5.5f), new Vector3(2.86f, 0.05f, 1.16f), _matTrim, collider: false);
            CreateBox("Prop_ReceptionDesk_Glass", propsRoot, new Vector3(2.2f, 1.28f, -5.0f), new Vector3(2.6f, 0.40f, 0.05f), _matGlass, collider: false);

            // Break room counter + glowing aqua water cooler
            CreateBox("Prop_BreakCounter", propsRoot, new Vector3(-10f, 0.48f, 11.2f), new Vector3(4.2f, 0.96f, 0.9f), _matProp);
            CreateBox("Prop_WaterCooler_Base", propsRoot, new Vector3(-7.2f, 0.50f, 11.2f), new Vector3(0.45f, 1.0f, 0.45f), _matWall);
            CreateBox("Prop_WaterCooler_Jug", propsRoot, new Vector3(-7.2f, 1.24f, 11.2f), new Vector3(0.32f, 0.46f, 0.32f), _matGlass, collider: false);

            // Cubicle sleek divider with frosted top glass
            CreateBox("Prop_CubicleDivider_A", propsRoot, new Vector3(1.8f, 0.65f, 7.5f), new Vector3(3.0f, 1.30f, 0.14f), _matProp);
            CreateBox("Prop_CubicleDivider_Glass", propsRoot, new Vector3(1.8f, 1.48f, 7.5f), new Vector3(2.96f, 0.36f, 0.05f), _matGlass, collider: false);

            // Server racks with status accent bars
            CreateBox("Prop_ServerRack_1", propsRoot, new Vector3(8.5f, 1.15f, 9.2f), new Vector3(1.1f, 2.3f, 2.2f), _matTrim);
            CreateBox("Prop_ServerRack_2", propsRoot, new Vector3(11.4f, 1.15f, 9.2f), new Vector3(1.1f, 2.3f, 2.2f), _matTrim);
            CreateBox("Prop_ServerRack_Trim1", propsRoot, new Vector3(8.5f, 2.15f, 8.08f), new Vector3(0.9f, 0.06f, 0.04f), _matWallAccentAero, collider: false);
            CreateBox("Prop_ServerRack_Trim2", propsRoot, new Vector3(11.4f, 2.15f, 8.08f), new Vector3(0.9f, 0.06f, 0.04f), _matWallAccentAero, collider: false);

            // Archive shelves + Low Overhead Duct (bottom at Y=1.42m: stand 1.8m blocked, crouch 1.05m fits under!)
            CreateBox("Prop_ArchiveShelf_W", propsRoot, new Vector3(7.6f, 1.15f, -5.8f), new Vector3(1.0f, 2.3f, 3.8f), _matProp);
            CreateBox("Prop_ArchiveLowDuct_Body", propsRoot, new Vector3(10.8f, 2.30f, -5.2f), new Vector3(5.2f, 1.68f, 0.9f), _matElevator);
            CreateBox("Prop_ArchiveLowDuct_Hazard", propsRoot, new Vector3(10.8f, 1.48f, -5.2f), new Vector3(5.24f, 0.10f, 0.94f), _matVent, collider: false);

            // 5. Elevator Cabin (West of Lobby) & Locked Exit Stairs right beside it
            ElevatorController elevator = BuildElevator(envRoot, defaultPreset);
            BuildLockedExitStairs(envRoot);

            // 6. Six Light Zones + Six One-Way Switches (NONE inside Elevator Lobby!)
            allSwitches.Add(BuildZoneAndSwitch("Reception", zonesRoot, switchesRoot,
                new[] { new Vector3(0.5f, 3.08f, -5.5f), new Vector3(3.8f, 3.08f, -5.5f) },
                new Vector3(5.82f, 1.45f, -7.2f), Quaternion.Euler(0f, -90f, 0f)));

            allSwitches.Add(BuildZoneAndSwitch("Meeting Room", zonesRoot, switchesRoot,
                new[] { new Vector3(-11.2f, 3.08f, 1.5f), new Vector3(-8.4f, 3.08f, 1.5f) },
                new Vector3(-13.82f, 1.45f, 1.5f), Quaternion.Euler(0f, 90f, 0f)));

            allSwitches.Add(BuildZoneAndSwitch("Main Corridors", zonesRoot, switchesRoot,
                new[]
                {
                    new Vector3(-10.0f, 3.08f, -6.0f),
                    new Vector3(-4.0f, 3.08f, -5.5f),
                    new Vector3(-4.0f, 3.08f, 1.0f),
                    new Vector3(-4.0f, 3.08f, 7.8f),
                    new Vector3(2.0f, 3.08f, 1.0f),
                    new Vector3(9.5f, 3.08f, 1.0f),
                    new Vector3(2.0f, 3.08f, 7.5f)
                },
                new Vector3(5.2f, 1.45f, 2.82f), Quaternion.Euler(0f, 180f, 0f)));

            allSwitches.Add(BuildZoneAndSwitch("Archive Room", zonesRoot, switchesRoot,
                new[] { new Vector3(9.0f, 3.08f, -3.5f), new Vector3(11.5f, 3.08f, -7.8f) },
                new Vector3(13.82f, 1.45f, -7.8f), Quaternion.Euler(0f, -90f, 0f)));

            allSwitches.Add(BuildZoneAndSwitch("Break Room", zonesRoot, switchesRoot,
                new[] { new Vector3(-11.2f, 3.08f, 8.5f), new Vector3(-8.4f, 3.08f, 8.5f) },
                new Vector3(-13.82f, 1.45f, 9.5f), Quaternion.Euler(0f, 90f, 0f)));

            allSwitches.Add(BuildZoneAndSwitch("Server Room", zonesRoot, switchesRoot,
                new[] { new Vector3(8.5f, 3.08f, 5.6f), new Vector3(11.5f, 3.08f, 7.8f) },
                new Vector3(13.82f, 1.45f, 9.6f), Quaternion.Euler(0f, -90f, 0f)));

            // 7. Hijacked Ventilation Shafts (Industrial vents with louvers, hazard stripes & smoke plume)
            allVents.Add(BuildFogVent("FogVent_EastCorridor", ventsRoot, new Vector3(13.84f, 2.25f, 1.0f), Quaternion.Euler(0f, -90f, 0f)));
            allVents.Add(BuildFogVent("FogVent_NorthSpine", ventsRoot, new Vector3(-4.0f, 2.25f, 11.84f), Quaternion.Euler(0f, 180f, 0f)));

            // 8. Crisp Diegetic Overhead EXIT Signs (oriented head-on along player sprint sightlines!)
            allExitSigns.Add(BuildExitSign("ExitSign_EastHall", signsRoot, new Vector3(6.0f, 2.80f, 1.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_CrossEntry", signsRoot, new Vector3(-2.0f, 2.80f, 1.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_SpineJunction", signsRoot, new Vector3(-4.0f, 2.80f, -1.5f), Quaternion.identity));
            allExitSigns.Add(BuildExitSign("ExitSign_LobbyArch", signsRoot, new Vector3(-6.0f, 2.66f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            // 9. Player FPS Rig (with realistic Flashlight Cookie!)
            var (player, interactor, flashlight) = BuildPlayer(new Vector3(-12.2f, 0.05f, -6.0f), Quaternion.Euler(0f, 90f, 0f), defaultPreset);

            // 10. URP Global Volume (ACES, Bloom, Vignette, Color Adjustments, subtle Film Grain 0.14)
            BuildPostProcessingVolume();

            // 11. Core Systems: FogFloodFillSystem, GameLoopManager, CoreLoopHUD
            var systemsGo = new GameObject("CoreLoopSystems");

            var fogSystem = systemsGo.AddComponent<FogFloodFillSystem>();
            fogSystem.Configure(
                new Vector3(-18f, 0f, -11f),
                33,
                24,
                1.0f,
                WallH,
                defaultPreset,
                _matFogCell,
                player.transform,
                elevator,
                allVents,
                allDoors);

            var loopManager = systemsGo.AddComponent<GameLoopManager>();
            loopManager.Configure(
                defaultPreset,
                player,
                interactor,
                flashlight,
                fogSystem,
                elevator,
                allSwitches,
                allExitSigns,
                allMoonLights);

            systemsGo.AddComponent<CoreLoopHUD>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[GreyboxCoreLoopBuilder] Phase 2 Look-Dev scene built at {ScenePath}.");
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
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        }

        private static FloorConfigSO CreateFloorConfigPresets()
        {
            CreateOrUpdatePreset($"{SoDir}/FloorConfig_Act1_Slow.asset", cfg =>
            {
                cfg.presetName = "Act1_Slow (Floor 1-2)";
                cfg.description = "Very slow fog wave to evoke 'what is that? nevermind' during early routine shift.";
                cfg.fogSpreadSpeed = 0.65f;
                cfg.closedDoorDelaySeconds = 3.0f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
            });

            var floor3 = CreateOrUpdatePreset($"{SoDir}/FloorConfig_Act1_Floor3.asset", cfg =>
            {
                cfg.presetName = "Act1_Floor3 (Default)";
                cfg.description = "Noticeably faster fog wave — the moment the guard realizes something is genuinely wrong.";
                cfg.fogSpreadSpeed = 2.1f;
                cfg.closedDoorDelaySeconds = 2.5f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
            });

            CreateOrUpdatePreset($"{SoDir}/FloorConfig_Tense_Chase.asset", cfg =>
            {
                cfg.presetName = "Tense_Chase (Secret Floor)";
                cfg.description = "Relentless flood-fill fog wave requiring smart route planning and closing doors behind you.";
                cfg.fogSpreadSpeed = 3.2f;
                cfg.closedDoorDelaySeconds = 2.2f;
                cfg.fogDrainSecondsToDeath = 4.0f;
                ApplyPaletteToConfig(cfg);
            });

            return floor3;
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

        private static FloorConfigSO CreateOrUpdatePreset(string path, System.Action<FloorConfigSO> setup)
        {
            var existing = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(path);
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<FloorConfigSO>();
                AssetDatabase.CreateAsset(existing, path);
            }
            setup(existing);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static void CreateMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

            // Waxed corporate linoleum with satin sheen catching light reflections
            _matFloor = CreateOrUpdateMat($"{MatDir}/Mat_Floor.mat", urpLit, Color.white, 0.58f, 0.04f, baseMap: _tex.FloorTiles, tiling: new Vector2(11f, 9f));
            // Crisp Mirror's Edge / Portal sterile off-white architectural walls
            _matWall = CreateOrUpdateMat($"{MatDir}/Mat_Wall.mat", urpLit, Color.white, 0.14f, 0f, baseMap: _tex.WallPlaster, tiling: new Vector2(2f, 1f));
            // Frutiger Aero glossy aqua-cerulean architectural stripe
            _matWallAccentAero = CreateOrUpdateMat($"{MatDir}/Mat_WallAccentAero.mat", urpLit, ArtPalette.WallAccentAero, 0.72f, 0.12f);
            _matTrim = CreateOrUpdateMat($"{MatDir}/Mat_Trim.mat", urpLit, ArtPalette.WallTrimCharcoal, 0.28f, 0.15f);
            _matCeiling = CreateOrUpdateMat($"{MatDir}/Mat_Ceiling.mat", urpLit, Color.white, 0.08f, 0f, baseMap: _tex.CeilingGrid, tiling: new Vector2(10f, 8f));
            _matDoor = CreateOrUpdateMat($"{MatDir}/Mat_Door.mat", urpLit, ArtPalette.DoorWoodSlate, 0.28f, 0f);
            _matFrame = CreateOrUpdateMat($"{MatDir}/Mat_DoorFrame.mat", urpLit, ArtPalette.WallTrimCharcoal, 0.36f, 0.42f);
            _matElevator = CreateOrUpdateMat($"{MatDir}/Mat_ElevatorMetal.mat", urpLit, ArtPalette.MetalBrushed, 0.62f, 0.78f);
            _matProp = CreateOrUpdateMat($"{MatDir}/Mat_Prop.mat", urpLit, ArtPalette.PropMutedSlate, 0.26f, 0.12f);

            // Crisp diagonal yellow-black hazard stripes for FogVent collars & low ducts
            _matVent = CreateOrUpdateMat($"{MatDir}/Mat_VentWarning.mat", urpLit, Color.white, 0.32f, 0.2f, baseMap: _tex.HazardStripes, tiling: new Vector2(4f, 1f));

            _matFixture = CreateOrUpdateMat($"{MatDir}/Mat_FixtureEmissive.mat", urpLit, ArtPalette.LightOffice, 0.15f, 0f, enableEmission: true);
            _matEmissiveGeneric = CreateOrUpdateMat($"{MatDir}/Mat_EmissivePanel.mat", urpLit, ArtPalette.UiTextPrimary, 0.22f, 0f, enableEmission: true);

            // Diegetic EXIT Sign & LOCKED Stairs Plates with emissive text maps
            _matExitSignFace = CreateOrUpdateMat($"{MatDir}/Mat_ExitSignFace.mat", urpLit, Color.white, 0.35f, 0f, baseMap: _tex.ExitSign, enableEmission: true, emissionMap: _tex.ExitSign);
            _matExitSignFace.SetColor("_EmissionColor", ArtPalette.SignalSafeExitIdle);

            _matStairsLockedFace = CreateOrUpdateMat($"{MatDir}/Mat_StairsLockedFace.mat", urpLit, Color.white, 0.30f, 0f, baseMap: _tex.StairsLocked, enableEmission: true, emissionMap: _tex.StairsLocked);
            _matStairsLockedFace.SetColor("_EmissionColor", ArtPalette.SignalDanger * 1.35f);

            // Frutiger Aero translucent aqua glass for exterior moonlight windows & interior partitions
            _matGlass = CreateOrUpdateMat($"{MatDir}/Mat_GlassMoonlight.mat", urpLit, ArtPalette.GlassAeroTint, 0.90f, 0.12f, transparent: true, enableEmission: true);
            _matGlass.SetColor("_EmissionColor", ArtPalette.GlassAeroEmission);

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
        }

        private static Material CreateOrUpdateMat(
            string path,
            Shader shader,
            Color baseColor,
            float smoothness,
            float metallic,
            bool transparent = false,
            bool enableEmission = false,
            Texture2D baseMap = null,
            Vector2? tiling = null,
            Texture2D emissionMap = null)
        {
            var mat = CreateOrUpdateCustomMat(path, shader);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);

            if (baseMap != null)
            {
                mat.SetTexture("_BaseMap", baseMap);
                if (tiling.HasValue)
                    mat.SetTextureScale("_BaseMap", tiling.Value);
            }

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }

            if (enableEmission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (emissionMap != null)
                    mat.SetTexture("_EmissionMap", emissionMap);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateCustomMat(string path, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider)
                Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void CreateWallSegment(string name, Transform parent, float start, float end, float fixedCoord, bool alongX, bool addAeroStripe = false)
        {
            float len = Mathf.Abs(end - start);
            if (len <= 0.01f) return;
            float mid = (start + end) * 0.5f;

            Vector3 pos = alongX ? new Vector3(mid, WallH * 0.5f, fixedCoord) : new Vector3(fixedCoord, WallH * 0.5f, mid);
            Vector3 scale = alongX ? new Vector3(len, WallH, WallT) : new Vector3(WallT, WallH, len);
            CreateBox(name, parent, pos, scale, _matWall);

            // Architectural Baseboard (0.12m) & Ceiling Crown Trim (0.08m) — satisfies No Bare Planes rule!
            Vector3 basePos = alongX ? new Vector3(mid, 0.06f, fixedCoord) : new Vector3(fixedCoord, 0.06f, mid);
            Vector3 baseScale = alongX ? new Vector3(len, 0.12f, WallT + 0.03f) : new Vector3(WallT + 0.03f, 0.12f, len);
            CreateBox($"{name}_Baseboard", parent, basePos, baseScale, _matTrim, collider: false);

            Vector3 crownPos = alongX ? new Vector3(mid, WallH - 0.04f, fixedCoord) : new Vector3(fixedCoord, WallH - 0.04f, mid);
            Vector3 crownScale = alongX ? new Vector3(len, 0.08f, WallT + 0.03f) : new Vector3(WallT + 0.03f, 0.08f, len);
            CreateBox($"{name}_Crown", parent, crownPos, crownScale, _matTrim, collider: false);

            // Subtle Frutiger Aero x Mirror's Edge glossy aqua architectural stripe along main corridors/lobby
            if (addAeroStripe)
            {
                Vector3 stripePos = alongX ? new Vector3(mid, 1.12f, fixedCoord) : new Vector3(fixedCoord, 1.12f, mid);
                Vector3 stripeScale = alongX ? new Vector3(len, 0.055f, WallT + 0.022f) : new Vector3(WallT + 0.022f, 0.055f, len);
                CreateBox($"{name}_AeroStripe", parent, stripePos, stripeScale, _matWallAccentAero, collider: false);
            }
        }

        private static void CreateInteriorGlassPartition(string name, Transform parent, Vector3 centerBase, float width, bool alongX)
        {
            Vector3 sillScale = alongX ? new Vector3(width, 0.92f, WallT) : new Vector3(WallT, 0.92f, width);
            Vector3 glassScale = alongX ? new Vector3(width, 1.50f, 0.06f) : new Vector3(0.06f, 1.50f, width);
            Vector3 headScale = alongX ? new Vector3(width, 0.78f, WallT) : new Vector3(WallT, 0.78f, width);
            Vector3 frameScale = alongX ? new Vector3(width, 0.06f, WallT + 0.02f) : new Vector3(WallT + 0.02f, 0.06f, width);

            CreateBox($"{name}_Sill", parent, centerBase + new Vector3(0f, 0.46f, 0f), sillScale, _matWall);
            CreateBox($"{name}_Baseboard", parent, centerBase + new Vector3(0f, 0.06f, 0f), alongX ? new Vector3(width, 0.12f, WallT + 0.03f) : new Vector3(WallT + 0.03f, 0.12f, width), _matTrim, collider: false);
            CreateBox($"{name}_FrameBot", parent, centerBase + new Vector3(0f, 0.93f, 0f), frameScale, _matElevator, collider: false);
            CreateBox($"{name}_Glass", parent, centerBase + new Vector3(0f, 1.67f, 0f), glassScale, _matGlass);
            CreateBox($"{name}_FrameTop", parent, centerBase + new Vector3(0f, 2.43f, 0f), frameScale, _matElevator, collider: false);
            CreateBox($"{name}_Header", parent, centerBase + new Vector3(0f, 2.81f, 0f), headScale, _matWall);
        }

        private static void CreateWindowWall(string name, Transform envParent, Transform moonParent, Vector3 centerBase, float width, bool alongX, Vector3 inwardDir, List<Light> moonLights)
        {
            Vector3 sillScale = alongX ? new Vector3(width, 0.95f, WallT) : new Vector3(WallT, 0.95f, width);
            Vector3 glassScale = alongX ? new Vector3(width, 1.6f, 0.08f) : new Vector3(0.08f, 1.6f, width);
            Vector3 headScale = alongX ? new Vector3(width, 0.65f, WallT) : new Vector3(WallT, 0.65f, width);
            Vector3 mullionScale = alongX ? new Vector3(0.07f, 1.62f, 0.14f) : new Vector3(0.14f, 1.62f, 0.07f);

            CreateBox($"{name}_Sill", envParent, centerBase + new Vector3(0f, 0.475f, 0f), sillScale, _matWall);
            CreateBox($"{name}_Baseboard", envParent, centerBase + new Vector3(0f, 0.06f, 0f), alongX ? new Vector3(width, 0.12f, WallT + 0.03f) : new Vector3(WallT + 0.03f, 0.12f, width), _matTrim, collider: false);
            CreateBox($"{name}_Glass", envParent, centerBase + new Vector3(0f, 1.75f, 0f), glassScale, _matGlass);
            CreateBox($"{name}_Mullion", envParent, centerBase + new Vector3(0f, 1.75f, 0f), mullionScale, _matElevator, collider: false);
            CreateBox($"{name}_FrameBot", envParent, centerBase + new Vector3(0f, 0.96f, 0f), alongX ? new Vector3(width, 0.06f, WallT + 0.03f) : new Vector3(WallT + 0.03f, 0.06f, width), _matElevator, collider: false);
            CreateBox($"{name}_Header", envParent, centerBase + new Vector3(0f, 2.875f, 0f), headScale, _matWall);

            var moonGo = new GameObject($"{name}_MoonSpot");
            moonGo.transform.SetParent(moonParent, false);
            moonGo.transform.position = centerBase + new Vector3(0f, 2.25f, 0f) - inwardDir * 0.6f;
            moonGo.transform.rotation = Quaternion.LookRotation((inwardDir + Vector3.down * 0.48f).normalized);
            var l = moonGo.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = ArtPalette.LightMoon;
            l.intensity = 6.2f;
            l.range = 12f;
            l.spotAngle = 82f;
            l.shadows = LightShadows.None;
            moonLights.Add(l);
        }

        private static DoorController CreateDoor(string name, Transform parent, Vector3 doorwayPos, bool wallAlongX, float openAngle)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = doorwayPos;
            root.transform.rotation = wallAlongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);

            CreateBox("Header", root.transform, new Vector3(0f, 2.75f, 0f), new Vector3(1.42f, 0.9f, WallT), _matWall);
            CreateBox("Crown", root.transform, new Vector3(0f, WallH - 0.04f, 0f), new Vector3(1.42f, 0.08f, WallT + 0.03f), _matTrim, collider: false);
            CreateBox("Frame_L", root.transform, new Vector3(-0.72f, 1.15f, 0f), new Vector3(0.08f, 2.3f, 0.30f), _matFrame);
            CreateBox("Frame_R", root.transform, new Vector3(0.72f, 1.15f, 0f), new Vector3(0.08f, 2.3f, 0.30f), _matFrame);
            CreateBox("Frame_Top", root.transform, new Vector3(0f, 2.31f, 0f), new Vector3(1.52f, 0.07f, 0.30f), _matFrame, collider: false);

            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = new Vector3(-0.66f, 0f, 0f);

            CreateBox("DoorLeaf", hinge, new Vector3(0.66f, 1.13f, 0f), new Vector3(1.30f, 2.24f, 0.08f), _matDoor);
            // Brushed steel kickplate & sleek lever handle
            CreateBox("Kickplate_F", hinge, new Vector3(0.66f, 0.14f, 0.044f), new Vector3(1.24f, 0.22f, 0.01f), _matElevator, collider: false);
            CreateBox("Kickplate_B", hinge, new Vector3(0.66f, 0.14f, -0.044f), new Vector3(1.24f, 0.22f, 0.01f), _matElevator, collider: false);
            CreateBox("Handle_F", hinge, new Vector3(1.14f, 1.02f, 0.07f), new Vector3(0.16f, 0.04f, 0.06f), _matElevator, collider: false);
            CreateBox("Handle_B", hinge, new Vector3(1.14f, 1.02f, -0.07f), new Vector3(0.16f, 0.04f, 0.06f), _matElevator, collider: false);
            CreateBox("Plaque_F", hinge, new Vector3(0.66f, 1.55f, 0.045f), new Vector3(0.28f, 0.09f, 0.01f), _matWallAccentAero, collider: false);
            CreateBox("Plaque_B", hinge, new Vector3(0.66f, 1.55f, -0.045f), new Vector3(0.28f, 0.09f, 0.01f), _matWallAccentAero, collider: false);

            var controller = root.AddComponent<DoorController>();
            controller.Configure(hinge, openAngle, false, new Vector3(0f, 1.15f, 0f), new Vector3(1.4f, 2.3f, 0.8f));
            return controller;
        }

        private static ElevatorController BuildElevator(Transform parent, FloorConfigSO preset)
        {
            var root = new GameObject("Elevator");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(-15.5f, 0f, -6.0f);

            // Brushed steel corporate elevator sanctuary
            CreateBox("CabinFloor", root.transform, new Vector3(0f, -0.1f, 0f), new Vector3(3.2f, 0.2f, 3.4f), _matFloor);
            CreateBox("CabinCeiling", root.transform, new Vector3(0f, 3.15f, 0f), new Vector3(3.2f, 0.2f, 3.4f), _matTrim);
            CreateBox("CabinBackWall", root.transform, new Vector3(-1.55f, 1.55f, 0f), new Vector3(0.2f, 3.1f, 3.4f), _matElevator);
            CreateBox("CabinSouthWall", root.transform, new Vector3(0f, 1.55f, -1.6f), new Vector3(3.2f, 3.1f, 0.2f), _matElevator);
            CreateBox("CabinNorthWall", root.transform, new Vector3(0f, 1.55f, 1.6f), new Vector3(3.2f, 3.1f, 0.2f), _matElevator);
            // Interior cabin handrail & warm ceiling diffuser panel
            CreateBox("CabinHandrail_Back", root.transform, new Vector3(-1.36f, 0.96f, 0f), new Vector3(0.06f, 0.05f, 2.7f), _matTrim, collider: false);
            var cabinPanel = CreateBox("CabinCeilingPanel", root.transform, new Vector3(0f, 3.03f, 0f), new Vector3(1.6f, 0.04f, 1.6f), _matFixture, collider: false);
            var cMpb = new MaterialPropertyBlock();
            cMpb.SetColor("_BaseColor", ArtPalette.LightElevatorCabin);
            cMpb.SetColor("_EmissionColor", ArtPalette.LightElevatorCabin * 1.9f);
            cabinPanel.GetComponent<Renderer>().SetPropertyBlock(cMpb);

            // Exterior elevator steel surround frame
            CreateBox("Facade_L", root.transform, new Vector3(1.52f, 1.25f, -1.06f), new Vector3(0.18f, 2.5f, 0.14f), _matElevator, collider: false);
            CreateBox("Facade_R", root.transform, new Vector3(1.52f, 1.25f, 1.06f), new Vector3(0.18f, 2.5f, 0.14f), _matElevator, collider: false);
            CreateBox("Facade_Top", root.transform, new Vector3(1.52f, 2.46f, 0f), new Vector3(0.18f, 0.16f, 2.26f), _matElevator, collider: false);

            var leftDoor = CreateBox("Door_Left", root.transform, new Vector3(1.42f, 1.2f, -1.22f), new Vector3(0.1f, 2.4f, 1.02f), _matElevator).transform;
            var rightDoor = CreateBox("Door_Right", root.transform, new Vector3(1.42f, 1.2f, 1.22f), new Vector3(0.1f, 2.4f, 1.02f), _matElevator).transform;

            var safeZoneGo = new GameObject("ElevatorSafeZone");
            safeZoneGo.transform.SetParent(root.transform, false);
            safeZoneGo.transform.localPosition = new Vector3(-0.15f, 1.5f, 0f);
            var safeBox = safeZoneGo.AddComponent<BoxCollider>();
            safeBox.isTrigger = true;
            safeBox.size = new Vector3(2.85f, 3.0f, 3.0f);

            var lightGo = new GameObject("CabinLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.82f, 0f);
            var cabinLight = lightGo.AddComponent<Light>();
            cabinLight.type = LightType.Point;
            cabinLight.color = ArtPalette.LightElevatorCabin;
            cabinLight.intensity = 5.0f;
            cabinLight.range = 7.0f;
            cabinLight.shadows = LightShadows.None;

            var panelGo = CreateBox("ControlPanel", root.transform, new Vector3(0.95f, 1.35f, -1.46f), new Vector3(0.30f, 0.46f, 0.08f), _matFrame);
            var btnMesh = CreateBox("CloseButton", panelGo.transform, new Vector3(0f, 0f, 0.55f), new Vector3(0.42f, 0.28f, 0.45f), _matEmissiveGeneric);
            var elevButton = panelGo.AddComponent<ElevatorButton>();

            var highlightRenderers = new List<Renderer>();
            var hlShell = CreateBox("ThroughWallHighlight_Shell", root.transform, new Vector3(1.38f, 1.25f, 0f), new Vector3(0.35f, 2.5f, 2.2f), _matHighlight, collider: false);
            highlightRenderers.Add(hlShell.GetComponent<Renderer>());

            var controller = root.AddComponent<ElevatorController>();
            elevButton.Configure(controller, btnMesh.GetComponent<Renderer>());
            controller.Configure(
                leftDoor, rightDoor,
                new Vector3(1.42f, 1.2f, -1.26f), new Vector3(1.42f, 1.2f, -0.51f),
                new Vector3(1.42f, 1.2f, 1.26f), new Vector3(1.42f, 1.2f, 0.51f),
                safeBox, elevButton, highlightRenderers, cabinLight, preset);

            return controller;
        }

        private static void BuildLockedExitStairs(Transform parent)
        {
            var root = new GameObject("LockedExitStairs");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(-14.08f, 0f, -3.1f);

            CreateBox("StairDoor", root.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.14f, 2.3f, 1.38f), _matFrame);
            CreateBox("PushBar", root.transform, new Vector3(0.10f, 1.02f, 0f), new Vector3(0.06f, 0.08f, 1.0f), _matElevator, collider: false);

            // Diegetic LOCKED sign plate facing +X into the lobby
            var plate = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plate.name = "LockedSignPlate";
            plate.transform.SetParent(root.transform, false);
            plate.transform.localPosition = new Vector3(0.09f, 1.78f, 0f);
            plate.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            plate.transform.localScale = new Vector3(0.84f, 0.22f, 1f);
            plate.GetComponent<Renderer>().sharedMaterial = _matStairsLockedFace;
            Object.DestroyImmediate(plate.GetComponent<Collider>());

            var locked = root.AddComponent<LockedDoorInteractable>();
            locked.Configure("Exit Stairs — Locked");
        }

        private static LightSwitch BuildZoneAndSwitch(
            string zoneName,
            Transform zonesParent,
            Transform switchesParent,
            Vector3[] lightPositions,
            Vector3 switchWorldPos,
            Quaternion switchRot)
        {
            var zoneGo = new GameObject($"Zone_{zoneName}");
            zoneGo.transform.SetParent(zonesParent, false);

            var lights = new List<Light>();
            var fixtures = new List<Renderer>();

            for (int i = 0; i < lightPositions.Length; i++)
            {
                // Sleek recessed ceiling fluorescent housing frame + glowing diffuser
                CreateBox($"FixtureHousing_{i + 1}", zoneGo.transform, lightPositions[i] + new Vector3(0f, 0.05f, 0f), new Vector3(1.24f, 0.08f, 0.54f), _matTrim, collider: false);
                var fixGo = CreateBox($"Fixture_{i + 1}", zoneGo.transform, lightPositions[i], new Vector3(1.12f, 0.06f, 0.42f), _matFixture, collider: false);
                fixtures.Add(fixGo.GetComponent<Renderer>());

                var lGo = new GameObject($"Light_{i + 1}");
                lGo.transform.SetParent(fixGo.transform, false);
                lGo.transform.localPosition = new Vector3(0f, -0.35f, 0f);
                var l = lGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = ArtPalette.LightOffice;
                l.intensity = 10.5f;
                l.range = 11.0f;
                l.shadows = (i == 0) ? LightShadows.Soft : LightShadows.None;
                l.shadowStrength = 0.72f;
                lights.Add(l);
            }

            var zone = zoneGo.AddComponent<LightZone>();
            zone.Configure(zoneName, lights, fixtures);

            var swGo = new GameObject($"Switch_{zoneName}");
            swGo.transform.SetParent(switchesParent, false);
            swGo.transform.position = switchWorldPos;
            swGo.transform.rotation = switchRot;

            CreateBox("Plate", swGo.transform, Vector3.zero, new Vector3(0.24f, 0.34f, 0.07f), _matFrame);
            var leverPivot = new GameObject("LeverPivot").transform;
            leverPivot.SetParent(swGo.transform, false);
            leverPivot.localPosition = new Vector3(0f, -0.02f, 0.04f);
            CreateBox("Lever", leverPivot, new Vector3(0f, 0f, 0.05f), new Vector3(0.05f, 0.11f, 0.08f), _matElevator, collider: false);

            var led = CreateBox("StatusLED", swGo.transform, new Vector3(0f, 0.11f, 0.042f), new Vector3(0.08f, 0.04f, 0.02f), _matEmissiveGeneric, collider: false);
            var indLightGo = new GameObject("IndicatorGlow");
            indLightGo.transform.SetParent(swGo.transform, false);
            indLightGo.transform.localPosition = new Vector3(0f, 0.11f, 0.16f);
            var indLight = indLightGo.AddComponent<Light>();
            indLight.type = LightType.Point;
            indLight.color = ArtPalette.SignalSafeExit;
            indLight.intensity = 0.75f;
            indLight.range = 2.0f;
            indLight.shadows = LightShadows.None;

            var col = swGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0f, 0.10f);
            col.size = new Vector3(0.62f, 0.80f, 0.36f);

            var sw = swGo.AddComponent<LightSwitch>();
            sw.Configure(zone, leverPivot, led.GetComponent<Renderer>(), indLight);
            return sw;
        }

        private static FogVent BuildFogVent(string name, Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            CreateBox("DuctCollar", go.transform, new Vector3(0f, 0f, 0.08f), new Vector3(1.52f, 0.84f, 0.24f), _matElevator, collider: false);
            CreateBox("DarkShaftInterior", go.transform, new Vector3(0f, 0f, 0.14f), new Vector3(1.30f, 0.62f, 0.16f), _matFrame, collider: false);

            for (int i = 0; i < 5; i++)
            {
                float yOff = Mathf.Lerp(-0.22f, 0.22f, i / 4f);
                var slat = CreateBox($"Louver_{i + 1}", go.transform, new Vector3(0f, yOff, 0.21f), new Vector3(1.28f, 0.035f, 0.10f), _matElevator, collider: false);
                slat.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            }

            CreateBox("WarningBar_Top", go.transform, new Vector3(0f, 0.46f, 0.12f), new Vector3(1.58f, 0.11f, 0.20f), _matVent, collider: false);
            CreateBox("WarningBar_Bottom", go.transform, new Vector3(0f, -0.46f, 0.12f), new Vector3(1.58f, 0.09f, 0.20f), _matVent, collider: false);

            var strip = CreateBox("WarningBeacon", go.transform, new Vector3(0f, -0.56f, 0.16f), new Vector3(0.68f, 0.09f, 0.09f), _matEmissiveGeneric, collider: false);

            var lGo = new GameObject("WarningLight");
            lGo.transform.SetParent(go.transform, false);
            lGo.transform.localPosition = new Vector3(0f, -0.50f, 0.55f);
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = ArtPalette.SignalDanger;
            l.intensity = 2.8f;
            l.range = 7.5f;
            l.shadows = LightShadows.None;
            l.enabled = false;

            var vent = go.AddComponent<FogVent>();
            vent.Configure(l, strip.GetComponent<Renderer>());
            return vent;
        }

        private static ExitSignController BuildExitSign(string name, Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            // Sleek suspended aluminum EXIT housing + double-sided crisp EXIT lettering
            CreateBox("SignHousing", go.transform, Vector3.zero, new Vector3(0.92f, 0.28f, 0.12f), _matTrim, collider: false);
            CreateBox("MountRod_L", go.transform, new Vector3(-0.34f, 0.26f, 0f), new Vector3(0.03f, 0.30f, 0.03f), _matElevator, collider: false);
            CreateBox("MountRod_R", go.transform, new Vector3(0.34f, 0.26f, 0f), new Vector3(0.03f, 0.30f, 0.03f), _matElevator, collider: false);

            var face = CreateBox("SignFace", go.transform, Vector3.zero, new Vector3(0.84f, 0.22f, 0.14f), _matExitSignFace, collider: false);

            var lGo = new GameObject("ExitGlow");
            lGo.transform.SetParent(go.transform, false);
            lGo.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = ArtPalette.SignalSafeExit;
            l.intensity = 2.4f;
            l.range = 5.6f;
            l.shadows = LightShadows.None;
            l.enabled = false;

            var ctrl = go.AddComponent<ExitSignController>();
            ctrl.Configure(face.GetComponent<Renderer>(), l);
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
            cam.farClipPlane = 80f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ArtPalette.CameraBackdropDark;

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            camGo.AddComponent<AudioListener>();

            // Clean feathered physical SpotLight beam (smooth inner/outer cone, no URP cookie artifact)
            var flashGo = new GameObject("Flashlight");
            flashGo.transform.SetParent(playerGo.transform, false);
            var spot = flashGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = ArtPalette.LightFlashlight;
            spot.intensity = preset.flashlightIntensity;
            spot.range = preset.flashlightRange;
            spot.spotAngle = 58f;
            spot.innerSpotAngle = 24f;
            spot.shadows = LightShadows.Soft;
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

            var soFc = new SerializedObject(flashlight);
            soFc.FindProperty("spotLight").objectReferenceValue = spot;
            soFc.FindProperty("followTarget").objectReferenceValue = camGo.transform;
            soFc.FindProperty("config").objectReferenceValue = preset;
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

            if (!profile.TryGet<Tonemapping>(out var tone))
                tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet<Bloom>(out var bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.38f);
            bloom.scatter.Override(0.62f);

            if (!profile.TryGet<Vignette>(out var vig))
                vig = profile.Add<Vignette>(true);
            vig.color.Override(ArtPalette.AmbientDarkGround);
            vig.intensity.Override(0.24f);
            vig.smoothness.Override(0.45f);

            if (!profile.TryGet<ColorAdjustments>(out var ca))
                ca = profile.Add<ColorAdjustments>(true);
            ca.contrast.Override(10f);
            ca.saturation.Override(-5f);

            // Subtle clean Film Grain per A3=1 approval
            if (!profile.TryGet<FilmGrain>(out var grain))
                grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.14f);
            grain.response.Override(0.8f);

            EditorUtility.SetDirty(profile);
            vol.sharedProfile = profile;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Partial builder containing Act 1 Closer (Floor 4: Records Room) and full Act 2: The Uncanny Office
    /// (Floors 5–9 + Floor 9B Fake-Return Brick Lobby Climax) plus uncanny prop & MON-02 helpers.
    /// Every floor obeys AGENTS.md Mandatory Patches #1-#3 (Zero Light Leaks, Anti-Z-Fighting, Airtight Doors).
    /// </summary>
    public static partial class GreyboxCoreLoopBuilder
    {
        // =========================================================================
        // PREFAB 4: FLOOR 4 — Act 1 Closer (Option B: Records Room + Return Chair!)
        // =========================================================================
        private static GameObject BuildAndSaveFloor4Prefab()
        {
            UseAct1Theme();
            var root = new GameObject("Floor_04_Layout");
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

            BuildStandardSpineShell(env, doorsRoot, moonRoot, allDoors, allMoonLights, _matFloor, _matCeiling, WallH, 2.27f, addAeroStripe: true);

            // Tall clean Records Room filing cabinets & reading desks
            for (int i = 0; i < 4; i++)
                CreateBox($"RecordCabinet_A{i + 1}", propsRoot, new Vector3(7.4f + i * 1.45f, 1.15f, -5.8f), new Vector3(0.65f, 2.3f, 2.8f), _matProp);
            for (int i = 0; i < 3; i++)
                CreateBox($"RecordCabinet_N{i + 1}", propsRoot, new Vector3(8.0f + i * 1.6f, 1.15f, 8.8f), new Vector3(0.65f, 2.3f, 2.6f), _matTrim);
            CreateBox("Prop_F4_ReadingTable", propsRoot, new Vector3(-10.0f, 0.42f, 1.5f), new Vector3(3.4f, 0.84f, 1.3f), _matProp);
            CreateBox("Prop_F4_RecordsDesk", propsRoot, new Vector3(2.2f, 0.46f, -5.5f), new Vector3(2.8f, 0.92f, 1.1f), _matWall);
            CreateBox("Prop_F4_IndexTable", propsRoot, new Vector3(1.8f, 0.42f, 7.5f), new Vector3(2.8f, 0.84f, 1.2f), _matProp);
            CreateBox("Prop_F4_BreakTable", propsRoot, new Vector3(-10.0f, 0.44f, 8.8f), new Vector3(3.2f, 0.88f, 1.1f), _matProp);

            // Floor 4 Option B signature: 1 single office chair silently appears in the vestibule facing the elevator door on return!
            var returnChair = BuildOfficeChair("UncannyReturnChair", propsRoot, new Vector3(-10.2f, 0f, -6.0f), Quaternion.Euler(0f, -90f, 0f), _matTrim);
            var drp = root.AddComponent<DynamicReturnProp>();
            drp.Configure(returnChair, requiredSwitches: 5, safeDistance: 8.5f);

            // 8 Zones & Switches (none inside elevator vestibule)
            allSwitches.Add(BuildZoneAndSwitch("Records Intake", zonesRoot, switchesRoot, new[] { new Vector3(0.5f, 3.08f, -5.5f), new Vector3(3.8f, 3.08f, -5.5f) }, new Vector3(5.82f, 1.45f, -7.2f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Filing Vault S", zonesRoot, switchesRoot, new[] { new Vector3(9.0f, 3.08f, -3.5f), new Vector3(11.5f, 3.08f, -7.8f) }, new Vector3(13.82f, 1.45f, -7.8f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Reading Room", zonesRoot, switchesRoot, new[] { new Vector3(-11.0f, 3.08f, 1.5f), new Vector3(-8.4f, 3.08f, 1.5f) }, new Vector3(-13.82f, 1.45f, 1.5f), Quaternion.Euler(0f, 90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Copy Alcove", zonesRoot, switchesRoot, new[] { new Vector3(-11.0f, 3.08f, 8.5f), new Vector3(-8.4f, 3.08f, 8.5f) }, new Vector3(-13.82f, 1.45f, 9.5f), Quaternion.Euler(0f, 90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Catalog Hall", zonesRoot, switchesRoot, new[] { new Vector3(1.8f, 3.08f, 7.5f) }, new Vector3(5.82f, 1.45f, 10.2f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Microfilm Vault", zonesRoot, switchesRoot, new[] { new Vector3(9.0f, 3.08f, 5.8f), new Vector3(11.5f, 3.08f, 8.2f) }, new Vector3(13.82f, 1.45f, 9.6f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("East Crossway", zonesRoot, switchesRoot, new[] { new Vector3(2.0f, 3.08f, 1.0f), new Vector3(9.5f, 3.08f, 1.0f) }, new Vector3(13.82f, 1.45f, -0.2f), Quaternion.Euler(0f, -90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("West Spine", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, 3.08f, -6.0f), new Vector3(-4.0f, 3.08f, -5.5f), new Vector3(-4.0f, 3.08f, 1.0f), new Vector3(-4.0f, 3.08f, 7.8f) }, new Vector3(5.2f, 1.45f, 2.82f), Quaternion.Euler(0f, 180f, 0f)));

            allVents.Add(BuildFogVent("FogVent_F4_EastEnd", ventsRoot, new Vector3(13.84f, 2.25f, 1.0f), Quaternion.Euler(0f, -90f, 0f)));
            allVents.Add(BuildFogVent("FogVent_F4_NorthEnd", ventsRoot, new Vector3(-4.0f, 2.25f, 11.84f), Quaternion.Euler(0f, 180f, 0f)));
            AddStandardSpineExitSigns("F4", signsRoot, allExitSigns);

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_04.prefab");
        }

        // =========================================================================
        // PREFAB 5: FLOOR 5 — Act 2 Opener (Option C: Wrong Proportions!)
        // Over-tall 3.65m walls & 2.70m doors, desks facing walls, dark stain near switch.
        // =========================================================================
        private static GameObject BuildAndSaveFloor5Prefab()
        {
            const float TallH = 3.65f;
            const float TallDoorH = 2.70f;
            UseAct2Theme(TallH);

            var root = new GameObject("Floor_05_Layout");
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

            BuildStandardSpineShell(env, doorsRoot, moonRoot, allDoors, allMoonLights, _matTilesDirtyAct2, _matCeilingAct2, TallH, TallDoorH, addAeroStripe: true);

            // Uncanny Wrong-Proportion props: desks crammed flush facing solid walls, chairs turned directly into corners!
            CreateBox("WallFacingDesk_1", propsRoot, new Vector3(-13.35f, 0.44f, 1.5f), new Vector3(0.95f, 0.88f, 2.4f), _matProp);
            BuildOfficeChair("WallFacingChair_1", propsRoot, new Vector3(-12.55f, 0f, 1.5f), Quaternion.Euler(0f, -90f, 0f), _matDarkMetalAct2);

            CreateBox("WallFacingDesk_2", propsRoot, new Vector3(13.35f, 0.44f, -5.2f), new Vector3(0.95f, 0.88f, 2.6f), _matProp);
            BuildOfficeChair("WallFacingChair_2", propsRoot, new Vector3(12.55f, 0f, -5.2f), Quaternion.Euler(0f, 90f, 0f), _matDarkMetalAct2);

            CreateBox("WallFacingDesk_3", propsRoot, new Vector3(2.0f, 0.44f, 11.35f), new Vector3(2.8f, 0.88f, 0.95f), _matProp);
            BuildOfficeChair("WallFacingChair_3", propsRoot, new Vector3(2.0f, 0f, 10.55f), Quaternion.identity, _matDarkMetalAct2);

            // Unnaturally tall slender pillar/cabinet exaggerating vertical unease
            CreateBox("OversizedCabinet_1", propsRoot, new Vector3(-12.8f, 1.65f, 8.5f), new Vector3(0.7f, 3.30f, 1.1f), _matDarkMetalAct2);
            CreateBox("OversizedCabinet_2", propsRoot, new Vector3(9.5f, 1.65f, 9.8f), new Vector3(0.7f, 3.30f, 1.1f), _matDarkMetalAct2);

            // Faint dried blood stain right next to the East Crossway light switch!
            BuildBloodDecal("BloodStain_F5_Switch", propsRoot, new Vector3(13.84f, 1.42f, -0.55f), Quaternion.Euler(0f, 90f, 0f), new Vector3(0.95f, 0.85f, 1f));
            BuildBloodDecal("BloodStain_F5_Floor", propsRoot, new Vector3(13.2f, 0.008f, -0.45f), Quaternion.Euler(90f, 20f, 0f), new Vector3(1.1f, 0.9f, 1f));

            float ly = TallH - 0.12f;
            allSwitches.Add(BuildZoneAndSwitch("South Wing", zonesRoot, switchesRoot, new[] { new Vector3(0.5f, ly, -5.5f), new Vector3(3.8f, ly, -5.5f) }, new Vector3(5.82f, 1.45f, -7.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("Far Archive", zonesRoot, switchesRoot, new[] { new Vector3(9.5f, ly, -5.5f) }, new Vector3(13.82f, 1.45f, -7.8f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("West Room A", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, ly, 1.5f) }, new Vector3(-13.82f, 1.45f, 3.4f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("West Room B", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, ly, 8.5f) }, new Vector3(-13.82f, 1.45f, 9.8f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("North Annex", zonesRoot, switchesRoot, new[] { new Vector3(2.0f, ly, 7.5f) }, new Vector3(5.82f, 1.45f, 10.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("Server Alcove", zonesRoot, switchesRoot, new[] { new Vector3(10.0f, ly, 7.2f) }, new Vector3(13.82f, 1.45f, 9.6f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("East Corridor", zonesRoot, switchesRoot, new[] { new Vector3(2.0f, ly, 1.0f), new Vector3(9.5f, ly, 1.0f) }, new Vector3(13.82f, 1.45f, -0.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("Main Spine", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, ly, -6.0f), new Vector3(-4.0f, ly, -5.5f), new Vector3(-4.0f, ly, 1.0f), new Vector3(-4.0f, ly, 7.8f) }, new Vector3(5.2f, 1.45f, 2.82f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.LightUncannyDim, 14.5f));

            allVents.Add(BuildFogVent("FogVent_F5_EastEnd", ventsRoot, new Vector3(13.84f, 2.45f, 1.0f), Quaternion.Euler(0f, -90f, 0f)));
            allVents.Add(BuildFogVent("FogVent_F5_NorthEnd", ventsRoot, new Vector3(-4.0f, 2.45f, 11.84f), Quaternion.Euler(0f, 180f, 0f)));
            AddStandardSpineExitSigns("F5", signsRoot, allExitSigns, yPos: 2.95f);

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_05.prefab");
        }

        // =========================================================================
        // PREFAB 6: FLOOR 6 — Act 2 (Option A: Uncanny Furniture Hall + MON-02 Tease!)
        // Chairs stacked toward ceiling, flickering green bulbs, blood smear into closet.
        // =========================================================================
        private static GameObject BuildAndSaveFloor6Prefab()
        {
            UseAct2Theme(WallH);
            var root = new GameObject("Floor_06_Layout");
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

            BuildRingAtriumShell(env, doorsRoot, moonRoot, allDoors, allMoonLights, _matFloorAct2, _matCeilingAct2);

            // Signature Floor 6 Option A props: chairs stacked impossibly toward the ceiling!
            BuildStackedChairTower(propsRoot, new Vector3(1.0f, 0f, 0.0f), 4);
            BuildStackedChairTower(propsRoot, new Vector3(-4.5f, 0f, -9.8f), 3);
            BuildStackedChairTower(propsRoot, new Vector3(10.8f, 0f, 3.8f), 4);

            // Dried blood smear trail dragging across the North ring corridor right into Suite 205 (closet)!
            BuildBloodDecal("BloodDrag_1", propsRoot, new Vector3(-2.0f, 0.008f, 5.2f), Quaternion.Euler(90f, 5f, 0f), new Vector3(1.4f, 2.2f, 1f));
            BuildBloodDecal("BloodDrag_2", propsRoot, new Vector3(-2.0f, 0.008f, 6.6f), Quaternion.Euler(90f, -8f, 0f), new Vector3(1.2f, 1.8f, 1f));
            BuildBloodDecal("BloodDrag_ClosetWall", propsRoot, new Vector3(-2.0f, 1.05f, 11.84f), Quaternion.Euler(0f, 180f, 0f), new Vector3(1.6f, 1.2f, 1f));

            // 8 Zones with eerie sickly green flickering fluorescent bulbs!
            allSwitches.Add(BuildZoneAndSwitch("Suite 601", zonesRoot, switchesRoot, new[] { new Vector3(-4.0f, 3.08f, -9.5f) }, new Vector3(-6.82f, 1.45f, -9.8f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyGreen, 14f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("Suite 602", zonesRoot, switchesRoot, new[] { new Vector3(5.0f, 3.08f, -9.5f), new Vector3(10.5f, 3.08f, -9.5f) }, new Vector3(13.82f, 1.45f, -9.6f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 14f));
            allSwitches.Add(BuildZoneAndSwitch("Suite 603", zonesRoot, switchesRoot, new[] { new Vector3(11.0f, 3.08f, -3.5f) }, new Vector3(13.82f, 1.45f, -3.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 14f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("Suite 604", zonesRoot, switchesRoot, new[] { new Vector3(11.0f, 3.08f, 3.5f) }, new Vector3(13.82f, 1.45f, 5.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 14f));
            allSwitches.Add(BuildZoneAndSwitch("Closet 605", zonesRoot, switchesRoot, new[] { new Vector3(-2.0f, 3.08f, 9.5f) }, new Vector3(-6.82f, 1.45f, 9.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyGreen, 12f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("Suite 606", zonesRoot, switchesRoot, new[] { new Vector3(6.5f, 3.08f, 9.5f), new Vector3(11.0f, 3.08f, 9.5f) }, new Vector3(13.82f, 1.45f, 9.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 14f));
            allSwitches.Add(BuildZoneAndSwitch("Storage W", zonesRoot, switchesRoot, new[] { new Vector3(-10.5f, 3.08f, 4.5f), new Vector3(-10.5f, 3.08f, 9.2f) }, new Vector3(-13.82f, 1.45f, 4.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyGreen, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Atrium Ring", zonesRoot, switchesRoot, new[] { new Vector3(-10.5f, 3.08f, -6.0f), new Vector3(-5.0f, 3.08f, -5.5f), new Vector3(-5.0f, 3.08f, 5.5f), new Vector3(1.0f, 3.08f, -5.5f), new Vector3(1.0f, 3.08f, 5.5f), new Vector3(6.5f, 3.08f, 0.0f) }, new Vector3(7.82f, 1.45f, 0.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 13.5f, flicker: true));

            // MON-02 Distant Tease ONLY on Floor 6 (watches from across dark East ring then vanishes into shadows!)
            BuildMonsterMon02(root.transform, new Vector3(6.5f, 0f, 5.4f), new List<Vector3> { new(6.5f, 0f, 5.4f), new(6.5f, 0f, -5.2f) }, teaseOnly: true);

            allVents.Add(BuildFogVent("FogVent_F6_EastRing", ventsRoot, new Vector3(7.84f, 2.25f, 1.2f), Quaternion.Euler(0f, -90f, 0f)));
            allVents.Add(BuildFogVent("FogVent_F6_NorthWall", ventsRoot, new Vector3(1.5f, 2.25f, 6.84f), Quaternion.Euler(0f, 180f, 0f)));
            AddRingExitSigns("F6", signsRoot, allExitSigns);

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_06.prefab");
        }

        // =========================================================================
        // PREFAB 7: FLOOR 7 — Act 2 (Option C: Shadow Corridors + FULL MON-02!)
        // Darker ambient, uncanny mannequin/coat silhouettes, active dark-aggressive MON-02.
        // =========================================================================
        private static GameObject BuildAndSaveFloor7Prefab()
        {
            UseAct2Theme(WallH);
            var root = new GameObject("Floor_07_Layout");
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

            BuildStandardSpineShell(env, doorsRoot, moonRoot, allDoors, allMoonLights, _matFloorAct2, _matCeilingAct2, WallH, 2.27f, addAeroStripe: false);

            // Uncanny humanoid mannequin/coat-rack silhouettes placed at hallway sightlines to fool the player's flashlight!
            BuildMannequinSilhouette("Silhouette_SpineN", propsRoot, new Vector3(-4.0f, 0f, 10.6f), 180f);
            BuildMannequinSilhouette("Silhouette_CrossE", propsRoot, new Vector3(12.2f, 0f, 1.6f), -90f);
            BuildMannequinSilhouette("Silhouette_SuiteS", propsRoot, new Vector3(3.4f, 0f, -8.2f), -35f);
            BuildMannequinSilhouette("Silhouette_Meeting", propsRoot, new Vector3(-11.8f, 0f, 2.4f), 75f);
            BuildMannequinSilhouette("Silhouette_NorthRoom", propsRoot, new Vector3(4.2f, 0f, 9.4f), -140f);
            BuildMannequinSilhouette("Silhouette_Archive", propsRoot, new Vector3(11.6f, 0f, -6.5f), -60f);

            // 9 Zones & Switches (dimmer pools -> deep shadows between fixtures!)
            allSwitches.Add(BuildZoneAndSwitch("Shadow Suite A", zonesRoot, switchesRoot, new[] { new Vector3(1.5f, 3.08f, -5.5f) }, new Vector3(5.82f, 1.45f, -7.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 11.5f));
            allSwitches.Add(BuildZoneAndSwitch("Shadow Vault", zonesRoot, switchesRoot, new[] { new Vector3(10.0f, 3.08f, -5.5f) }, new Vector3(13.82f, 1.45f, -7.8f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 11.5f));
            allSwitches.Add(BuildZoneAndSwitch("West Parlor", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, 3.08f, 1.5f) }, new Vector3(-13.82f, 1.45f, 1.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 11.5f));
            allSwitches.Add(BuildZoneAndSwitch("North Storage", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, 3.08f, 8.5f) }, new Vector3(-13.82f, 1.45f, 9.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 11.5f));
            allSwitches.Add(BuildZoneAndSwitch("Coat Room", zonesRoot, switchesRoot, new[] { new Vector3(2.0f, 3.08f, 7.5f) }, new Vector3(5.82f, 1.45f, 10.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 11.5f));
            allSwitches.Add(BuildZoneAndSwitch("Dark Server", zonesRoot, switchesRoot, new[] { new Vector3(10.0f, 3.08f, 7.5f) }, new Vector3(13.82f, 1.45f, 9.6f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 11.5f));
            allSwitches.Add(BuildZoneAndSwitch("Crossway Mid", zonesRoot, switchesRoot, new[] { new Vector3(2.0f, 3.08f, 1.0f) }, new Vector3(5.2f, 1.45f, 2.82f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.LightUncannyDim, 11.5f));
            allSwitches.Add(BuildZoneAndSwitch("Crossway East", zonesRoot, switchesRoot, new[] { new Vector3(9.5f, 3.08f, 1.0f) }, new Vector3(13.82f, 1.45f, -0.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 11.5f));
            allSwitches.Add(BuildZoneAndSwitch("Spine Dark", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, 3.08f, -6.0f), new Vector3(-4.0f, 3.08f, -3.5f), new Vector3(-4.0f, 3.08f, 4.5f) }, new Vector3(-2.18f, 1.45f, 10.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 11.5f));

            // FULL ACTIVE MON-02 (Dark-Aggressive Hunter!) patrolling the main cross/spine corridors
            BuildMonsterMon02(root.transform, new Vector3(10.5f, 0f, 1.0f), new List<Vector3>
            {
                new(10.5f, 0f, 1.0f), new(-4.0f, 0f, 1.0f), new(-4.0f, 0f, 9.5f), new(-4.0f, 0f, -5.5f), new(2.5f, 0f, 1.0f)
            }, teaseOnly: false, maxSpeed: 4.4f);

            allVents.Add(BuildFogVent("FogVent_F7_EastEnd", ventsRoot, new Vector3(13.84f, 2.25f, 1.0f), Quaternion.Euler(0f, -90f, 0f)));
            allVents.Add(BuildFogVent("FogVent_F7_NorthEnd", ventsRoot, new Vector3(-4.0f, 2.25f, 11.84f), Quaternion.Euler(0f, 180f, 0f)));
            AddStandardSpineExitSigns("F7", signsRoot, allExitSigns);

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_07.prefab");
        }

        // =========================================================================
        // PREFAB 8: FLOOR 8 — Act 2 (Option B: Upside-Down Conference Wing + Relocating Switch!)
        // Upside-down furniture bolted to the ceiling + crimson footprints on ceiling + MON-02 + NAR-A2-01.
        // =========================================================================
        private static GameObject BuildAndSaveFloor8Prefab()
        {
            UseAct2Theme(WallH);
            var root = new GameObject("Floor_08_Layout");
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

            BuildRingAtriumShell(env, doorsRoot, moonRoot, allDoors, allMoonLights, _matTilesDirtyAct2, _matCeilingAct2);

            // Upside-down conference tables & chairs mounted straight onto the CEILING (Y = WallH)!
            CreateBox("CeilingTable_1", propsRoot, new Vector3(1.0f, WallH - 0.42f, -5.5f), new Vector3(3.2f, 0.84f, 1.2f), _matProp, collider: false);
            CreateBox("CeilingTable_2", propsRoot, new Vector3(1.0f, WallH - 0.42f, 5.5f), new Vector3(3.2f, 0.84f, 1.2f), _matProp, collider: false);
            BuildOfficeChair("CeilingChair_1", propsRoot, new Vector3(-0.2f, WallH, -5.5f), Quaternion.Euler(180f, 25f, 0f), _matDarkMetalAct2, collider: false);
            BuildOfficeChair("CeilingChair_2", propsRoot, new Vector3(2.2f, WallH, -5.5f), Quaternion.Euler(180f, -30f, 0f), _matDarkMetalAct2, collider: false);
            BuildOfficeChair("CeilingChair_3", propsRoot, new Vector3(6.5f, WallH, 0.5f), Quaternion.Euler(180f, 90f, 0f), _matDarkMetalAct2, collider: false);
            BuildOfficeChair("CeilingChair_4", propsRoot, new Vector3(-5.0f, WallH, 1.2f), Quaternion.Euler(180f, -90f, 0f), _matDarkMetalAct2, collider: false);

            // Crimson blood footprints walking upside-down across the ring ceiling!
            BuildBloodPrintsStrip("CeilingPrints_S", propsRoot, new Vector3(1.0f, WallH - 0.015f, -5.5f), Quaternion.Euler(-90f, 90f, 0f), new Vector3(1.1f, 7.0f, 1f));
            BuildBloodPrintsStrip("CeilingPrints_N", propsRoot, new Vector3(1.0f, WallH - 0.015f, 5.5f), Quaternion.Euler(-90f, -90f, 0f), new Vector3(1.1f, 7.0f, 1f));
            BuildBloodPrintsStrip("CeilingPrints_E", propsRoot, new Vector3(6.5f, WallH - 0.015f, 0.0f), Quaternion.Euler(-90f, 0f, 0f), new Vector3(1.1f, 7.0f, 1f));

            // 8 Zones & Switches — Atrium Ring switch RELOCATES when player approaches near the west arch (triggers NAR-A2-01!)
            allSwitches.Add(BuildZoneAndSwitch("Conf 801", zonesRoot, switchesRoot, new[] { new Vector3(-4.0f, 3.08f, -9.5f) }, new Vector3(-6.82f, 1.45f, -9.8f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Conf 802", zonesRoot, switchesRoot, new[] { new Vector3(5.0f, 3.08f, -9.5f), new Vector3(10.5f, 3.08f, -9.5f) }, new Vector3(13.82f, 1.45f, -9.6f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Conf 803", zonesRoot, switchesRoot, new[] { new Vector3(11.0f, 3.08f, -3.5f) }, new Vector3(13.82f, 1.45f, -3.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Conf 804", zonesRoot, switchesRoot, new[] { new Vector3(11.0f, 3.08f, 3.5f) }, new Vector3(13.82f, 1.45f, 5.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Conf 805", zonesRoot, switchesRoot, new[] { new Vector3(-2.0f, 3.08f, 9.5f) }, new Vector3(-6.82f, 1.45f, 9.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Conf 806", zonesRoot, switchesRoot, new[] { new Vector3(6.5f, 3.08f, 9.5f), new Vector3(11.0f, 3.08f, 9.5f) }, new Vector3(13.82f, 1.45f, 9.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Boardroom W", zonesRoot, switchesRoot, new[] { new Vector3(-10.5f, 3.08f, 4.5f), new Vector3(-10.5f, 3.08f, 9.2f) }, new Vector3(-13.82f, 1.45f, 4.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 13.5f));

            var movingSw = BuildZoneAndSwitch("Ring Main", zonesRoot, switchesRoot,
                new[] { new Vector3(-10.5f, 3.08f, -6.0f), new Vector3(-5.0f, 3.08f, -5.5f), new Vector3(-5.0f, 3.08f, 5.5f), new Vector3(1.0f, 3.08f, -5.5f), new Vector3(1.0f, 3.08f, 5.5f), new Vector3(6.5f, 3.08f, 0.0f) },
                new Vector3(-6.82f, 1.45f, -3.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 13.5f, flicker: true);
            var reloc = movingSw.gameObject.AddComponent<RelocatingLightSwitch>();
            reloc.Configure(new Vector3(7.82f, 1.45f, 0.0f), new Vector3(0f, -90f, 0f), distance: 2.8f, minSw: 3);
            allSwitches.Add(movingSw);

            BuildMonsterMon02(root.transform, new Vector3(6.5f, 0f, 5.5f), new List<Vector3>
            {
                new(6.5f, 0f, 5.5f), new(-5.0f, 0f, 5.5f), new(-5.0f, 0f, -5.5f), new(6.5f, 0f, -5.5f)
            }, teaseOnly: false, maxSpeed: 4.7f);

            allVents.Add(BuildFogVent("FogVent_F8_EastRing", ventsRoot, new Vector3(7.84f, 2.25f, 1.2f), Quaternion.Euler(0f, -90f, 0f)));
            allVents.Add(BuildFogVent("FogVent_F8_NorthWall", ventsRoot, new Vector3(1.5f, 2.25f, 6.84f), Quaternion.Euler(0f, 180f, 0f)));
            AddRingExitSigns("F8", signsRoot, allExitSigns);

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_08.prefab");
        }

        // =========================================================================
        // PREFAB 9: FLOOR 9 — Act 2 Climax (Option C: Total Uncanny Collapse!)
        // Starts deceptively clean Act 1 near the lift; turns progressively blood-stained & twisted deeper in!
        // =========================================================================
        private static GameObject BuildAndSaveFloor9Prefab()
        {
            UseAct1Theme(); // West vestibule starts deceptively clean!
            var root = new GameObject("Floor_09_Layout");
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

            // Split floor slab cleanly at X = -2 (West clean Act 1 tiles -> East damp dark Act 2 concrete, zero overlap!)
            CreateBox("FloorSlab", env, new Vector3(-8.06f, -0.1f, 1f), new Vector3(12.12f, 0.2f, 22.5f), _matFloor);
            CreateBox("FloorSlab_EastDecay", env, new Vector3(6.12f, -0.1f, 1f), new Vector3(16.24f, 0.2f, 22.5f), _matFloorAct2);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, WallH + 0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matCeilingAct2);

            // Clean Act 1 West perimeter & Elevator Vestibule
            CreateWallSegment("Wall_West_S", env, -10f, -7.0f, -14f, false, addAeroStripe: true);
            CreateWallSegment("Wall_West_Mid", env, -5.0f, -3.8f, -14f, false);
            CreateWallSegment("Wall_West_N", env, -2.4f, 12f, -14f, false);
            CreateBox("Header_Elevator", env, new Vector3(-14f, 2.8f, -6.0f), new Vector3(WallT - 0.008f, 0.8f, 2.04f), _matWall);
            CreateBox("Header_Elevator_Crown", env, new Vector3(-14f, WallH - 0.037f, -6.0f), new Vector3(WallT + 0.020f, 0.074f, 2.04f), _matTrim, collider: false);
            CreateBox("Header_Stairs", env, new Vector3(-14f, 2.75f, -3.1f), new Vector3(WallT - 0.008f, 0.9f, 1.44f), _matWall);
            CreateBox("Header_Stairs_Crown", env, new Vector3(-14f, WallH - 0.037f, -3.1f), new Vector3(WallT + 0.020f, 0.074f, 1.44f), _matTrim, collider: false);
            BuildLockedExitStairs(env);

            CreateWallSegment("Wall_Lobby_North", env, -14.125f, -5.875f, -2f, true, addAeroStripe: true);
            CreateWallSegment("Wall_Lobby_East_S", env, -10f, -7.1f, -6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_Lobby_East_N", env, -4.9f, -2f, -6f, false, addAeroStripe: true);
            CreateBox("Header_LobbyArch", env, new Vector3(-6f, 2.8f, -6.0f), new Vector3(WallT - 0.008f, 0.8f, 2.24f), _matWall);
            CreateBox("Header_LobbyArch_Crown", env, new Vector3(-6f, WallH - 0.037f, -6.0f), new Vector3(WallT + 0.020f, 0.074f, 2.24f), _matTrim, collider: false);
            CreateBox("ArchTrim_S", env, new Vector3(-6f, 1.2f, -7.08f), new Vector3(0.31f, 2.4f, 0.08f), _matElevator, collider: false);
            CreateBox("ArchTrim_N", env, new Vector3(-6f, 1.2f, -4.92f), new Vector3(0.31f, 2.4f, 0.08f), _matElevator, collider: false);
            CreateBox("ArchTrim_Top", env, new Vector3(-6f, 2.44f, -6.0f), new Vector3(0.314f, 0.08f, 2.24f), _matElevator, collider: false);

            // Switch deeper wings to decayed Act 2 plaster & doors!
            UseAct2Theme(WallH);
            CreateWallSegment("Wall_North_W", env, -14.125f, -11.5f, 12f, true);
            CreateWindowWall("Window_North_F9", env, moonRoot, new Vector3(-10f, 0f, 12f), 3.0f, true, Vector3.back, allMoonLights);
            CreateWallSegment("Wall_North_E", env, -8.5f, 14.125f, 12f, true);
            CreateWallSegment("Wall_South_W", env, -14.125f, -6.0f, -10f, true, addAeroStripe: true, wallOverride: _matWall);
            CreateWallSegment("Wall_South_E", env, -6.0f, 14.125f, -10f, true, addAeroStripe: true);
            CreateWallSegment("Wall_East", env, -10f, 12f, 14f, false);

            CreateWallSegment("Wall_SpineW_1", env, -2f, 0.8f, -6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_SpineW_2", env, 2.2f, 7.8f, -6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_SpineW_3", env, 9.2f, 12f, -6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_West_Div", env, -14.125f, -5.875f, 5f, true);
            allDoors.Add(CreateDoor("Door_F9_WestA", doorsRoot, new Vector3(-6f, 0f, 1.5f), false, 92f));
            allDoors.Add(CreateDoor("Door_F9_WestB", doorsRoot, new Vector3(-6f, 0f, 8.5f), false, 92f));

            CreateWallSegment("Wall_SpineE_S1", env, -10f, -6.7f, -2f, false, addAeroStripe: true);
            CreateWallSegment("Wall_SpineE_S2", env, -5.3f, -1f, -2f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F9_SouthEntry", doorsRoot, new Vector3(-2f, 0f, -6.0f), false, 92f));
            CreateWallSegment("Wall_SpineE_N1", env, 3f, 6.8f, -2f, false, addAeroStripe: true);
            CreateWallSegment("Wall_SpineE_N2", env, 8.2f, 12f, -2f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F9_NorthEntry", doorsRoot, new Vector3(-2f, 0f, 7.5f), false, 92f));

            CreateWallSegment("Wall_CrossS_1", env, -2.125f, 1.3f, -1f, true, addAeroStripe: true);
            CreateWallSegment("Wall_CrossS_2", env, 2.7f, 9.3f, -1f, true, addAeroStripe: true);
            CreateWallSegment("Wall_CrossS_3", env, 10.7f, 14.125f, -1f, true, addAeroStripe: true);
            CreateWallSegment("Wall_S_Div", env, -10f, -1f, 6f, false);
            allDoors.Add(CreateDoor("Door_F9_Room1", doorsRoot, new Vector3(2.0f, 0f, -1f), true, 92f));
            allDoors.Add(CreateDoor("Door_F9_Room2", doorsRoot, new Vector3(10.0f, 0f, -1f), true, 92f));

            CreateWallSegment("Wall_CrossN_1", env, -2.125f, 1.3f, 3f, true, addAeroStripe: true);
            CreateWallSegment("Wall_CrossN_2", env, 2.7f, 9.3f, 3f, true, addAeroStripe: true);
            CreateWallSegment("Wall_CrossN_3", env, 10.7f, 14.125f, 3f, true, addAeroStripe: true);
            CreateWallSegment("Wall_N_Div1", env, 3f, 6.8f, 6f, false);
            CreateWallSegment("Wall_N_Div2", env, 8.2f, 12f, 6f, false);
            allDoors.Add(CreateDoor("Door_F9_Room3", doorsRoot, new Vector3(2.0f, 0f, 3f), true, 92f));
            allDoors.Add(CreateDoor("Door_F9_Room4", doorsRoot, new Vector3(10.0f, 0f, 3f), true, 92f));
            allDoors.Add(CreateDoor("Door_F9_Link", doorsRoot, new Vector3(6f, 0f, 7.5f), false, 92f));

            // Progressive Collapse Dressing: clean bench in lobby -> tilted desks, stacked chairs, blood smears & ceiling prints in East wing!
            CreateBox("CleanBench_Vestibule", propsRoot, new Vector3(-9.8f, 0.24f, -9.2f), new Vector3(2.6f, 0.48f, 0.65f), _matTrim);
            BuildStackedChairTower(propsRoot, new Vector3(8.5f, 0f, -5.5f), 4);
            BuildStackedChairTower(propsRoot, new Vector3(11.2f, 0f, 8.6f), 3);
            var tiltedDesk = CreateBox("TiltedDesk_East", propsRoot, new Vector3(9.8f, 0.62f, 5.8f), new Vector3(2.2f, 0.84f, 1.1f), _matProp);
            tiltedDesk.transform.localRotation = Quaternion.Euler(0f, 18f, 14f);
            BuildBloodDecal("BloodCollapse_1", propsRoot, new Vector3(5.5f, 0.008f, 1.0f), Quaternion.Euler(90f, 12f, 0f), new Vector3(2.4f, 1.6f, 1f));
            BuildBloodDecal("BloodCollapse_2", propsRoot, new Vector3(10.2f, 0.008f, -4.5f), Quaternion.Euler(90f, -25f, 0f), new Vector3(2.2f, 1.8f, 1f));
            BuildBloodDecal("BloodCollapse_WallE", propsRoot, new Vector3(13.84f, 1.4f, 7.5f), Quaternion.Euler(0f, 90f, 0f), new Vector3(2.0f, 1.6f, 1f));
            BuildBloodPrintsStrip("BloodCollapse_Ceil", propsRoot, new Vector3(6.0f, WallH - 0.015f, 1.0f), Quaternion.Euler(-90f, 90f, 0f), new Vector3(1.1f, 8.0f, 1f));

            // 9 Zones & Switches (warm clean near lobby -> sickly flickering deeper East!)
            allSwitches.Add(BuildZoneAndSwitch("Clean Vestibule", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, 3.08f, -6.0f), new Vector3(-4.0f, 3.08f, -5.5f) }, new Vector3(-2.18f, 1.45f, -3.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightOffice, 15.5f));
            allSwitches.Add(BuildZoneAndSwitch("Decay Suite S1", zonesRoot, switchesRoot, new[] { new Vector3(1.8f, 3.08f, -5.5f) }, new Vector3(5.82f, 1.45f, -7.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Blood Archive S2", zonesRoot, switchesRoot, new[] { new Vector3(10.2f, 3.08f, -5.5f) }, new Vector3(13.82f, 1.45f, -7.8f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 12.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("West Room 9A", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, 3.08f, 1.5f) }, new Vector3(-13.82f, 1.45f, 1.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("West Room 9B", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, 3.08f, 8.5f) }, new Vector3(-13.82f, 1.45f, 9.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyGreen, 13f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("North Decay", zonesRoot, switchesRoot, new[] { new Vector3(2.0f, 3.08f, 7.5f) }, new Vector3(5.82f, 1.45f, 10.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 13f));
            allSwitches.Add(BuildZoneAndSwitch("Collapsed Server", zonesRoot, switchesRoot, new[] { new Vector3(10.0f, 3.08f, 7.5f) }, new Vector3(13.82f, 1.45f, 9.6f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 12f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("East Crossway", zonesRoot, switchesRoot, new[] { new Vector3(2.0f, 3.08f, 1.0f), new Vector3(9.5f, 3.08f, 1.0f) }, new Vector3(13.82f, 1.45f, -0.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 12.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("North Spine", zonesRoot, switchesRoot, new[] { new Vector3(-4.0f, 3.08f, 1.0f), new Vector3(-4.0f, 3.08f, 7.8f) }, new Vector3(5.2f, 1.45f, 2.82f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.LightUncannyDim, 13.5f));

            BuildMonsterMon02(root.transform, new Vector3(10.5f, 0f, 1.0f), new List<Vector3>
            {
                new(10.5f, 0f, 1.0f), new(2.0f, 0f, 1.0f), new(-4.0f, 0f, 1.0f), new(-4.0f, 0f, 9.0f), new(10.5f, 0f, 1.0f)
            }, teaseOnly: false, maxSpeed: 4.85f);

            allVents.Add(BuildFogVent("FogVent_F9_EastEnd", ventsRoot, new Vector3(13.84f, 2.25f, 1.0f), Quaternion.Euler(0f, -90f, 0f)));
            allVents.Add(BuildFogVent("FogVent_F9_NorthEnd", ventsRoot, new Vector3(-4.0f, 2.25f, 11.84f), Quaternion.Euler(0f, 180f, 0f)));
            AddStandardSpineExitSigns("F9", signsRoot, allExitSigns);

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_09.prefab");
        }

        // =========================================================================
        // PREFAB 10: FAKE-RETURN HOTEL LOBBY (User's Floor 9 Dev Note Climax!)
        // Looks identical to warm Hotel Lobby, but walking East away from the lift twists
        // the ambience and replaces the glass main entrance with SOLID BRICKS!
        // =========================================================================
        private static GameObject BuildAndSaveFloor9BFakeLobbyPrefab()
        {
            UseAct1Theme();
            var root = new GameObject("Floor_09B_FakeLobby_Layout");
            var env = new GameObject("Environment").transform; env.SetParent(root.transform, false);
            var props = new GameObject("Props").transform; props.SetParent(root.transform, false);
            var lights = new GameObject("LobbyLights").transform; lights.SetParent(root.transform, false);
            var moonRoot = new GameObject("Moonlight").transform; moonRoot.SetParent(root.transform, false);
            var moonList = new List<Light>();

            var glassSwapList = new List<GameObject>();
            var brickSwapList = new List<GameObject>();
            var twistLights = new List<Light>();

            CreateBox("FloorSlab", env, new Vector3(-3.91f, -0.1f, -6f), new Vector3(20.42f, 0.2f, 14.6f), _matFloor);
            CreateBox("CeilingSlab", env, new Vector3(-3.91f, WallH + 0.1f, -6f), new Vector3(20.42f, 0.2f, 14.6f), _matCeiling);

            // West wall identical to Hotel Lobby
            CreateWallSegment("Wall_West_S", env, -13f, -7.0f, -14f, false, addAeroStripe: true);
            CreateWallSegment("Wall_West_Mid", env, -5.0f, -3.8f, -14f, false);
            CreateWallSegment("Wall_West_N", env, -2.4f, 1.0f, -14f, false, addAeroStripe: true);
            CreateBox("Header_Elevator", env, new Vector3(-14f, 2.8f, -6.0f), new Vector3(WallT - 0.008f, 0.8f, 2.04f), _matWall);
            CreateBox("Header_Elevator_Crown", env, new Vector3(-14f, WallH - 0.037f, -6.0f), new Vector3(WallT + 0.020f, 0.074f, 2.04f), _matTrim, collider: false);
            CreateBox("Header_Stairs", env, new Vector3(-14f, 2.75f, -3.1f), new Vector3(WallT - 0.008f, 0.9f, 1.44f), _matWall);
            CreateBox("Header_Stairs_Crown", env, new Vector3(-14f, WallH - 0.037f, -3.1f), new Vector3(WallT + 0.020f, 0.074f, 1.44f), _matTrim, collider: false);
            BuildLockedExitStairs(env);

            // East Main Entrance Facade: starts as tall moonlit glass exit -> transforms into SOLID BRICKS!
            CreateWallSegment("Wall_East_S", env, -13f, -10.5f, 6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_East_N", env, -1.5f, 1.0f, 6f, false, addAeroStripe: true);

            var glassGroup = new GameObject("EastMainExit_GlassGroup");
            glassGroup.transform.SetParent(env, false);
            CreateWindowWall("GlassFacade_East_S", glassGroup.transform, moonRoot, new Vector3(6f, 0f, -8.5f), 4.0f, false, Vector3.left, moonList);
            CreateWallSegment("Wall_East_Mid", glassGroup.transform, -6.5f, -5.5f, 6f, false);
            CreateWindowWall("GlassFacade_East_N", glassGroup.transform, moonRoot, new Vector3(6f, 0f, -3.5f), 4.0f, false, Vector3.left, moonList);
            glassSwapList.Add(glassGroup);

            // Solid weathered red BRICK wall that seals the entire East entrance once player walks toward it!
            var brickGroup = new GameObject("EastMainExit_BrickSeal");
            brickGroup.transform.SetParent(env, false);
            CreateBox("Wall_BrickSeal_Main", brickGroup.transform, new Vector3(6f, WallH * 0.5f, -6.0f), new Vector3(0.32f, WallH, 9.10f), _matBrickWall);
            var brickInteract = brickGroup.AddComponent<LockedDoorInteractable>();
            brickInteract.Configure("Main Exit — Sealed Solid Brick");
            brickSwapList.Add(brickGroup);

            // South & North walls
            CreateWallSegment("Wall_South_W", env, -14.125f, -10f, -13f, true, addAeroStripe: true);
            CreateWindowWall("Window_South_Lobby", env, moonRoot, new Vector3(-7.0f, 0f, -13f), 6.0f, true, Vector3.forward, moonList);
            CreateWallSegment("Wall_South_E", env, -4f, 6.125f, -13f, true, addAeroStripe: true);
            CreateWallSegment("Wall_North_W", env, -14.125f, -6f, 1f, true, addAeroStripe: true);
            CreateWindowWall("Window_North_Lobby", env, moonRoot, new Vector3(-3.0f, 0f, 1f), 6.0f, true, Vector3.back, moonList);
            CreateWallSegment("Wall_North_E", env, 0f, 6.125f, 1f, true, addAeroStripe: true);

            // Columns, Reception Desk, Hotel Sign & Carpet matching Hotel Lobby
            Vector3[] colPos = { new(-9.5f, 1.6f, -9.2f), new(-9.5f, 1.6f, -2.8f), new(-2.5f, 1.6f, -9.2f), new(-2.5f, 1.6f, -2.8f) };
            for (int i = 0; i < colPos.Length; i++)
            {
                CreateBox($"Column_{i + 1}", props, colPos[i], new Vector3(0.55f, WallH, 0.55f), _matWall);
                CreateBox($"ColumnBase_{i + 1}", props, new Vector3(colPos[i].x, 0.08f, colPos[i].z), new Vector3(0.62f, 0.16f, 0.62f), _matTrim, collider: false);
                CreateBox($"ColumnStripe_{i + 1}", props, new Vector3(colPos[i].x, 1.12f, colPos[i].z), new Vector3(0.58f, 0.06f, 0.58f), _matWallAccentAero, collider: false);
            }
            CreateBox("ReceptionDesk_Base", props, new Vector3(-7.2f, 0.54f, -0.8f), new Vector3(5.2f, 1.08f, 1.15f), _matWall);
            CreateBox("ReceptionDesk_Counter", props, new Vector3(-7.2f, 1.10f, -0.8f), new Vector3(5.35f, 0.06f, 1.25f), _matTrim, collider: false);
            CreateBox("LobbyRug_Center", props, new Vector3(-6.5f, 0.008f, -6.0f), new Vector3(8.5f, 0.016f, 3.0f), _matCarpetLobby, collider: false);
            CreateBox("LobbyGuideStrip_L", props, new Vector3(-7.875f, 0.004f, -7.68f), new Vector3(11.25f, 0.008f, 0.06f), _matWallAccentAero, collider: false);
            CreateBox("LobbyGuideStrip_R", props, new Vector3(-7.875f, 0.004f, -4.32f), new Vector3(11.25f, 0.008f, 0.06f), _matWallAccentAero, collider: false);

            var hotelPlate = GameObject.CreatePrimitive(PrimitiveType.Quad);
            hotelPlate.name = "HotelSignPlate";
            hotelPlate.transform.SetParent(props, false);
            hotelPlate.transform.localPosition = new Vector3(-7.2f, 2.35f, 0.80f);
            hotelPlate.transform.localRotation = Quaternion.identity;
            hotelPlate.transform.localScale = new Vector3(2.2f, 0.55f, 1f);
            hotelPlate.GetComponent<Renderer>().sharedMaterial = _matHotelSignFace;
            Object.DestroyImmediate(hotelPlate.GetComponent<Collider>());

            // Lobby lights that twist sickly as the player walks away from the lift (including East entrance light illuminating the brick wall reveal!)
            Vector3[] lobbyLights = { new(-11.2f, 3.08f, -6.0f), new(-6.0f, 3.08f, -6.0f), new(-0.5f, 3.08f, -6.0f), new(3.8f, 3.08f, -6.0f), new(-6.0f, 3.08f, -1.6f) };
            for (int i = 0; i < lobbyLights.Length; i++)
            {
                CreateBox($"LobbyFixHousing_{i + 1}", lights, lobbyLights[i] + new Vector3(0f, 0.05f, 0f), new Vector3(1.55f, 0.08f, 0.62f), _matTrim, collider: false);
                var fix = CreateBox($"LobbyFix_{i + 1}", lights, lobbyLights[i], new Vector3(1.40f, 0.06f, 0.48f), _matFixture, collider: false);
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", ArtPalette.LightElevatorCabin);
                mpb.SetColor("_EmissionColor", ArtPalette.LightElevatorCabin * 2.15f);
                fix.GetComponent<Renderer>().SetPropertyBlock(mpb);

                var lGo = new GameObject($"LobbyLight_{i + 1}");
                lGo.transform.SetParent(lights, false);
                lGo.transform.localPosition = lobbyLights[i] + new Vector3(0f, -0.10f, 0f);
                lGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var l = lGo.AddComponent<Light>();
                LightingStandards.ApplyZeroLeakSpot(
                    l, Color.Lerp(ArtPalette.LightOffice, ArtPalette.LightElevatorCabin, 0.55f), 21.0f, 12.5f,
                    LightingStandards.LobbySpotAngle, LightingStandards.LobbyInnerSpotAngle, LightShadows.Soft,
                    UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
                twistLights.Add(l);
            }

            // Eerie low dread hum anchored at the East entrance
            var dreadHum = new GameObject("EastDreadDrone");
            dreadHum.transform.SetParent(props, false);
            dreadHum.transform.localPosition = new Vector3(4.5f, 1.6f, -6.0f);
            dreadHum.AddComponent<AmbientHumSource>().Configure(58f, 0.14f, 12f, is3D: true);

            var twistCtrl = root.AddComponent<Floor9BrickLobbyTwist>();
            twistCtrl.Configure(glassSwapList, brickSwapList, twistLights);

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(null, null, null, null, moonList);
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_09B_FakeLobby.prefab");
        }

        // =========================================================================
        // SHARED STRUCTURAL SHELLS & UNCANNY PROP HELPERS
        // =========================================================================
        private static void BuildStandardSpineShell(
            Transform env, Transform doorsRoot, Transform moonRoot,
            List<DoorController> allDoors, List<Light> allMoonLights,
            Material floorMat, Material ceilMat, float wallH, float doorH, bool addAeroStripe)
        {
            Material wallMat = _activeWallMat != null ? _activeWallMat : _matWall;

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), floorMat);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, wallH + 0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), ceilMat);

            CreateWallSegment("Wall_North_W", env, -14.125f, -11.5f, 12f, true);
            CreateWindowWall("Window_North_End", env, moonRoot, new Vector3(-10f, 0f, 12f), 3.0f, true, Vector3.back, allMoonLights);
            CreateWallSegment("Wall_North_E", env, -8.5f, 14.125f, 12f, true);

            CreateWallSegment("Wall_South_W", env, -14.125f, -11.5f, -10f, true, addAeroStripe: addAeroStripe);
            CreateWindowWall("Window_South_Lobby", env, moonRoot, new Vector3(-10f, 0f, -10f), 3.0f, true, Vector3.forward, allMoonLights);
            CreateWallSegment("Wall_South_Mid", env, -8.5f, 0.5f, -10f, true, addAeroStripe: addAeroStripe);
            CreateWindowWall("Window_South_Suite", env, moonRoot, new Vector3(2f, 0f, -10f), 3.0f, true, Vector3.forward, allMoonLights);
            CreateWallSegment("Wall_South_E", env, 3.5f, 14.125f, -10f, true);

            CreateWallSegment("Wall_East", env, -10f, 12f, 14f, false);

            CreateWallSegment("Wall_West_S", env, -10f, -7.0f, -14f, false, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_West_Mid", env, -5.0f, -3.8f, -14f, false);
            CreateWallSegment("Wall_West_N", env, -2.4f, 12f, -14f, false);
            float elevHeadH = Mathf.Max(0.4f, wallH - 2.4f);
            float stairHeadH = Mathf.Max(0.4f, wallH - 2.3f);
            CreateBox("Header_Elevator", env, new Vector3(-14f, 2.4f + elevHeadH * 0.5f, -6.0f), new Vector3(WallT - 0.008f, elevHeadH, 2.04f), wallMat);
            CreateBox("Header_Elevator_Crown", env, new Vector3(-14f, wallH - 0.037f, -6.0f), new Vector3(WallT + 0.020f, 0.074f, 2.04f), _matTrim, collider: false);
            CreateBox("Header_Stairs", env, new Vector3(-14f, 2.3f + stairHeadH * 0.5f, -3.1f), new Vector3(WallT - 0.008f, stairHeadH, 1.44f), wallMat);
            CreateBox("Header_Stairs_Crown", env, new Vector3(-14f, wallH - 0.037f, -3.1f), new Vector3(WallT + 0.020f, 0.074f, 1.44f), _matTrim, collider: false);
            BuildLockedExitStairs(env);

            CreateWallSegment("Wall_Lobby_North", env, -14.125f, -5.875f, -2f, true, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_Lobby_East_S", env, -10f, -7.1f, -6f, false, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_Lobby_East_N", env, -4.9f, -2f, -6f, false, addAeroStripe: addAeroStripe);
            CreateBox("Header_LobbyArch", env, new Vector3(-6f, 2.4f + elevHeadH * 0.5f, -6.0f), new Vector3(WallT - 0.008f, elevHeadH, 2.24f), wallMat);
            CreateBox("Header_LobbyArch_Crown", env, new Vector3(-6f, wallH - 0.037f, -6.0f), new Vector3(WallT + 0.020f, 0.074f, 2.24f), _matTrim, collider: false);
            CreateBox("ArchTrim_S", env, new Vector3(-6f, 1.2f, -7.08f), new Vector3(0.31f, 2.4f, 0.08f), _matElevator, collider: false);
            CreateBox("ArchTrim_N", env, new Vector3(-6f, 1.2f, -4.92f), new Vector3(0.31f, 2.4f, 0.08f), _matElevator, collider: false);
            CreateBox("ArchTrim_Top", env, new Vector3(-6f, 2.44f, -6.0f), new Vector3(0.314f, 0.08f, 2.24f), _matElevator, collider: false);

            CreateWallSegment("Wall_SpineW_1", env, -2f, 0.8f, -6f, false, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_SpineW_2", env, 2.2f, 7.8f, -6f, false, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_SpineW_3", env, 9.2f, 12f, -6f, false, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_West_Div", env, -14.125f, -5.875f, 5f, true);
            allDoors.Add(CreateDoor("Door_WestA", doorsRoot, new Vector3(-6f, 0f, 1.5f), false, 92f, doorH));
            allDoors.Add(CreateDoor("Door_WestB", doorsRoot, new Vector3(-6f, 0f, 8.5f), false, 92f, doorH));

            CreateWallSegment("Wall_SpineE_S1", env, -10f, -6.7f, -2f, false, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_SpineE_S2", env, -5.3f, -1f, -2f, false, addAeroStripe: addAeroStripe);
            allDoors.Add(CreateDoor("Door_SouthWing", doorsRoot, new Vector3(-2f, 0f, -6.0f), false, 92f, doorH));

            CreateWallSegment("Wall_SpineE_N1", env, 3f, 6.8f, -2f, false, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_SpineE_N2", env, 8.2f, 12f, -2f, false, addAeroStripe: addAeroStripe);
            allDoors.Add(CreateDoor("Door_NorthWing", doorsRoot, new Vector3(-2f, 0f, 7.5f), false, 92f, doorH));

            CreateWallSegment("Wall_CrossS_1", env, -2.125f, 1.3f, -1f, true, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_CrossS_2", env, 2.7f, 9.3f, -1f, true, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_CrossS_3", env, 10.7f, 14.125f, -1f, true, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_S_Div", env, -10f, -1f, 6f, false);
            allDoors.Add(CreateDoor("Door_SouthRoomA", doorsRoot, new Vector3(2.0f, 0f, -1f), true, 92f, doorH));
            allDoors.Add(CreateDoor("Door_SouthRoomB", doorsRoot, new Vector3(10.0f, 0f, -1f), true, 92f, doorH));

            CreateWallSegment("Wall_CrossN_1", env, -2.125f, 1.3f, 3f, true, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_CrossN_2", env, 2.7f, 9.3f, 3f, true, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_CrossN_3", env, 10.7f, 14.125f, 3f, true, addAeroStripe: addAeroStripe);
            CreateWallSegment("Wall_N_Div1", env, 3f, 6.8f, 6f, false);
            CreateWallSegment("Wall_N_Div2", env, 8.2f, 12f, 6f, false);
            allDoors.Add(CreateDoor("Door_NorthRoomA", doorsRoot, new Vector3(2.0f, 0f, 3f), true, 92f, doorH));
            allDoors.Add(CreateDoor("Door_NorthRoomB", doorsRoot, new Vector3(10.0f, 0f, 3f), true, 92f, doorH));
            allDoors.Add(CreateDoor("Door_NorthLink", doorsRoot, new Vector3(6f, 0f, 7.5f), false, 92f, doorH));
        }

        private static void BuildRingAtriumShell(
            Transform env, Transform doorsRoot, Transform moonRoot,
            List<DoorController> allDoors, List<Light> allMoonLights,
            Material floorMat, Material ceilMat)
        {
            Material wallMat = _activeWallMat != null ? _activeWallMat : _matWall;

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 0f), new Vector3(28.36f, 0.2f, 24.5f), floorMat);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, WallH + 0.1f, 0f), new Vector3(28.36f, 0.2f, 24.5f), ceilMat);

            CreateWallSegment("Wall_West_S", env, -12f, -7.0f, -14f, false, addAeroStripe: true);
            CreateWallSegment("Wall_West_Mid", env, -5.0f, -3.8f, -14f, false);
            CreateWallSegment("Wall_West_N", env, -2.4f, 12f, -14f, false);
            CreateBox("Header_Elevator", env, new Vector3(-14f, 2.8f, -6.0f), new Vector3(WallT - 0.008f, 0.8f, 2.04f), wallMat);
            CreateBox("Header_Elevator_Crown", env, new Vector3(-14f, WallH - 0.037f, -6.0f), new Vector3(WallT + 0.020f, 0.074f, 2.04f), _matTrim, collider: false);
            CreateBox("Header_Stairs", env, new Vector3(-14f, 2.75f, -3.1f), new Vector3(WallT - 0.008f, 0.9f, 1.44f), wallMat);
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

            CreateWallSegment("Wall_Lobby_S", env, -14.125f, -6.875f, -10f, true, addAeroStripe: true);
            CreateWallSegment("Wall_Lobby_N", env, -14.125f, -6.875f, -2f, true, addAeroStripe: true);
            CreateWallSegment("Wall_Lobby_Arch_S", env, -10f, -6.88f, -7f, false, addAeroStripe: true);
            CreateWallSegment("Wall_Lobby_Arch_N", env, -4.8f, -2f, -7f, false, addAeroStripe: true);
            CreateBox("Header_LobbyArch", env, new Vector3(-7f, 2.8f, -5.84f), new Vector3(WallT - 0.008f, 0.8f, 2.14f), wallMat);
            CreateBox("Header_LobbyArch_Crown", env, new Vector3(-7f, WallH - 0.037f, -5.84f), new Vector3(WallT + 0.020f, 0.074f, 2.14f), _matTrim, collider: false);
            CreateBox("ArchTrim_S", env, new Vector3(-7f, 1.2f, -6.84f), new Vector3(0.31f, 2.4f, 0.08f), _matElevator, collider: false);
            CreateBox("ArchTrim_N", env, new Vector3(-7f, 1.2f, -4.84f), new Vector3(0.31f, 2.4f, 0.08f), _matElevator, collider: false);
            CreateBox("ArchTrim_Top", env, new Vector3(-7f, 2.44f, -5.84f), new Vector3(0.314f, 0.08f, 2.08f), _matElevator, collider: false);

            // Central Glass Atrium Core with brushed-steel corner posts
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

            CreateWallSegment("Wall_RingS_1", env, -7.125f, -4.7f, -7f, true, addAeroStripe: true);
            CreateWallSegment("Wall_RingS_2", env, -3.3f, 4.3f, -7f, true, addAeroStripe: true);
            CreateWallSegment("Wall_RingS_3", env, 5.7f, 14.125f, -7f, true, addAeroStripe: true);
            CreateWallSegment("Wall_S_Div", env, -12f, -7f, 1f, false);
            allDoors.Add(CreateDoor("Door_Suite1", doorsRoot, new Vector3(-4.0f, 0f, -7f), true, 92f));
            allDoors.Add(CreateDoor("Door_Suite2", doorsRoot, new Vector3(5.0f, 0f, -7f), true, 92f));

            CreateWallSegment("Wall_RingN_1", env, -7.125f, -2.7f, 7f, true, addAeroStripe: true);
            CreateWallSegment("Wall_RingN_2", env, -1.3f, 5.3f, 7f, true, addAeroStripe: true);
            CreateWallSegment("Wall_RingN_3", env, 6.7f, 14.125f, 7f, true, addAeroStripe: true);
            CreateWallSegment("Wall_N_Div", env, 7f, 12f, 2f, false);
            allDoors.Add(CreateDoor("Door_Suite5", doorsRoot, new Vector3(-2.0f, 0f, 7f), true, 92f));
            allDoors.Add(CreateDoor("Door_Suite6", doorsRoot, new Vector3(6.0f, 0f, 7f), true, 92f));

            CreateWallSegment("Wall_RingE_1", env, -7f, -4.2f, 8f, false, addAeroStripe: true);
            CreateWallSegment("Wall_RingE_2", env, -2.8f, 2.8f, 8f, false, addAeroStripe: true);
            CreateWallSegment("Wall_RingE_3", env, 4.2f, 7f, 8f, false, addAeroStripe: true);
            CreateWallSegment("Wall_E_Div", env, 7.875f, 14.125f, 0f, true);
            allDoors.Add(CreateDoor("Door_Suite3", doorsRoot, new Vector3(8f, 0f, -3.5f), false, 92f));
            allDoors.Add(CreateDoor("Door_Suite4", doorsRoot, new Vector3(8f, 0f, 3.5f), false, 92f));

            CreateWallSegment("Wall_WN_1", env, -2f, 3.8f, -7f, false, addAeroStripe: true);
            CreateWallSegment("Wall_WN_2", env, 5.2f, 12f, -7f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_WestStorage", doorsRoot, new Vector3(-7f, 0f, 4.5f), false, 92f));
        }

        private static void AddStandardSpineExitSigns(string prefix, Transform signsRoot, List<ExitSignController> list, float yPos = 2.80f)
        {
            list.Add(BuildExitSign($"ExitSign_{prefix}_EastHall", signsRoot, new Vector3(6.0f, yPos, 1.0f), Quaternion.Euler(0f, 90f, 0f)));
            list.Add(BuildExitSign($"ExitSign_{prefix}_CrossEntry", signsRoot, new Vector3(-2.0f, yPos, 1.0f), Quaternion.Euler(0f, 90f, 0f)));
            list.Add(BuildExitSign($"ExitSign_{prefix}_Spine", signsRoot, new Vector3(-4.0f, yPos, -1.5f), Quaternion.identity));
            list.Add(BuildExitSign($"ExitSign_{prefix}_LobbyArch", signsRoot, new Vector3(-6.0f, 2.66f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            list.Add(BuildExitSign($"ExitSign_{prefix}_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
        }

        private static void AddRingExitSigns(string prefix, Transform signsRoot, List<ExitSignController> list)
        {
            list.Add(BuildExitSign($"ExitSign_{prefix}_EastRing", signsRoot, new Vector3(6.5f, 2.80f, -5.5f), Quaternion.Euler(0f, 90f, 0f)));
            list.Add(BuildExitSign($"ExitSign_{prefix}_NorthRing", signsRoot, new Vector3(1.0f, 2.80f, 5.5f), Quaternion.Euler(0f, 90f, 0f)));
            list.Add(BuildExitSign($"ExitSign_{prefix}_WestRing", signsRoot, new Vector3(-5.0f, 2.80f, -2.5f), Quaternion.identity));
            list.Add(BuildExitSign($"ExitSign_{prefix}_Vestibule", signsRoot, new Vector3(-7.0f, 2.66f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            list.Add(BuildExitSign($"ExitSign_{prefix}_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
        }

        private static void BuildWarmCoffeeMug(Transform parent, Vector3 pos)
        {
            var mug = new GameObject("Prop_WarmCoffeeMug");
            mug.transform.SetParent(parent, false);
            mug.transform.localPosition = pos;

            var cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cup.name = "MugBody";
            cup.transform.SetParent(mug.transform, false);
            cup.transform.localPosition = new Vector3(0f, 0.065f, 0f);
            cup.transform.localScale = new Vector3(0.095f, 0.065f, 0.095f);
            cup.GetComponent<Renderer>().sharedMaterial = _matWarmMug;
            Object.DestroyImmediate(cup.GetComponent<Collider>());

            CreateBox("MugHandle", mug.transform, new Vector3(0.055f, 0.065f, 0f), new Vector3(0.03f, 0.06f, 0.018f), _matWarmMug, collider: false);
            CreateBox("MugCoffeeSurface", mug.transform, new Vector3(0f, 0.125f, 0f), new Vector3(0.072f, 0.008f, 0.072f), _matDoor, collider: false);
        }

        private static GameObject BuildOfficeChair(string name, Transform parent, Vector3 localPos, Quaternion localRot, Material mat, bool collider = true)
        {
            var chair = new GameObject(name);
            chair.transform.SetParent(parent, false);
            chair.transform.localPosition = localPos;
            chair.transform.localRotation = localRot;

            CreateBox("Seat", chair.transform, new Vector3(0f, 0.46f, 0f), new Vector3(0.54f, 0.07f, 0.52f), mat, collider: collider);
            CreateBox("Backrest", chair.transform, new Vector3(0f, 0.78f, -0.23f), new Vector3(0.52f, 0.56f, 0.06f), mat, collider: false);
            CreateBox("Pedestal", chair.transform, new Vector3(0f, 0.23f, 0f), new Vector3(0.08f, 0.44f, 0.08f), _matElevator, collider: false);
            CreateBox("Base_X", chair.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.56f, 0.05f, 0.08f), _matElevator, collider: false);
            CreateBox("Base_Z", chair.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.08f, 0.05f, 0.56f), _matElevator, collider: false);
            return chair;
        }

        private static void BuildStackedChairTower(Transform parent, Vector3 basePos, int count)
        {
            var tower = new GameObject($"StackedChairTower_{basePos.x:F0}_{basePos.z:F0}");
            tower.transform.SetParent(parent, false);
            tower.transform.localPosition = basePos;

            for (int i = 0; i < count; i++)
            {
                float y = i * 0.68f;
                float yaw = i * 27f;
                float tilt = (i % 2 == 0 ? 1f : -1f) * (i * 3.5f);
                BuildOfficeChair($"Chair_{i + 1}", tower.transform, new Vector3(0f, y, 0f), Quaternion.Euler(tilt, yaw, tilt * 0.5f), _matDarkMetalAct2, collider: i == 0);
            }
        }

        private static void BuildMannequinSilhouette(string name, Transform parent, Vector3 localPos, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            CreateBox("Base", go.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.45f, 0.08f, 0.45f), _matDarkMetalAct2, collider: true);
            CreateBox("Pole", go.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.08f, 1.65f, 0.08f), _matDarkMetalAct2, collider: false);
            CreateBox("CoatTorso", go.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.48f, 0.96f, 0.26f), _matMonsterDark, collider: false);
            CreateBox("Shoulders", go.transform, new Vector3(0f, 1.66f, 0f), new Vector3(0.58f, 0.16f, 0.24f), _matMonsterDark, collider: false);
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "HatHead";
            head.transform.SetParent(go.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.88f, 0f);
            head.transform.localScale = new Vector3(0.24f, 0.29f, 0.24f);
            head.GetComponent<Renderer>().sharedMaterial = _matMonsterDark;
            head.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            Object.DestroyImmediate(head.GetComponent<Collider>());
        }

        private static void BuildBloodDecal(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = localPos;
            q.transform.localRotation = localRot;
            q.transform.localScale = scale;
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = _matBloodDecal;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(q.GetComponent<Collider>());
        }

        private static void BuildBloodPrintsStrip(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = localPos;
            q.transform.localRotation = localRot;
            q.transform.localScale = scale;
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = _matBloodPrintsDecal;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(q.GetComponent<Collider>());
        }

        private static DarkAggressiveMonster BuildMonsterMon02(Transform parent, Vector3 startPos, List<Vector3> waypoints, bool teaseOnly, float maxSpeed = 4.65f)
        {
            var go = new GameObject(teaseOnly ? "MON02_DarkAggressive_Tease" : "MON02_DarkAggressive");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = startPos;

            // Elongated uncanny shadowy figure (2.35m tall, pure matte dark silhouette + emissive red eyes, ZERO lights!)
            CreateBox("Leg_L", go.transform, new Vector3(-0.14f, 0.56f, 0f), new Vector3(0.14f, 1.12f, 0.16f), _matMonsterDark, collider: false, castShadows: true);
            CreateBox("Leg_R", go.transform, new Vector3(0.14f, 0.56f, 0f), new Vector3(0.14f, 1.12f, 0.16f), _matMonsterDark, collider: false, castShadows: true);
            CreateBox("Torso", go.transform, new Vector3(0f, 1.50f, 0f), new Vector3(0.52f, 0.86f, 0.26f), _matMonsterDark, collider: false, castShadows: true);
            CreateBox("Arm_L", go.transform, new Vector3(-0.34f, 1.24f, 0.04f), new Vector3(0.12f, 1.18f, 0.12f), _matMonsterDark, collider: false, castShadows: true);
            CreateBox("Arm_R", go.transform, new Vector3(0.34f, 1.24f, 0.04f), new Vector3(0.12f, 1.18f, 0.12f), _matMonsterDark, collider: false, castShadows: true);

            var headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(go.transform, false);
            headPivot.localPosition = new Vector3(0f, 2.02f, 0f);
            CreateBox("HeadMesh", headPivot, new Vector3(0f, 0.12f, 0f), new Vector3(0.28f, 0.36f, 0.28f), _matMonsterDark, collider: false, castShadows: true);
            var eyeL = CreateBox("Eye_L", headPivot, new Vector3(-0.07f, 0.15f, 0.146f), new Vector3(0.055f, 0.024f, 0.014f), _matMonsterEye, collider: false, castShadows: false);
            var eyeR = CreateBox("Eye_R", headPivot, new Vector3(0.07f, 0.15f, 0.146f), new Vector3(0.055f, 0.024f, 0.014f), _matMonsterEye, collider: false, castShadows: false);

            var mon = go.AddComponent<DarkAggressiveMonster>();
            mon.Configure(waypoints, headPivot, eyeL.GetComponent<Renderer>(), eyeR.GetComponent<Renderer>(), teaseOnly, maxSpeed);
            return mon;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Bespoke floor builders for Floor 4 (Act 1 Closer) and Act 2 (Floors 5–9 + Fake-Return Brick Lobby).
    /// MANDATORY PATCH #4: ZERO reused floor shells — every floor has its own distinct architectural topology:
    /// - Floor 4: Records Library (3 Parallel Aisle Stacks + 3 East Microfilm Vaults)
    /// - Floor 5: Tall Narrow Zig-Zag S-Corridor (3.70m walls, 2.72m doors, Wrong Proportions)
    /// - Floor 6: H-Shaped Twin Wings + Central Glass Skybridge (Chair Towers + Green Flicker + Blood Closet)
    /// - Floor 7: Staggered Concrete Pillar Shadow Hall + 6 Perimeter Alcoves (Mannequins + MON-02)
    /// - Floor 8: Grand Central Foyer + Twin Giant Conference Pavilions (Upside-Down Ceiling + Relocating Switch)
    /// - Floor 9: 30m 3-Stage West->East Progressive Collapse Gauntlet (Clean -> Uncanny -> Blood-Stained Ruin)
    /// - Floor 9B: Fake-Return Hotel Lobby (Main Glass Exit seals into SOLID BRICKS!)
    /// </summary>
    public static partial class GreyboxCoreLoopBuilder
    {
        // Temporarily hold off spawning MON-02 so Act 2 focuses purely on room dread, lighting & ambience horror.
        // Flip back to true whenever ready to re-introduce monsters.
        private static readonly bool SpawnMonstersInAct2 = false;

        // =========================================================================
        // HELPER: Reusable West Elevator & Locked Stairs Anchor Wall (ONLY anchor shared!)
        // =========================================================================
        private static void BuildWestElevatorAnchorWall(Transform env, float zMin, float zMax, float wallH, bool addAeroStripe, Material wallOverride = null)
        {
            Material wallMat = wallOverride != null ? wallOverride : (_activeWallMat != null ? _activeWallMat : _matWall);
            CreateWallSegment("Wall_West_S", env, zMin, -7.0f, -14f, false, addAeroStripe: addAeroStripe, wallOverride: wallMat);
            CreateWallSegment("Wall_West_Mid", env, -5.0f, -3.8f, -14f, false, wallOverride: wallMat);
            CreateWallSegment("Wall_West_N", env, -2.4f, zMax, -14f, false, addAeroStripe: addAeroStripe, wallOverride: wallMat);

            float elevHeadH = Mathf.Max(0.4f, wallH - 2.4f);
            float stairHeadH = Mathf.Max(0.4f, wallH - 2.3f);
            CreateBox("Header_Elevator", env, new Vector3(-14f, 2.4f + elevHeadH * 0.5f, -6.0f), new Vector3(WallT - 0.008f, elevHeadH, 2.04f), wallMat);
            CreateBox("Header_Elevator_Crown", env, new Vector3(-14f, wallH - 0.037f, -6.0f), new Vector3(WallT + 0.020f, 0.074f, 2.04f), _matTrim, collider: false);
            CreateBox("Header_Stairs", env, new Vector3(-14f, 2.3f + stairHeadH * 0.5f, -3.1f), new Vector3(WallT - 0.008f, stairHeadH, 1.44f), wallMat);
            CreateBox("Header_Stairs_Crown", env, new Vector3(-14f, wallH - 0.037f, -3.1f), new Vector3(WallT + 0.020f, 0.074f, 1.44f), _matTrim, collider: false);
            BuildLockedExitStairs(env);
        }

        // Helper for a clean brushed-steel archway with ZERO underside Z-fighting (bottom 7mm below Header!)
        private static void BuildArchwayZ(Transform env, string name, float xCoord, float zCenter, float openingWidth, float wallH, Material wallOverride = null)
        {
            Material wallMat = wallOverride != null ? wallOverride : (_activeWallMat != null ? _activeWallMat : _matWall);
            float headH = Mathf.Max(0.4f, wallH - 2.4f);
            CreateBox($"Header_{name}", env, new Vector3(xCoord, 2.4f + headH * 0.5f, zCenter), new Vector3(WallT - 0.008f, headH, openingWidth + 0.04f), wallMat);
            CreateBox($"Header_{name}_Crown", env, new Vector3(xCoord, wallH - 0.037f, zCenter), new Vector3(WallT + 0.020f, 0.074f, openingWidth + 0.04f), _matTrim, collider: false);
            float half = openingWidth * 0.5f - 0.02f;
            CreateBox($"ArchTrim_{name}_S", env, new Vector3(xCoord, 1.2f, zCenter - half), new Vector3(0.31f, 2.4f, 0.08f), _matElevator, collider: false);
            CreateBox($"ArchTrim_{name}_N", env, new Vector3(xCoord, 1.2f, zCenter + half), new Vector3(0.31f, 2.4f, 0.08f), _matElevator, collider: false);
            CreateBox($"ArchTrim_{name}_Top", env, new Vector3(xCoord, 2.435f, zCenter), new Vector3(0.316f, 0.084f, openingWidth + 0.04f), _matElevator, collider: false);
        }

        // =========================================================================
        // PREFAB 4: FLOOR 4 (Act 1 Closer) — BESPOKE RECORDS LIBRARY (Parallel Stacks!)
        // 3 long parallel West-East archive aisles + 3 enclosed East Microfilm Vaults + Return Chair.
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

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matFloor);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, WallH + 0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matCeiling);

            BuildWestElevatorAnchorWall(env, -10f, 12f, WallH, addAeroStripe: true);
            CreateWallSegment("Wall_East", env, -10f, 12f, 14f, false);
            CreateWallSegment("Wall_South_W", env, -14.125f, -4f, -10f, true, addAeroStripe: true);
            CreateWindowWall("Window_South_Lib", env, moonRoot, new Vector3(-1f, 0f, -10f), 6.0f, true, Vector3.forward, allMoonLights);
            CreateWallSegment("Wall_South_E", env, 2f, 14.125f, -10f, true);
            CreateWallSegment("Wall_North_W", env, -14.125f, -4f, 12f, true);
            CreateWindowWall("Window_North_Lib", env, moonRoot, new Vector3(-1f, 0f, 12f), 6.0f, true, Vector3.back, allMoonLights);
            CreateWallSegment("Wall_North_E", env, 2f, 14.125f, 12f, true);

            // West Library Gallery Divider (X = -8) with 3 wide brushed-steel arches leading into the 3 Parallel Stacks!
            CreateWallSegment("Wall_LibW_1", env, -10f, -7.1f, -8f, false, addAeroStripe: true);
            BuildArchwayZ(env, "LibArch_S", -8f, -6.0f, 2.2f, WallH);
            CreateWallSegment("Wall_LibW_2", env, -4.9f, -0.1f, -8f, false, addAeroStripe: true);
            BuildArchwayZ(env, "LibArch_Mid", -8f, 1.0f, 2.2f, WallH);
            CreateWallSegment("Wall_LibW_3", env, 2.1f, 6.9f, -8f, false, addAeroStripe: true);
            BuildArchwayZ(env, "LibArch_N", -8f, 8.0f, 2.2f, WallH);
            CreateWallSegment("Wall_LibW_4", env, 9.1f, 12f, -8f, false, addAeroStripe: true);

            // 2 Long Floor-to-Ceiling Parallel Stack Dividers (Z = -2.5 & Z = +4.5, X = -5.0 .. +7.0) creating 3 long library corridors!
            CreateWallSegment("Wall_StackDiv_S", env, -5.0f, 7.0f, -2.5f, true, addAeroStripe: true);
            CreateWallSegment("Wall_StackDiv_N", env, -5.0f, 7.0f, 4.5f, true, addAeroStripe: true);

            // 3 Enclosed East Microfilm Vaults (X = +10 .. +14) with doors along East Cross-Aisle (X = +7..+10)
            CreateWallSegment("Wall_VaultE_1", env, -10f, -6.7f, 10f, false, addAeroStripe: true);
            CreateWallSegment("Wall_VaultE_2", env, -5.3f, 0.3f, 10f, false, addAeroStripe: true);
            CreateWallSegment("Wall_VaultE_3", env, 1.7f, 7.3f, 10f, false, addAeroStripe: true);
            CreateWallSegment("Wall_VaultE_4", env, 8.7f, 12f, 10f, false, addAeroStripe: true);
            CreateWallSegment("Wall_VaultDiv_1", env, 9.875f, 14.125f, -2.5f, true);
            CreateWallSegment("Wall_VaultDiv_2", env, 9.875f, 14.125f, 4.5f, true);
            allDoors.Add(CreateDoor("Door_Vault_S", doorsRoot, new Vector3(10f, 0f, -6.0f), false, 92f));
            allDoors.Add(CreateDoor("Door_Vault_Mid", doorsRoot, new Vector3(10f, 0f, 1.0f), false, 92f));
            allDoors.Add(CreateDoor("Door_Vault_N", doorsRoot, new Vector3(10f, 0f, 8.0f), false, 92f));

            // Dense neat archive shelving lining all 3 parallel library aisles (2.4m modules leave wide 1.8m wall bays!)
            for (int i = 0; i < 3; i++)
            {
                float sx = -3.2f + i * 4.2f;
                CreateBox($"Shelf_S_{i + 1}", propsRoot, new Vector3(sx, 1.15f, -3.15f), new Vector3(2.4f, 2.3f, 0.65f), _matProp);
                CreateBox($"Shelf_M1_{i + 1}", propsRoot, new Vector3(sx, 1.15f, -1.85f), new Vector3(2.4f, 2.3f, 0.65f), _matProp);
                CreateBox($"Shelf_M2_{i + 1}", propsRoot, new Vector3(sx, 1.15f, 3.85f), new Vector3(2.4f, 2.3f, 0.65f), _matTrim);
                CreateBox($"Shelf_N_{i + 1}", propsRoot, new Vector3(sx, 1.15f, 5.15f), new Vector3(2.4f, 2.3f, 0.65f), _matProp);
            }
            CreateBox("FoyerCatalogDesk", propsRoot, new Vector3(-11.2f, 0.48f, 6.5f), new Vector3(2.2f, 0.96f, 4.2f), _matWall);
            CreateBox("VaultTable_S", propsRoot, new Vector3(13.0f, 0.44f, -6.0f), new Vector3(1.5f, 0.88f, 2.6f), _matProp);
            CreateBox("VaultTable_M", propsRoot, new Vector3(13.0f, 0.44f, 1.0f), new Vector3(1.5f, 0.88f, 2.6f), _matProp);
            CreateBox("VaultTable_N", propsRoot, new Vector3(13.0f, 0.44f, 8.0f), new Vector3(1.5f, 0.88f, 2.6f), _matProp);

            // Floor 4 Option B Signature: 1 chair silently manifests facing the elevator door on return!
            var returnChair = BuildOfficeChair("UncannyReturnChair", propsRoot, new Vector3(-11.4f, 0f, -6.0f), Quaternion.Euler(0f, -90f, 0f), _matTrim);
            root.AddComponent<DynamicReturnProp>().Configure(returnChair, requiredSwitches: 5, safeDistance: 8.5f);

            // 8 Zones & Switches — EVERY switch mounted on wide-open unobstructed walls (zero shelves or tables blocking!)
            allSwitches.Add(BuildZoneAndSwitch("South Stacks", zonesRoot, switchesRoot, new[] { new Vector3(-3.0f, 3.08f, -6.2f), new Vector3(3.5f, 3.08f, -6.2f) }, new Vector3(-4.8f, 1.45f, -9.82f), Quaternion.identity));
            allSwitches.Add(BuildZoneAndSwitch("Center Stacks", zonesRoot, switchesRoot, new[] { new Vector3(-3.0f, 3.08f, 1.0f), new Vector3(3.5f, 3.08f, 1.0f) }, new Vector3(3.1f, 1.45f, 4.32f), Quaternion.Euler(0f, 180f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("North Stacks", zonesRoot, switchesRoot, new[] { new Vector3(-3.0f, 3.08f, 8.2f), new Vector3(3.5f, 3.08f, 8.2f) }, new Vector3(3.2f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Vault South", zonesRoot, switchesRoot, new[] { new Vector3(12.0f, 3.08f, -6.2f) }, new Vector3(10.18f, 1.45f, -4.4f), Quaternion.Euler(0f, 90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Vault Center", zonesRoot, switchesRoot, new[] { new Vector3(12.0f, 3.08f, 1.0f) }, new Vector3(10.18f, 1.45f, 2.6f), Quaternion.Euler(0f, 90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("Vault North", zonesRoot, switchesRoot, new[] { new Vector3(12.0f, 3.08f, 8.2f) }, new Vector3(10.18f, 1.45f, 9.6f), Quaternion.Euler(0f, 90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("West Gallery", zonesRoot, switchesRoot, new[] { new Vector3(-11.0f, 3.08f, -6.0f), new Vector3(-11.0f, 3.08f, 1.0f), new Vector3(-11.0f, 3.08f, 8.0f) }, new Vector3(-13.82f, 1.45f, 9.8f), Quaternion.Euler(0f, 90f, 0f)));
            allSwitches.Add(BuildZoneAndSwitch("East Crossway", zonesRoot, switchesRoot, new[] { new Vector3(8.5f, 3.08f, -6.0f), new Vector3(8.5f, 3.08f, 1.0f), new Vector3(8.5f, 3.08f, 8.0f) }, new Vector3(9.82f, 1.45f, -9.0f), Quaternion.Euler(0f, -90f, 0f)));

            // 2 Fog Vents at both ends of the East Cross-Aisle (door-free walls!)
            allVents.Add(BuildFogVent("FogVent_F4_NorthCross", ventsRoot, new Vector3(8.5f, 2.25f, 11.84f), Quaternion.Euler(0f, 180f, 0f)));
            allVents.Add(BuildFogVent("FogVent_F4_SouthCross", ventsRoot, new Vector3(8.5f, 2.25f, -9.84f), Quaternion.identity));

            allExitSigns.Add(BuildExitSign("ExitSign_F4_AisleN", signsRoot, new Vector3(0f, 2.80f, 8.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F4_AisleM", signsRoot, new Vector3(0f, 2.80f, 1.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F4_AisleS", signsRoot, new Vector3(0f, 2.80f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F4_WestN", signsRoot, new Vector3(-11.0f, 2.80f, 2.0f), Quaternion.identity));
            allExitSigns.Add(BuildExitSign("ExitSign_F4_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_04.prefab");
        }

        // =========================================================================
        // PREFAB 5: FLOOR 5 (Act 2 Opener) — BESPOKE TALL ZIG-ZAG "S-CORRIDOR" (3.70m!)
        // Wrong proportions (3.70m walls, 2.72m tall doors), winding S-bend corridor,
        // desks shoved flat facing solid walls, blood stain beside far switch!
        // =========================================================================
        private static GameObject BuildAndSaveFloor5Prefab()
        {
            const float TallH = 3.70f;
            const float TallDoorH = 2.72f;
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

            // Act 2 uses weathered dirty stone tiles (Tiles141) — stark contrast from clean Act 1!
            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matTilesDirtyAct2);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, TallH + 0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matCeilingAct2);

            BuildWestElevatorAnchorWall(env, -10f, 12f, TallH, addAeroStripe: true);
            CreateWallSegment("Wall_East", env, -10f, 12f, 14f, false);
            CreateWallSegment("Wall_South", env, -14.125f, 14.125f, -10f, true, addAeroStripe: true);
            CreateWallSegment("Wall_North_W", env, -14.125f, 4f, 12f, true);
            CreateWindowWall("Window_North_F5", env, moonRoot, new Vector3(6.5f, 0f, 12f), 5.0f, true, Vector3.back, allMoonLights);
            CreateWallSegment("Wall_North_E", env, 9f, 14.125f, 12f, true);

            // UNIQUE S-BEND ZIG-ZAG CORRIDOR:
            // Long divider 1 at Z = -3.0 (from X = -14.125 .. +9.0 -> forces full walk East to X=+9..+14 to turn North!)
            CreateWallSegment("Wall_ZigZag_1", env, -14.125f, 9.0f, -3.0f, true, addAeroStripe: true);
            // Long divider 2 at Z = +4.5 (from X = -8.5 .. +14.125 -> forces full walk BACK WEST to X=-14..-8.5 to turn North!)
            CreateWallSegment("Wall_ZigZag_2", env, -8.5f, 14.125f, 4.5f, true, addAeroStripe: true);

            // Tall uncanny partition rooms branching off the S-bend (with 2.72m over-tall doors!)
            // South Pocket Room (X=-4..+4, Z=-10..-6.2)
            CreateWallSegment("Wall_SouthRoom_W", env, -10f, -6.2f, -4f, false);
            CreateWallSegment("Wall_SouthRoom_E", env, -10f, -6.2f, 4f, false);
            CreateWallSegment("Wall_SouthRoom_N1", env, -4.125f, -0.7f, -6.2f, true, addAeroStripe: true);
            CreateWallSegment("Wall_SouthRoom_N2", env, 0.7f, 4.125f, -6.2f, true, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F5_SouthPocket", doorsRoot, new Vector3(0f, 0f, -6.2f), true, 92f, TallDoorH));

            // Middle Wing Side Office (X=+1..+8, Z=-3.0..+1.0)
            CreateWallSegment("Wall_MidOffice_W", env, -3.0f, 1.0f, 1f, false);
            CreateWallSegment("Wall_MidOffice_E", env, -3.0f, 1.0f, 8f, false);
            CreateWallSegment("Wall_MidOffice_N1", env, 0.875f, 3.8f, 1.0f, true, addAeroStripe: true);
            CreateWallSegment("Wall_MidOffice_N2", env, 5.2f, 8.125f, 1.0f, true, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F5_MidOffice", doorsRoot, new Vector3(4.5f, 0f, 1.0f), true, 92f, TallDoorH));

            // North-East Dead-End Room (X=+5..+14, Z=+4.5..+12)
            CreateWallSegment("Wall_NEOffice_W1", env, 4.5f, 7.5f, 5f, false, addAeroStripe: true);
            CreateWallSegment("Wall_NEOffice_W2", env, 8.9f, 12f, 5f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F5_NEOffice", doorsRoot, new Vector3(5f, 0f, 8.2f), false, 92f, TallDoorH));

            // Uncanny Wrong-Proportion props: real Oak/White desks + PC sets shoved flush facing solid walls + unnaturally tall skinny cabinets!
            SpawnWorkstation("WallFacingDesk_S", propsRoot, new Vector3(0f, 0f, -9.45f), 0f, withChair: false, includeTower: true);
            BuildOfficeChair("WallFacingChair_S", propsRoot, new Vector3(0f, 0f, -8.55f), Quaternion.Euler(0f, 180f, 0f), _matDarkMetalAct2);
            SpawnWorkstation("WallFacingDesk_M", propsRoot, new Vector3(4.5f, 0f, -2.45f), 0f, withChair: false, includeTower: true);
            BuildOfficeChair("WallFacingChair_M", propsRoot, new Vector3(4.5f, 0f, -1.55f), Quaternion.Euler(0f, 180f, 0f), _matDarkMetalAct2);
            SpawnWorkstation("WallFacingDesk_N", propsRoot, new Vector3(13.45f, 0f, 8.2f), -90f, withChair: false, includeTower: true);
            BuildOfficeChair("WallFacingChair_N", propsRoot, new Vector3(12.55f, 0f, 8.2f), Quaternion.Euler(0f, 90f, 0f), _matDarkMetalAct2);
            CreateBox("TallCabinet_1", propsRoot, new Vector3(13.2f, 1.72f, -6.5f), new Vector3(0.7f, 3.44f, 1.1f), _matDarkMetalAct2);
            CreateBox("TallCabinet_2", propsRoot, new Vector3(-13.2f, 1.72f, 8.5f), new Vector3(0.7f, 3.44f, 1.1f), _matDarkMetalAct2);

            // Dried blood stain right beside the NE Office switch!
            BuildBloodDecal("BloodStain_F5_Switch", propsRoot, new Vector3(13.84f, 1.42f, 6.2f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.1f, 0.95f, 1f));
            BuildBloodDecal("BloodStain_F5_Floor", propsRoot, new Vector3(13.0f, 0.008f, 6.3f), Quaternion.Euler(90f, 18f, 0f), new Vector3(1.2f, 1.0f, 1f));

            float ly = TallH - 0.12f;
            allSwitches.Add(BuildZoneAndSwitch("South Leg", zonesRoot, switchesRoot, new[] { new Vector3(-9.5f, ly, -6.0f), new Vector3(-3.0f, ly, -4.6f), new Vector3(5.0f, ly, -4.6f) }, new Vector3(7.5f, 1.45f, -3.18f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("South Pocket", zonesRoot, switchesRoot, new[] { new Vector3(0f, ly, -8.0f) }, new Vector3(3.82f, 1.45f, -8.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("East Bend", zonesRoot, switchesRoot, new[] { new Vector3(11.5f, ly, -6.0f), new Vector3(11.5f, ly, 1.0f) }, new Vector3(13.82f, 1.45f, -2.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("Mid Pocket", zonesRoot, switchesRoot, new[] { new Vector3(4.5f, ly, -1.0f) }, new Vector3(7.82f, 1.45f, -1.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("Middle Leg", zonesRoot, switchesRoot, new[] { new Vector3(4.5f, ly, 2.8f), new Vector3(-3.5f, ly, 1.0f) }, new Vector3(-4.0f, 1.45f, -2.82f), Quaternion.identity, ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("West Turn", zonesRoot, switchesRoot, new[] { new Vector3(-11.0f, ly, 1.0f), new Vector3(-11.0f, ly, 8.0f) }, new Vector3(-13.82f, 1.45f, 10.2f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("North Leg", zonesRoot, switchesRoot, new[] { new Vector3(-4.0f, ly, 8.2f), new Vector3(2.0f, ly, 8.2f) }, new Vector3(0.0f, 1.45f, 4.68f), Quaternion.identity, ArtPalette.LightUncannyDim, 14.5f));
            allSwitches.Add(BuildZoneAndSwitch("Far NE Room", zonesRoot, switchesRoot, new[] { new Vector3(9.5f, ly, 8.2f) }, new Vector3(13.82f, 1.45f, 6.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14.5f));

            allVents.Add(BuildFogVent("FogVent_F5_NorthEnd", ventsRoot, new Vector3(13.84f, 2.50f, 10.0f), Quaternion.Euler(0f, -90f, 0f)));
            allVents.Add(BuildFogVent("FogVent_F5_MidWest", ventsRoot, new Vector3(-13.84f, 2.50f, 0.5f), Quaternion.Euler(0f, 90f, 0f)));

            allExitSigns.Add(BuildExitSign("ExitSign_F5_North", signsRoot, new Vector3(-2.0f, 3.05f, 8.2f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F5_WestBend", signsRoot, new Vector3(-11.0f, 3.05f, 4.5f), Quaternion.identity));
            allExitSigns.Add(BuildExitSign("ExitSign_F5_Mid", signsRoot, new Vector3(2.0f, 3.05f, 2.8f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F5_EastBend", signsRoot, new Vector3(11.5f, 3.05f, -3.0f), Quaternion.identity));
            allExitSigns.Add(BuildExitSign("ExitSign_F5_Elevator", signsRoot, new Vector3(-13.6f, 2.75f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_05.prefab");
        }

        // =========================================================================
        // PREFAB 6: FLOOR 6 (Act 2) — BESPOKE H-SHAPED TWIN WINGS + GLASS SKYBRIDGE!
        // West Wing & East Wing joined by central glass corridor flanking 2 dark lightwells
        // with towering chair stacks, flickering green lights, blood-drag closet & MON-02 tease!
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

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 0f), new Vector3(28.36f, 0.2f, 24.5f), _matFloorAct2);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, WallH + 0.1f, 0f), new Vector3(28.36f, 0.2f, 24.5f), _matCeilingAct2);

            BuildWestElevatorAnchorWall(env, -12f, 12f, WallH, addAeroStripe: true);
            CreateWallSegment("Wall_East", env, -12f, 12f, 14f, false);
            CreateWallSegment("Wall_South", env, -14.125f, 14.125f, -12f, true);
            CreateWallSegment("Wall_North", env, -14.125f, 14.125f, 12f, true);

            // H-SHAPE: West Wing (X=-14..-4) | Central Glass Skybridge (X=-4..+4, Z=-2.5..+2.5) | East Wing (X=+4..+14)
            // Walls sealing North & South Lightwells (X=-4..+4, Z=+2.5..+12 & Z=-12..-2.5) with glass partitions facing skybridge!
            CreateWallSegment("Wall_WestWing_E_S", env, -12f, -2.5f, -4f, false, addAeroStripe: true);
            CreateWallSegment("Wall_WestWing_E_N", env, 2.5f, 12f, -4f, false, addAeroStripe: true);
            CreateWallSegment("Wall_EastWing_W_S", env, -12f, -2.5f, 4f, false, addAeroStripe: true);
            CreateWallSegment("Wall_EastWing_W_N", env, 2.5f, 12f, 4f, false, addAeroStripe: true);

            CreateInteriorGlassPartition("Skybridge_Glass_S", env, new Vector3(0f, 0f, -2.5f), 8.0f, true);
            CreateInteriorGlassPartition("Skybridge_Glass_N", env, new Vector3(0f, 0f, 2.5f), 8.0f, true);
            CreateBox("BridgePost_SW", env, new Vector3(-4f, WallH * 0.5f, -2.5f), new Vector3(0.30f, WallH, 0.30f), _matElevator);
            CreateBox("BridgePost_NW", env, new Vector3(-4f, WallH * 0.5f, 2.5f), new Vector3(0.30f, WallH, 0.30f), _matElevator);
            CreateBox("BridgePost_SE", env, new Vector3(4f, WallH * 0.5f, -2.5f), new Vector3(0.30f, WallH, 0.30f), _matElevator);
            CreateBox("BridgePost_NE", env, new Vector3(4f, WallH * 0.5f, 2.5f), new Vector3(0.30f, WallH, 0.30f), _matElevator);

            // West Wing Sub-Rooms (North Storage Z=+5..+12 & South Alcove Z=-12..-9)
            CreateWallSegment("Wall_WestN_S1", env, -14.125f, -9.7f, 5f, true, addAeroStripe: true);
            CreateWallSegment("Wall_WestN_S2", env, -8.3f, -3.875f, 5f, true, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F6_WestStorage", doorsRoot, new Vector3(-9f, 0f, 5f), true, 92f));

            // East Wing Sub-Rooms (South Office Z=-12..-4.5 & North-East BLOOD-DRAG CLOSET Z=+4.5..+12!)
            CreateWallSegment("Wall_EastS_N1", env, 3.875f, 8.3f, -4.5f, true, addAeroStripe: true);
            CreateWallSegment("Wall_EastS_N2", env, 9.7f, 14.125f, -4.5f, true, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F6_EastSouth", doorsRoot, new Vector3(9f, 0f, -4.5f), true, 92f));

            CreateWallSegment("Wall_EastCloset_S1", env, 3.875f, 8.3f, 4.5f, true, addAeroStripe: true);
            CreateWallSegment("Wall_EastCloset_S2", env, 9.7f, 14.125f, 4.5f, true, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F6_BloodCloset", doorsRoot, new Vector3(9f, 0f, 4.5f), true, 92f));

            // Uncanny Chair Towers standing eerily inside BOTH glass lightwells AND inside East Wing!
            BuildStackedChairTower(propsRoot, new Vector3(0f, 0f, 6.2f), 4);
            BuildStackedChairTower(propsRoot, new Vector3(-1.8f, 0f, -6.5f), 4);
            BuildStackedChairTower(propsRoot, new Vector3(1.8f, 0f, -6.0f), 3);
            BuildStackedChairTower(propsRoot, new Vector3(-10.5f, 0f, 8.8f), 4);
            BuildStackedChairTower(propsRoot, new Vector3(11.5f, 0f, -8.5f), 4);

            // Dried blood drag trail leading straight off the Glass Skybridge into the NE Blood Closet!
            BuildBloodDecal("BloodDrag_F6_1", propsRoot, new Vector3(7.5f, 0.008f, 1.5f), Quaternion.Euler(90f, 25f, 0f), new Vector3(1.5f, 2.4f, 1f));
            BuildBloodDecal("BloodDrag_F6_2", propsRoot, new Vector3(9.0f, 0.008f, 3.6f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.3f, 2.2f, 1f));
            BuildBloodDecal("BloodDrag_F6_3", propsRoot, new Vector3(9.0f, 0.008f, 7.2f), Quaternion.Euler(90f, -10f, 0f), new Vector3(1.6f, 2.6f, 1f));
            BuildBloodDecal("BloodDrag_F6_Wall", propsRoot, new Vector3(9.0f, 1.15f, 11.84f), Quaternion.Euler(0f, 180f, 0f), new Vector3(2.2f, 1.5f, 1f));

            // 8 Zones with flickering sickly green bulbs
            allSwitches.Add(BuildZoneAndSwitch("West Gallery S", zonesRoot, switchesRoot, new[] { new Vector3(-9.5f, 3.08f, -6.5f), new Vector3(-6.5f, 3.08f, -9.5f) }, new Vector3(-4.18f, 1.45f, -9.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 14f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("West Gallery N", zonesRoot, switchesRoot, new[] { new Vector3(-9.0f, 3.08f, 0.0f), new Vector3(-9.0f, 3.08f, 3.2f) }, new Vector3(-13.82f, 1.45f, 2.0f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyGreen, 14f));
            allSwitches.Add(BuildZoneAndSwitch("West Storage", zonesRoot, switchesRoot, new[] { new Vector3(-9.0f, 3.08f, 8.5f) }, new Vector3(-13.82f, 1.45f, 9.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyGreen, 13.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("Glass Skybridge", zonesRoot, switchesRoot, new[] { new Vector3(-1.5f, 3.08f, 0.0f), new Vector3(1.5f, 3.08f, 0.0f) }, new Vector3(4.18f, 1.45f, 3.4f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyGreen, 14f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("East Wing Hub", zonesRoot, switchesRoot, new[] { new Vector3(7.0f, 3.08f, 0.0f), new Vector3(11.5f, 3.08f, 0.0f) }, new Vector3(13.82f, 1.45f, 2.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 14f));
            allSwitches.Add(BuildZoneAndSwitch("East South Hall", zonesRoot, switchesRoot, new[] { new Vector3(7.5f, 3.08f, -8.5f), new Vector3(11.5f, 3.08f, -8.5f) }, new Vector3(13.82f, 1.45f, -10.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 14f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("Blood Closet NE", zonesRoot, switchesRoot, new[] { new Vector3(9.0f, 3.08f, 8.2f) }, new Vector3(13.82f, 1.45f, 9.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 12.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("Lightwell Glow", zonesRoot, switchesRoot, new[] { new Vector3(0f, 3.08f, 6.2f), new Vector3(0f, 3.08f, -6.5f) }, new Vector3(4.18f, 1.45f, -3.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyGreen, 13f));

            // MON-02 Distant Tease (held off while focusing on pure room & ambience scariness)
            if (SpawnMonstersInAct2)
                BuildMonsterMon02(root.transform, new Vector3(8.5f, 0f, 0.0f), new List<Vector3> { new(8.5f, 0f, 0f), new(8.5f, 0f, -3.2f) }, teaseOnly: true);

            allVents.Add(BuildFogVent("FogVent_F6_EastHub", ventsRoot, new Vector3(13.84f, 2.25f, 0.0f), Quaternion.Euler(0f, -90f, 0f)));
            allVents.Add(BuildFogVent("FogVent_F6_EastSouth", ventsRoot, new Vector3(13.84f, 2.25f, -8.0f), Quaternion.Euler(0f, -90f, 0f)));

            allExitSigns.Add(BuildExitSign("ExitSign_F6_EastHub", signsRoot, new Vector3(7.0f, 2.80f, 0.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F6_Bridge", signsRoot, new Vector3(0.0f, 2.80f, 0.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F6_West", signsRoot, new Vector3(-9.0f, 2.80f, -2.0f), Quaternion.identity));
            allExitSigns.Add(BuildExitSign("ExitSign_F6_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_06.prefab");
        }

        // =========================================================================
        // PREFAB 7: FLOOR 7 (Act 2) — BESPOKE STAGGERED PILLAR SHADOW HALL + 6 ALCOVES!
        // Open dark concrete hall full of thick staggered columns + 6 enclosed perimeter alcoves
        // filled with mannequin silhouettes + FULL ACTIVE MON-02 stalking between pillars!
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

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 0f), new Vector3(28.36f, 0.2f, 22.5f), _matFloorAct2);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, WallH + 0.1f, 0f), new Vector3(28.36f, 0.2f, 22.5f), _matCeilingAct2);

            BuildWestElevatorAnchorWall(env, -11f, 11f, WallH, addAeroStripe: false);
            CreateWallSegment("Wall_East", env, -11f, 11f, 14f, false);
            CreateWallSegment("Wall_South", env, -14.125f, 14.125f, -11f, true);
            CreateWallSegment("Wall_North", env, -14.125f, 14.125f, 11f, true);

            // 9 Massive Staggered Concrete Columns filling the open Shadow Hall (X=-9..+7, Z=-6..+6)
            Vector3[] pillars =
            {
                new(-8.0f, 1.6f, -4.0f), new(-8.0f, 1.6f, 2.5f),
                new(-3.5f, 1.6f, -1.0f), new(-3.5f, 1.6f, 4.5f),
                new(1.0f, 1.6f, -4.2f),  new(1.0f, 1.6f, 1.8f),
                new(5.5f, 1.6f, -1.5f),  new(5.5f, 1.6f, 4.5f),
                new(-3.5f, 1.6f, -5.2f)
            };
            for (int i = 0; i < pillars.Length; i++)
            {
                CreateBox($"ShadowPillar_{i + 1}", env, pillars[i], new Vector3(1.25f, WallH, 1.25f), _matWallAct2);
                CreateBox($"ShadowPillarBase_{i + 1}", propsRoot, new Vector3(pillars[i].x, 0.08f, pillars[i].z), new Vector3(1.32f, 0.16f, 1.32f), _matTrim, collider: false);
            }

            // 2 North Perimeter Alcoves (Z=+7..+11)
            CreateWallSegment("Wall_NorthAlc_1", env, -14.125f, -9.7f, 7f, true);
            CreateWallSegment("Wall_NorthAlc_2", env, -8.3f, 0.3f, 7f, true);
            CreateWallSegment("Wall_NorthAlc_3", env, 1.7f, 9.125f, 7f, true);
            CreateWallSegment("Wall_NorthAlc_Div", env, 7f, 11f, -4f, false);
            allDoors.Add(CreateDoor("Door_F7_AlcoveNW", doorsRoot, new Vector3(-9f, 0f, 7f), true, 92f));
            allDoors.Add(CreateDoor("Door_F7_AlcoveN", doorsRoot, new Vector3(1f, 0f, 7f), true, 92f));

            // 2 South Perimeter Alcoves (Z=-11..-7)
            CreateWallSegment("Wall_SouthAlc_1", env, -6.125f, -2.7f, -7f, true);
            CreateWallSegment("Wall_SouthAlc_2", env, -1.3f, 4.3f, -7f, true);
            CreateWallSegment("Wall_SouthAlc_3", env, 5.7f, 9.125f, -7f, true);
            CreateWallSegment("Wall_SouthAlc_W", env, -11f, -7f, -6f, false);
            CreateWallSegment("Wall_SouthAlc_Div", env, -11f, -7f, 1.5f, false);
            allDoors.Add(CreateDoor("Door_F7_AlcoveSW", doorsRoot, new Vector3(-2f, 0f, -7f), true, 92f));
            allDoors.Add(CreateDoor("Door_F7_AlcoveSE", doorsRoot, new Vector3(5f, 0f, -7f), true, 92f));

            // 2 East Perimeter Alcoves (X=+9..+14)
            CreateWallSegment("Wall_EastAlc_1", env, -11f, -6.7f, 9f, false);
            CreateWallSegment("Wall_EastAlc_2", env, -5.3f, 3.3f, 9f, false);
            CreateWallSegment("Wall_EastAlc_3", env, 4.7f, 11f, 9f, false);
            CreateWallSegment("Wall_EastAlc_Div", env, 8.875f, 14.125f, -1f, true);
            allDoors.Add(CreateDoor("Door_F7_AlcoveES", doorsRoot, new Vector3(9f, 0f, -6f), false, 92f));
            allDoors.Add(CreateDoor("Door_F7_AlcoveEN", doorsRoot, new Vector3(9f, 0f, 4f), false, 92f));

            // Uncanny humanoid mannequin/coat-rack silhouettes lurking behind columns & inside dark alcoves!
            BuildMannequinSilhouette("Silhouette_Pillar1", propsRoot, new Vector3(-3.5f, 0f, 2.2f), -90f);
            BuildMannequinSilhouette("Silhouette_Pillar2", propsRoot, new Vector3(3.2f, 0f, -3.5f), -45f);
            BuildMannequinSilhouette("Silhouette_AlcNW", propsRoot, new Vector3(-11.5f, 0f, 9.5f), 135f);
            BuildMannequinSilhouette("Silhouette_AlcN", propsRoot, new Vector3(3.5f, 0f, 9.5f), 180f);
            BuildMannequinSilhouette("Silhouette_AlcSE", propsRoot, new Vector3(6.5f, 0f, -9.5f), 20f);
            BuildMannequinSilhouette("Silhouette_AlcEN", propsRoot, new Vector3(12.2f, 0f, 7.2f), -120f);
            BuildMannequinSilhouette("Silhouette_AlcES", propsRoot, new Vector3(12.2f, 0f, -8.2f), -60f);

            // 9 Zones & Switches (6 perimeter alcoves + 3 mounted directly on massive Shadow Pillars!)
            allSwitches.Add(BuildZoneAndSwitch("Pillar Row W", zonesRoot, switchesRoot, new[] { new Vector3(-10.5f, 3.08f, -5.5f), new Vector3(-6.0f, 3.08f, 0.0f) }, new Vector3(-3.5f, 1.45f, -0.32f), Quaternion.identity, ArtPalette.LightUncannyDim, 11.5f));
            allSwitches.Add(BuildZoneAndSwitch("Pillar Row Mid", zonesRoot, switchesRoot, new[] { new Vector3(-1.2f, 3.08f, -3.0f), new Vector3(-1.2f, 3.08f, 3.5f) }, new Vector3(1.0f, 1.45f, 2.48f), Quaternion.identity, ArtPalette.LightUncannyDim, 11.5f));
            allSwitches.Add(BuildZoneAndSwitch("Pillar Row E", zonesRoot, switchesRoot, new[] { new Vector3(3.5f, 3.08f, -2.5f), new Vector3(3.5f, 3.08f, 3.0f), new Vector3(7.5f, 3.08f, 0.0f) }, new Vector3(5.5f, 1.45f, -0.82f), Quaternion.identity, ArtPalette.LightUncannyDim, 11.5f));
            allSwitches.Add(BuildZoneAndSwitch("Alcove NW", zonesRoot, switchesRoot, new[] { new Vector3(-9.0f, 3.08f, 9.0f) }, new Vector3(-13.82f, 1.45f, 9.0f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 11.0f));
            allSwitches.Add(BuildZoneAndSwitch("Alcove North", zonesRoot, switchesRoot, new[] { new Vector3(2.5f, 3.08f, 9.0f) }, new Vector3(8.82f, 1.45f, 9.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 11.0f));
            allSwitches.Add(BuildZoneAndSwitch("Alcove SW", zonesRoot, switchesRoot, new[] { new Vector3(-2.0f, 3.08f, -9.0f) }, new Vector3(-5.82f, 1.45f, -9.0f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 11.0f));
            allSwitches.Add(BuildZoneAndSwitch("Alcove SE", zonesRoot, switchesRoot, new[] { new Vector3(5.0f, 3.08f, -9.0f) }, new Vector3(8.82f, 1.45f, -9.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 11.0f));
            allSwitches.Add(BuildZoneAndSwitch("Alcove East S", zonesRoot, switchesRoot, new[] { new Vector3(11.5f, 3.08f, -6.0f) }, new Vector3(13.82f, 1.45f, -6.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 11.0f));
            allSwitches.Add(BuildZoneAndSwitch("Alcove East N", zonesRoot, switchesRoot, new[] { new Vector3(11.5f, 3.08f, 5.0f) }, new Vector3(13.82f, 1.45f, 5.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 11.0f));

            // FULL ACTIVE MON-02 (held off while focusing on pure room & ambience scariness)
            if (SpawnMonstersInAct2)
                BuildMonsterMon02(root.transform, new Vector3(7.2f, 0f, 0.5f), new List<Vector3>
                {
                    new(7.2f, 0f, 0.5f), new(3.2f, 0f, 4.5f), new(-1.2f, 0f, 1.5f), new(-6.0f, 0f, -1.5f), new(3.2f, 0f, -5.5f)
                }, teaseOnly: false, maxSpeed: 4.45f);

            allVents.Add(BuildFogVent("FogVent_F7_EastCenter", ventsRoot, new Vector3(8.84f, 2.25f, 0.0f), Quaternion.Euler(0f, -90f, 0f)));
            allVents.Add(BuildFogVent("FogVent_F7_NorthWall", ventsRoot, new Vector3(-3.0f, 2.25f, 6.84f), Quaternion.Euler(0f, 180f, 0f)));

            allExitSigns.Add(BuildExitSign("ExitSign_F7_HallE", signsRoot, new Vector3(4.0f, 2.80f, 0.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F7_HallMid", signsRoot, new Vector3(-2.0f, 2.80f, -3.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F7_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_07.prefab");
        }

        // =========================================================================
        // PREFAB 8: FLOOR 8 (Act 2) — BESPOKE TWIN GIANT CONFERENCE PAVILIONS (UPSIDE-DOWN!)
        // Central wide promenade splitting into 2 monumental open Conference Halls (North & South)
        // with giant upside-down tables/chairs & crimson boot prints across the ceiling + Relocating Switch!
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

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 0f), new Vector3(28.36f, 0.2f, 24.5f), _matTilesDirtyAct2);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, WallH + 0.1f, 0f), new Vector3(28.36f, 0.2f, 24.5f), _matCeilingAct2);

            BuildWestElevatorAnchorWall(env, -12f, 12f, WallH, addAeroStripe: true);
            CreateWallSegment("Wall_East", env, -12f, 12f, 14f, false);
            CreateWallSegment("Wall_South_W", env, -14.125f, -2f, -12f, true);
            CreateWindowWall("Window_South_Conf", env, moonRoot, new Vector3(2f, 0f, -12f), 8.0f, true, Vector3.forward, allMoonLights);
            CreateWallSegment("Wall_South_E", env, 6f, 14.125f, -12f, true);
            CreateWallSegment("Wall_North_W", env, -14.125f, -2f, 12f, true);
            CreateWindowWall("Window_North_Conf", env, moonRoot, new Vector3(2f, 0f, 12f), 8.0f, true, Vector3.back, allMoonLights);
            CreateWallSegment("Wall_North_E", env, 6f, 14.125f, 12f, true);

            // Central Grand Promenade (Z=-3..+3, X=-6..+14) framed by glass walls into the Twin Giant Conference Halls!
            // West Entrance Hallway (X=-14..-6) leads up into Central Promenade & West Break Room (Z=+3..+12)
            CreateWallSegment("Wall_WestBreak_S1", env, -14.125f, -10.7f, 3f, true, addAeroStripe: true);
            CreateWallSegment("Wall_WestBreak_S2", env, -9.3f, -5.875f, 3f, true, addAeroStripe: true);
            CreateWallSegment("Wall_WestBreak_E", env, 3f, 12f, -6f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F8_WestBreak", doorsRoot, new Vector3(-10f, 0f, 3f), true, 92f));

            // Giant SOUTH Conference Pavilion (X=-6..+9, Z=-12..-3) with huge glass overlook & 2 entry doors
            CreateWallSegment("Wall_SouthConf_W1", env, -12f, -6.7f, -6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_SouthConf_W2", env, -5.3f, -3f, -6f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F8_SouthConfW", doorsRoot, new Vector3(-6f, 0f, -6f), false, 92f));
            CreateWallSegment("Wall_SouthConf_N1", env, -6.125f, -3.5f, -3f, true, addAeroStripe: true);
            CreateInteriorGlassPartition("Glass_F8_SouthConf", env, new Vector3(0.5f, 0f, -3f), 8.0f, true);
            CreateBox("ConfPost_SW", env, new Vector3(-3.5f, WallH * 0.5f, -3f), new Vector3(0.30f, WallH, 0.30f), _matElevator);
            CreateBox("ConfPost_SE", env, new Vector3(4.5f, WallH * 0.5f, -3f), new Vector3(0.30f, WallH, 0.30f), _matElevator);
            CreateWallSegment("Wall_SouthConf_N2", env, 4.5f, 5.8f, -3f, true);
            CreateWallSegment("Wall_SouthConf_N3", env, 7.2f, 9.125f, -3f, true);
            allDoors.Add(CreateDoor("Door_F8_SouthConfN", doorsRoot, new Vector3(6.5f, 0f, -3f), true, 92f));
            CreateWallSegment("Wall_SouthConf_E", env, -12f, -3f, 9f, false);

            // Giant NORTH Conference Pavilion (X=-6..+9, Z=+3..+12) with huge glass overlook & 2 entry doors
            CreateWallSegment("Wall_NorthConf_S1", env, -6.125f, -3.5f, 3f, true, addAeroStripe: true);
            CreateInteriorGlassPartition("Glass_F8_NorthConf", env, new Vector3(0.5f, 0f, 3f), 8.0f, true);
            CreateBox("ConfPost_NW", env, new Vector3(-3.5f, WallH * 0.5f, 3f), new Vector3(0.30f, WallH, 0.30f), _matElevator);
            CreateBox("ConfPost_NE", env, new Vector3(4.5f, WallH * 0.5f, 3f), new Vector3(0.30f, WallH, 0.30f), _matElevator);
            CreateWallSegment("Wall_NorthConf_S2", env, 4.5f, 5.8f, 3f, true);
            CreateWallSegment("Wall_NorthConf_S3", env, 7.2f, 9.125f, 3f, true);
            allDoors.Add(CreateDoor("Door_F8_NorthConfS", doorsRoot, new Vector3(6.5f, 0f, 3f), true, 92f));
            CreateWallSegment("Wall_NorthConf_E", env, 3f, 12f, 9f, false);

            // East AV Control Suites (X=+9..+14, Z=-12..-3 & Z=+3..+12)
            CreateWallSegment("Wall_EastAV_S1", env, 8.875f, 10.8f, -3f, true);
            CreateWallSegment("Wall_EastAV_S2", env, 12.2f, 14.125f, -3f, true);
            allDoors.Add(CreateDoor("Door_F8_AVSouth", doorsRoot, new Vector3(11.5f, 0f, -3f), true, 92f));
            CreateWallSegment("Wall_EastAV_N1", env, 8.875f, 10.8f, 3f, true);
            CreateWallSegment("Wall_EastAV_N2", env, 12.2f, 14.125f, 3f, true);
            allDoors.Add(CreateDoor("Door_F8_AVNorth", doorsRoot, new Vector3(11.5f, 0f, 3f), true, 92f));

            // UPSIDE-DOWN CENTERPIECE: Monumental conference tables & rows of chairs bolted upside-down to the CEILING!
            CreateBox("CeilingBoardTable_S", propsRoot, new Vector3(1.5f, WallH - 0.44f, -7.5f), new Vector3(7.5f, 0.88f, 2.2f), _matProp, collider: false);
            CreateBox("CeilingBoardTable_N", propsRoot, new Vector3(1.5f, WallH - 0.44f, 7.5f), new Vector3(7.5f, 0.88f, 2.2f), _matProp, collider: false);
            for (int i = 0; i < 4; i++)
            {
                float cx = -1.2f + i * 1.8f;
                BuildOfficeChair($"CeilChair_S1_{i}", propsRoot, new Vector3(cx, WallH, -6.0f), Quaternion.Euler(180f, 0f, 0f), _matDarkMetalAct2, collider: false);
                BuildOfficeChair($"CeilChair_S2_{i}", propsRoot, new Vector3(cx, WallH, -9.0f), Quaternion.Euler(180f, 180f, 0f), _matDarkMetalAct2, collider: false);
                BuildOfficeChair($"CeilChair_N1_{i}", propsRoot, new Vector3(cx, WallH, 6.0f), Quaternion.Euler(180f, 180f, 0f), _matDarkMetalAct2, collider: false);
                BuildOfficeChair($"CeilChair_N2_{i}", propsRoot, new Vector3(cx, WallH, 9.0f), Quaternion.Euler(180f, 0f, 0f), _matDarkMetalAct2, collider: false);
            }
            // Crimson boot footprints walking down the entire Central Promenade ceiling & across both conference ceilings!
            BuildBloodPrintsStrip("CeilPrints_Promenade", propsRoot, new Vector3(2.0f, WallH - 0.015f, 0.0f), Quaternion.Euler(-90f, 90f, 0f), new Vector3(1.2f, 14.0f, 1f));
            BuildBloodPrintsStrip("CeilPrints_ConfS", propsRoot, new Vector3(1.5f, WallH - 0.015f, -4.5f), Quaternion.Euler(-90f, 90f, 0f), new Vector3(1.1f, 8.0f, 1f));
            BuildBloodPrintsStrip("CeilPrints_ConfN", propsRoot, new Vector3(1.5f, WallH - 0.015f, 4.5f), Quaternion.Euler(-90f, -90f, 0f), new Vector3(1.1f, 8.0f, 1f));

            // 8 Zones & Switches + Relocating Switch (NAR-A2-01!) that jumps from Promenade West to Far East Wall!
            allSwitches.Add(BuildZoneAndSwitch("South Pavilion W", zonesRoot, switchesRoot, new[] { new Vector3(-2.0f, 3.08f, -7.5f) }, new Vector3(-5.82f, 1.45f, -9.8f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("South Pavilion E", zonesRoot, switchesRoot, new[] { new Vector3(5.0f, 3.08f, -7.5f) }, new Vector3(8.82f, 1.45f, -7.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("North Pavilion W", zonesRoot, switchesRoot, new[] { new Vector3(-2.0f, 3.08f, 7.5f) }, new Vector3(-5.82f, 1.45f, 7.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("North Pavilion E", zonesRoot, switchesRoot, new[] { new Vector3(5.0f, 3.08f, 7.5f) }, new Vector3(8.82f, 1.45f, 7.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("West Breakroom", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, 3.08f, 7.5f) }, new Vector3(-13.82f, 1.45f, 7.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("AV Suite South", zonesRoot, switchesRoot, new[] { new Vector3(11.5f, 3.08f, -7.5f) }, new Vector3(13.82f, 1.45f, -7.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("AV Suite North", zonesRoot, switchesRoot, new[] { new Vector3(11.5f, 3.08f, 7.5f) }, new Vector3(13.82f, 1.45f, 7.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.5f));

            var movingSw = BuildZoneAndSwitch("Grand Promenade", zonesRoot, switchesRoot,
                new[] { new Vector3(-10.0f, 3.08f, -5.5f), new Vector3(-10.0f, 3.08f, 0.0f), new Vector3(-2.0f, 3.08f, 0.0f), new Vector3(5.0f, 3.08f, 0.0f), new Vector3(11.0f, 3.08f, 0.0f) },
                new Vector3(-4.8f, 1.45f, -2.82f), Quaternion.identity, ArtPalette.LightUncannyDim, 14f, flicker: true);
            movingSw.gameObject.AddComponent<RelocatingLightSwitch>().Configure(new Vector3(13.82f, 1.45f, -1.2f), new Vector3(0f, -90f, 0f), distance: 2.8f, minSw: 3);
            allSwitches.Add(movingSw);

            if (SpawnMonstersInAct2)
                BuildMonsterMon02(root.transform, new Vector3(10.5f, 0f, 0.0f), new List<Vector3>
                {
                    new(10.5f, 0f, 0.0f), new(-8.5f, 0f, 0.0f), new(6.5f, 0f, 0.0f), new(6.5f, 0f, 6.5f), new(6.5f, 0f, -6.5f)
                }, teaseOnly: false, maxSpeed: 4.7f);

            allVents.Add(BuildFogVent("FogVent_F8_PromenadeE", ventsRoot, new Vector3(13.84f, 2.25f, 0.5f), Quaternion.Euler(0f, -90f, 0f)));
            allVents.Add(BuildFogVent("FogVent_F8_ConfNorth", ventsRoot, new Vector3(8.84f, 2.25f, 10.2f), Quaternion.Euler(0f, -90f, 0f)));

            allExitSigns.Add(BuildExitSign("ExitSign_F8_PromE", signsRoot, new Vector3(8.0f, 2.80f, 0.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F8_PromW", signsRoot, new Vector3(-4.0f, 2.80f, 0.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F8_WestTurn", signsRoot, new Vector3(-10.0f, 2.80f, -2.5f), Quaternion.identity));
            allExitSigns.Add(BuildExitSign("ExitSign_F8_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_08.prefab");
        }

        // =========================================================================
        // PREFAB 9: FLOOR 9 (Act 2 Climax) — BESPOKE 30m 3-STAGE PROGRESSIVE COLLAPSE!
        // Zone 1 (West X=-14..-4): Spotless clean Act 1 tiles & white walls!
        // Zone 2 (Mid  X=-4..+6): Narrowing asymmetrical corridor, weathered tiles, stains & flicker!
        // Zone 3 (East X=+6..+16): Total blood-stained damp-concrete ruin, tilted desks & MON-02!
        // =========================================================================
        private static GameObject BuildAndSaveFloor9Prefab()
        {
            UseAct1Theme();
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

            // Single seamless FloorSlab across full 30m footprint (consistent Act 2 weathered tile scale & zero jarring seam!)
            // Progressive Stage 1 -> Stage 2 -> Stage 3 collapse is driven by walls, lighting, blood & twisted props.
            CreateBox("FloorSlab", env, new Vector3(1.06f, -0.1f, 0f), new Vector3(30.36f, 0.2f, 20.5f), _matTilesDirtyAct2);
            CreateBox("CeilingSlab", env, new Vector3(1.06f, WallH + 0.1f, 0f), new Vector3(30.36f, 0.2f, 20.5f), _matCeilingAct2);

            // STAGE 1 (West X=-14..-4) — Spotless Clean Act 1 Corporate Reception!
            BuildWestElevatorAnchorWall(env, -10f, 10f, WallH, addAeroStripe: true, wallOverride: _matWall);
            CreateWallSegment("Wall_S1_South", env, -14.125f, -4.0f, -10f, true, addAeroStripe: true, wallOverride: _matWall);
            CreateWallSegment("Wall_S1_North", env, -14.125f, -4.0f, 10f, true, addAeroStripe: true, wallOverride: _matWall);
            CreateWallSegment("Wall_S1_NorthRoomS1", env, -14.125f, -9.7f, 2.5f, true, addAeroStripe: true, wallOverride: _matWall);
            CreateWallSegment("Wall_S1_NorthRoomS2", env, -8.3f, -3.875f, 2.5f, true, addAeroStripe: true, wallOverride: _matWall);
            allDoors.Add(CreateDoor("Door_F9_CleanOffice", doorsRoot, new Vector3(-9f, 0f, 2.5f), true, 92f));

            // Threshold Wall X=-4 separating Clean Stage 1 from Decaying Stage 2 (2 doors!)
            CreateWallSegment("Wall_Stage12_1", env, -10f, -6.7f, -4f, false, addAeroStripe: true, wallOverride: _matWall);
            CreateWallSegment("Wall_Stage12_2", env, -5.3f, 4.3f, -4f, false, addAeroStripe: true, wallOverride: _matWall);
            CreateWallSegment("Wall_Stage12_3", env, 5.7f, 10f, -4f, false, addAeroStripe: true, wallOverride: _matWall);
            allDoors.Add(CreateDoor("Door_F9_ToStage2_S", doorsRoot, new Vector3(-4f, 0f, -6f), false, 92f));
            allDoors.Add(CreateDoor("Door_F9_ToStage2_N", doorsRoot, new Vector3(-4f, 0f, 5f), false, 92f));

            // STAGE 2 (Center X=-4..+6) — Switch to Decaying Act 2 Plaster & Asymmetric Narrowing!
            UseAct2Theme(WallH);
            CreateWallSegment("Wall_S2_South", env, -4.0f, 6.0f, -10f, true, addAeroStripe: true);
            CreateWallSegment("Wall_S2_North", env, -4.0f, 6.0f, 10f, true, addAeroStripe: true);
            // Asymmetric staggered central divider splitting Stage 2 into tight North & South alleys with a central cross-room
            CreateWallSegment("Wall_S2_MidS", env, -3.88f, 1.5f, -2.5f, true, addAeroStripe: true);
            CreateWallSegment("Wall_S2_MidN", env, 0.5f, 5.88f, 2.5f, true, addAeroStripe: true);
            CreateWallSegment("Wall_S2_Cross1", env, -2.5f, -0.7f, 1.5f, false);
            CreateWallSegment("Wall_S2_Cross2", env, 0.7f, 2.5f, 1.5f, false);
            allDoors.Add(CreateDoor("Door_F9_Stage2Mid", doorsRoot, new Vector3(1.5f, 0f, 0f), false, 92f));

            // Threshold Wall X=+6 separating Stage 2 from Total Collapse Stage 3
            CreateWallSegment("Wall_Stage23_1", env, -10f, -5.7f, 6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_Stage23_2", env, -4.3f, 4.3f, 6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_Stage23_3", env, 5.7f, 10f, 6f, false, addAeroStripe: true);
            allDoors.Add(CreateDoor("Door_F9_ToStage3_S", doorsRoot, new Vector3(6f, 0f, -5f), false, 92f));
            allDoors.Add(CreateDoor("Door_F9_ToStage3_N", doorsRoot, new Vector3(6f, 0f, 5f), false, 92f));

            // STAGE 3 (East X=+6..+16) — Total Uncanny Collapse Hall!
            CreateWallSegment("Wall_S3_South", env, 6.0f, 16.125f, -10f, true);
            CreateWallSegment("Wall_S3_North", env, 6.0f, 16.125f, 10f, true);
            CreateWallSegment("Wall_S3_East", env, -10f, 10f, 16f, false);
            // Collapsed crooked divider + rear dead-end chamber
            CreateWallSegment("Wall_S3_Div1", env, 6.0f, 10.3f, 0f, true);
            CreateWallSegment("Wall_S3_Div2", env, 11.7f, 16.125f, 0f, true);
            allDoors.Add(CreateDoor("Door_F9_Stage3Link", doorsRoot, new Vector3(11f, 0f, 0f), true, 92f));

            // Progressive Dressing: Clean Stage 1 Workstation -> Uncanny Stage 2 -> Full Blood & Collapse Stage 3!
            CreateBox("CleanBench_S1", propsRoot, new Vector3(-9.5f, 0.24f, -8.8f), new Vector3(2.8f, 0.48f, 0.65f), _matTrim);
            SpawnWorkstation("CleanWorkstation_S1", propsRoot, new Vector3(-9.5f, 0f, 6.8f), 180f, withChair: true, includeTower: true);

            BuildBloodDecal("Blood_S2_1", propsRoot, new Vector3(0.5f, 0.008f, -6.0f), Quaternion.Euler(90f, 12f, 0f), new Vector3(1.8f, 1.4f, 1f));
            BuildOfficeChair("TiltedChair_S2", propsRoot, new Vector3(3.8f, 0.25f, 6.2f), Quaternion.Euler(65f, 40f, 15f), _matDarkMetalAct2);

            BuildStackedChairTower(propsRoot, new Vector3(12.2f, 0f, -5.8f), 4);
            BuildStackedChairTower(propsRoot, new Vector3(12.5f, 0f, 5.8f), 4);
            var tiltedDesk = CreateBox("TiltedDesk_S3", propsRoot, new Vector3(9.5f, 0.64f, 6.5f), new Vector3(2.4f, 0.84f, 1.1f), _matProp);
            tiltedDesk.transform.localRotation = Quaternion.Euler(0f, 22f, 18f);
            BuildBloodDecal("Blood_S3_Floor1", propsRoot, new Vector3(10.8f, 0.008f, -4.5f), Quaternion.Euler(90f, -20f, 0f), new Vector3(2.8f, 2.2f, 1f));
            BuildBloodDecal("Blood_S3_WallE", propsRoot, new Vector3(15.84f, 1.45f, 5.0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(2.6f, 1.8f, 1f));
            BuildBloodPrintsStrip("Blood_S3_Ceil", propsRoot, new Vector3(11.0f, WallH - 0.015f, -5.0f), Quaternion.Euler(-90f, 90f, 0f), new Vector3(1.2f, 8.0f, 1f));

            // 9 Zones & Switches (Stage 1: 2 clean -> Stage 2: 3 dimming/flicker -> Stage 3: 4 sickly green collapse!)
            allSwitches.Add(BuildZoneAndSwitch("Stage 1 Foyer", zonesRoot, switchesRoot, new[] { new Vector3(-10.0f, 3.08f, -5.8f), new Vector3(-7.0f, 3.08f, -1.5f) }, new Vector3(-4.18f, 1.45f, -2.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightOffice, 15.5f));
            allSwitches.Add(BuildZoneAndSwitch("Stage 1 Office", zonesRoot, switchesRoot, new[] { new Vector3(-9.0f, 3.08f, 6.2f) }, new Vector3(-13.82f, 1.45f, 6.2f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightOffice, 15.5f));

            allSwitches.Add(BuildZoneAndSwitch("Stage 2 South", zonesRoot, switchesRoot, new[] { new Vector3(0.5f, 3.08f, -6.2f) }, new Vector3(5.82f, 1.45f, -8.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Stage 2 Center", zonesRoot, switchesRoot, new[] { new Vector3(-1.0f, 3.08f, 0.0f), new Vector3(3.8f, 3.08f, 0.0f) }, new Vector3(5.82f, 1.45f, 0.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.0f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("Stage 2 North", zonesRoot, switchesRoot, new[] { new Vector3(0.5f, 3.08f, 6.2f) }, new Vector3(5.82f, 1.45f, 8.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.5f));

            allSwitches.Add(BuildZoneAndSwitch("Stage 3 Ruin SW", zonesRoot, switchesRoot, new[] { new Vector3(8.5f, 3.08f, -5.2f) }, new Vector3(6.18f, 1.45f, -8.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyGreen, 12.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("Stage 3 Ruin SE", zonesRoot, switchesRoot, new[] { new Vector3(13.5f, 3.08f, -5.2f) }, new Vector3(15.82f, 1.45f, -8.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 12.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("Stage 3 Ruin NW", zonesRoot, switchesRoot, new[] { new Vector3(8.5f, 3.08f, 5.2f) }, new Vector3(6.18f, 1.45f, 8.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyGreen, 12.5f));
            allSwitches.Add(BuildZoneAndSwitch("Stage 3 Ruin NE", zonesRoot, switchesRoot, new[] { new Vector3(13.5f, 3.08f, 5.2f) }, new Vector3(15.82f, 1.45f, 8.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 12.0f, flicker: true));

            if (SpawnMonstersInAct2)
                BuildMonsterMon02(root.transform, new Vector3(11.0f, 0f, -5.0f), new List<Vector3>
                {
                    new(11.0f, 0f, -5.0f), new(11.0f, 0f, 5.0f), new(3.5f, 0f, 5.0f), new(3.5f, 0f, -5.5f), new(-2.5f, 0f, -5.5f)
                }, teaseOnly: false, maxSpeed: 4.85f);

            allVents.Add(BuildFogVent("FogVent_F9_EastS", ventsRoot, new Vector3(15.84f, 2.25f, -4.5f), Quaternion.Euler(0f, -90f, 0f)));
            allVents.Add(BuildFogVent("FogVent_F9_EastN", ventsRoot, new Vector3(15.84f, 2.25f, 4.5f), Quaternion.Euler(0f, -90f, 0f)));

            allExitSigns.Add(BuildExitSign("ExitSign_F9_S3", signsRoot, new Vector3(11.0f, 2.80f, -5.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F9_S2", signsRoot, new Vector3(1.0f, 2.80f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F9_S1", signsRoot, new Vector3(-7.0f, 2.80f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F9_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_09.prefab");
        }

        // =========================================================================
        // PREFAB 10: LIVING MORPHING LOBBY? (Act 2 -> Act 3 Transition Setpiece!)
        // Mirrors Hotel Lobby right at the Elevator. Every step away pulls an organic
        // world-space decay wave across walls, floors, ceiling, columns, carpet & trim —
        // transforming clean Hotel architecture into brutalist Act 3 decay!
        // Headless mannequins appear, side windows seal into brick/concrete, HOTEL sign dies,
        // and the East main exit slams into SOLID BRICKS forcing the player back to "?"!
        // =========================================================================
        /// <summary>The lunging mannequin of Act 3 as a plain model: no AI, no dust, hidden. LobbyTurnScare moves it.</summary>
        internal static GameObject BuildLobbyScareFigure(Transform parent)
        {
            var source = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(WeepingAngelSetupBuilder.WeepingAngelPrefabPath);
            var lunge = source != null ? source.transform.Find("Visual_Lunge") : null;
            if (lunge == null) { Debug.LogWarning("[Act2FloorBuilder] Visual_Lunge missing, Lobby? jumpscare has no figure."); return null; }

            var figure = new GameObject("LobbyQ_ScareFigure");
            figure.transform.SetParent(parent, false);
            figure.transform.localScale = Vector3.one * 1.08f;
            var visual = Object.Instantiate(lunge.gameObject, figure.transform, false);
            visual.name = "Visual_Lunge";
            visual.SetActive(true);
            foreach (var r in visual.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var capsule = figure.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.81f, 0f); capsule.radius = 0.16f; capsule.height = 1.62f;
            figure.SetActive(false);
            return figure;
        }

        internal static void AddLobbyScare(GameObject root)
        {
            var scare = root.GetComponent<LobbyTurnScare>();
            if (scare == null) scare = root.AddComponent<LobbyTurnScare>();
            var so = new UnityEditor.SerializedObject(scare);
            so.FindProperty("scareClip").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_LobbyTurnScare.wav");
            so.FindProperty("breathClip").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_LobbyBreath.wav");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject BuildAndSaveFloor9BFakeLobbyPrefab()
        {
            UseAct1Theme();
            var root = new GameObject("Floor_09B_FakeLobby_Layout");
            var env = new GameObject("Environment").transform; env.SetParent(root.transform, false);
            var props = new GameObject("Props").transform; props.SetParent(root.transform, false);
            var horror = new GameObject("HorrorReveals").transform; horror.SetParent(root.transform, false);
            var lights = new GameObject("LobbyLights").transform; lights.SetParent(root.transform, false);
            var moonRoot = new GameObject("Moonlight").transform; moonRoot.SetParent(root.transform, false);
            var moonList = new List<Light>();

            var glassSwapList = new List<GameObject>();
            var brickSwapList = new List<GameObject>();
            var sideGlassList = new List<GameObject>();
            var sideShutterList = new List<GameObject>();
            var midHorrorList = new List<GameObject>();
            var lateHorrorList = new List<GameObject>();
            var twistLights = new List<Light>();
            var fixRenderers = new List<Renderer>();

            CreateBox("FloorSlab", env, new Vector3(-3.91f, -0.1f, -6f), new Vector3(20.42f, 0.2f, 14.6f), _matFloor);
            CreateBox("CeilingSlab", env, new Vector3(-3.91f, WallH + 0.1f, -6f), new Vector3(20.42f, 0.2f, 14.6f), _matCeiling);

            BuildWestElevatorAnchorWall(env, -13f, 1.0f, WallH, addAeroStripe: true);

            CreateWallSegment("Wall_East_S", env, -13f, -10.5f, 6f, false, addAeroStripe: true);
            CreateWallSegment("Wall_East_N", env, -1.5f, 1.0f, 6f, false, addAeroStripe: true);

            var glassGroup = new GameObject("EastMainExit_GlassGroup");
            glassGroup.transform.SetParent(env, false);
            CreateWindowWall("GlassFacade_East_S", glassGroup.transform, moonRoot, new Vector3(6f, 0f, -8.5f), 4.0f, false, Vector3.left, moonList);
            CreateWallSegment("Wall_East_Mid", glassGroup.transform, -6.5f, -5.5f, 6f, false);
            CreateWindowWall("GlassFacade_East_N", glassGroup.transform, moonRoot, new Vector3(6f, 0f, -3.5f), 4.0f, false, Vector3.left, moonList);
            glassSwapList.Add(glassGroup);

            var brickGroup = new GameObject("EastMainExit_BrickSeal");
            brickGroup.transform.SetParent(env, false);
            var matBrickEast = GetOrCreateBrickRevealMaterial("Assets/_Project/Materials/Act3/LobbyMorph/Mat_BrickReveal_East.mat", useEastOrigin: true);
            CreateBox("Wall_BrickSeal_Main", brickGroup.transform, new Vector3(6f, WallH * 0.5f, -6.0f), new Vector3(0.32f, WallH, 9.10f), matBrickEast);
            brickGroup.AddComponent<LockedDoorInteractable>().Configure("Main Exit — Sealed Solid Brick");
            brickSwapList.Add(brickGroup);

            var matBrickSide = GetOrCreateBrickRevealMaterial("Assets/_Project/Materials/Act3/LobbyMorph/Mat_BrickReveal_Side.mat", useEastOrigin: false);
            CreateWallSegment("Wall_South_W", env, -14.125f, -10f, -13f, true, addAeroStripe: true);
            var winSouth = new GameObject("SouthWindow_Glass"); winSouth.transform.SetParent(env, false);
            CreateWindowWall("Window_South_Lobby", winSouth.transform, moonRoot, new Vector3(-7.0f, 0f, -13f), 6.0f, true, Vector3.forward, moonList);
            sideGlassList.Add(winSouth);
            var shutSouth = new GameObject("SouthWindow_BrickSeal"); shutSouth.transform.SetParent(env, false);
            CreateBox("Wall_BrickSeal_South", shutSouth.transform, new Vector3(-7.0f, WallH * 0.5f, -13f), new Vector3(6.12f, WallH, 0.30f), matBrickSide);
            sideShutterList.Add(shutSouth);
            CreateWallSegment("Wall_South_E", env, -4f, 6.125f, -13f, true, addAeroStripe: true);

            CreateWallSegment("Wall_North_W", env, -14.125f, -6f, 1f, true, addAeroStripe: true);
            var winNorth = new GameObject("NorthWindow_Glass"); winNorth.transform.SetParent(env, false);
            CreateWindowWall("Window_North_Lobby", winNorth.transform, moonRoot, new Vector3(-3.0f, 0f, 1f), 6.0f, true, Vector3.back, moonList);
            sideGlassList.Add(winNorth);
            var shutNorth = new GameObject("NorthWindow_BrickSeal"); shutNorth.transform.SetParent(env, false);
            CreateBox("Wall_BrickSeal_North", shutNorth.transform, new Vector3(-3.0f, WallH * 0.5f, 1f), new Vector3(6.12f, WallH, 0.30f), matBrickSide);
            sideShutterList.Add(shutNorth);
            CreateWallSegment("Wall_North_E", env, 0f, 6.125f, 1f, true, addAeroStripe: true);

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

            // Real 3D reusable props (AGENTS.md Patch #5 — NO bare empty box lobby!)
            SpawnWorkstation("LobbyQ_Workstation", props, new Vector3(-7.2f, 0f, -2.55f), 180f);
            BuildOfficeChair("LobbyQ_Chair_S1", props, new Vector3(-8.8f, 0f, -11.4f), Quaternion.Euler(0f, 18f, 0f), _matTrim);
            BuildOfficeChair("LobbyQ_Chair_S2", props, new Vector3(-5.2f, 0f, -11.4f), Quaternion.Euler(0f, -12f, 0f), _matTrim);
            BuildOfficeChair("LobbyQ_Chair_N1", props, new Vector3(2.8f, 0f, -10.8f), Quaternion.Euler(0f, -125f, 0f), _matTrim);

            // Staged headless mannequins:
            // - midGroup (Cols + Desk) ONLY appear AFTER player walks past them (x >= 0.4f) so turning back surprises them!
            // - lateGroup is the figure of the FINAL JUMPSCARE: hidden until the player turns away from the bricks (LobbyTurnScare)
            var midGroup = new GameObject("MidStage_Mannequins");
            midGroup.transform.SetParent(horror, false);
            SpawnMannequin("LobbyQ_Mannequin_ColS", midGroup.transform, new Vector3(-1.3f, 0f, -8.8f), -78f, 0);
            SpawnMannequin("LobbyQ_Mannequin_ColN", midGroup.transform, new Vector3(-1.3f, 0f, -3.2f), -102f, 1);
            SpawnMannequin("LobbyQ_Mannequin_Desk", midGroup.transform, new Vector3(-6.2f, 0f, 0.1f), 180f, 2);
            midHorrorList.Add(midGroup);

            lateHorrorList.Add(BuildLobbyScareFigure(horror));

            var hotelPlate = GameObject.CreatePrimitive(PrimitiveType.Quad);
            hotelPlate.name = "HotelSignPlate";
            hotelPlate.transform.SetParent(props, false);
            hotelPlate.transform.localPosition = new Vector3(-7.2f, 2.35f, 0.80f);
            hotelPlate.transform.localRotation = Quaternion.identity;
            hotelPlate.transform.localScale = new Vector3(2.2f, 0.55f, 1f);
            hotelPlate.GetComponent<Renderer>().sharedMaterial = _matHotelSignFace;
            Object.DestroyImmediate(hotelPlate.GetComponent<Collider>());

            // Swap clean Hotel lobby materials strictly inside Floor_09B_FakeLobby to our real-time
            // world-space morphing PBR materials (clean Hotel -> Act 3 brutalist decay!)
            ApplyLobbyMorphMaterials(root);

            Vector3[] lobbyLights = { new(-11.2f, 3.08f, -6.0f), new(-6.0f, 3.08f, -6.0f), new(-0.5f, 3.08f, -6.0f), new(3.8f, 3.08f, -6.0f), new(-6.0f, 3.08f, -1.6f) };
            for (int i = 0; i < lobbyLights.Length; i++)
            {
                CreateBox($"LobbyFixHousing_{i + 1}", lights, lobbyLights[i] + new Vector3(0f, 0.05f, 0f), new Vector3(1.55f, 0.08f, 0.62f), _matTrim, collider: false);
                var fix = CreateBox($"LobbyFix_{i + 1}", lights, lobbyLights[i], new Vector3(1.40f, 0.06f, 0.48f), _matFixture, collider: false);
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", ArtPalette.LightElevatorCabin);
                mpb.SetColor("_EmissionColor", ArtPalette.LightElevatorCabin * 2.15f);
                var fixRend = fix.GetComponent<Renderer>();
                fixRend.SetPropertyBlock(mpb);
                fixRenderers.Add(fixRend);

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

            var dreadHum = new GameObject("EastDreadDrone");
            dreadHum.transform.SetParent(props, false);
            dreadHum.transform.localPosition = new Vector3(4.5f, 1.6f, -6.0f);
            dreadHum.AddComponent<AmbientHumSource>().Configure(58f, 0.14f, 12f, is3D: true);

            var twist = root.AddComponent<Floor9BrickLobbyTwist>();
            twist.Configure(glassSwapList, brickSwapList, twistLights);
            twist.ConfigureExtended(sideGlassList, sideShutterList, midHorrorList, lateHorrorList, moonList, fixRenderers, hotelPlate);
            AddLobbyScare(root);
            AddLobbyChase(root);

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(null, null, null, null, moonList);
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_09B_FakeLobby.prefab");
        }

        private static void ApplyLobbyMorphMaterials(GameObject root)
        {
            Shader morphShader = Shader.Find("AllOfTheLights/LobbyTransitionMorph");
            if (morphShader == null)
            {
                Debug.LogWarning("[LobbyMorph] Shader AllOfTheLights/LobbyTransitionMorph not found!");
                return;
            }
            EnsureDirectory("Assets/_Project/Materials/Act3/LobbyMorph");

            var mWall = CreateMorphMat(
                "Assets/_Project/Materials/Act3/LobbyMorph/Mat_Morph_LobbyWall.mat", morphShader,
                texA: _tex.PbrAct1Wall.Albedo, normA: _tex.PbrAct1Wall.Normal, colA: ArtPalette.WallSterileWhite, smoothA: 0.05f, metA: 0f, tileA: 0.34f, bumpA: 0.42f,
                texB: _tex.PbrAct2Floor.Albedo, normB: _tex.PbrAct2Floor.Normal, colB: new Color(0.95f, 0.96f, 0.94f), smoothB: 0.11f, metB: 0f, tileB: 0.44f, bumpB: 0.74f,
                edgeTint: new Color(0.36f, 0.10f, 0.07f), edgeDarken: 0.72f);

            var mFloor = CreateMorphMat(
                "Assets/_Project/Materials/Act3/LobbyMorph/Mat_Morph_LobbyFloor.mat", morphShader,
                texA: _tex.PbrAct2DirtyTiles.Albedo != null ? _tex.PbrAct2DirtyTiles.Albedo : _tex.FloorTiles,
                normA: _tex.PbrAct2DirtyTiles.Normal,
                colA: ArtPalette.FloorLinoleum, smoothA: 0.11f, metA: 0f, tileA: 0.48f, bumpA: 0.36f,
                texB: _tex.PbrAct2Floor.Albedo, normB: _tex.PbrAct2Floor.Normal,
                colB: new Color(0.90f, 0.92f, 0.93f), smoothB: 0.24f, metB: 0.04f, tileB: 0.46f, bumpB: 0.82f,
                edgeTint: new Color(0.30f, 0.09f, 0.06f), edgeDarken: 0.74f);

            var mCeiling = CreateMorphMat(
                "Assets/_Project/Materials/Act3/LobbyMorph/Mat_Morph_LobbyCeiling.mat", morphShader,
                texA: _tex.PbrAct1Ceiling.Albedo != null ? _tex.PbrAct1Ceiling.Albedo : _tex.CeilingGrid,
                normA: _tex.PbrAct1Ceiling.Normal,
                colA: ArtPalette.CeilingAcoustic, smoothA: 0.04f, metA: 0f, tileA: 0.46f, bumpA: 0.45f,
                texB: _tex.PbrAct2Floor.Albedo, normB: _tex.PbrAct2Floor.Normal,
                colB: new Color(0.68f, 0.70f, 0.71f), smoothB: 0.08f, metB: 0f, tileB: 0.42f, bumpB: 0.68f,
                edgeTint: new Color(0.20f, 0.10f, 0.08f), edgeDarken: 0.58f);

            var mTrim = CreateMorphMat(
                "Assets/_Project/Materials/Act3/LobbyMorph/Mat_Morph_LobbyTrim.mat", morphShader,
                texA: _tex.PbrAct1Wall.Albedo, normA: _tex.PbrAct1Wall.Normal, colA: ArtPalette.WallTrimCharcoal, smoothA: 0.16f, metA: 0.12f, tileA: 0.6f, bumpA: 0.25f,
                texB: _tex.PbrAct2Rust.Albedo, normB: _tex.PbrAct2Rust.Normal, colB: new Color(0.88f, 0.50f, 0.36f), smoothB: 0.14f, metB: 0.28f, tileB: 0.72f, bumpB: 0.78f,
                edgeTint: new Color(0.36f, 0.12f, 0.06f), edgeDarken: 0.52f);

            var mAccent = CreateMorphMat(
                "Assets/_Project/Materials/Act3/LobbyMorph/Mat_Morph_LobbyAccent.mat", morphShader,
                texA: _tex.PbrAct1Wall.Albedo, normA: _tex.PbrAct1Wall.Normal, colA: ArtPalette.WallAccentAero, smoothA: 0.24f, metA: 0.08f, tileA: 0.6f, bumpA: 0.18f,
                texB: _tex.PbrAct2Rust.Albedo, normB: _tex.PbrAct2Rust.Normal, colB: new Color(0.80f, 0.38f, 0.26f), smoothB: 0.12f, metB: 0.24f, tileB: 0.72f, bumpB: 0.80f,
                edgeTint: new Color(0.35f, 0.08f, 0.06f), edgeDarken: 0.58f);

            var mRug = CreateMorphMat(
                "Assets/_Project/Materials/Act3/LobbyMorph/Mat_Morph_LobbyRug.mat", morphShader,
                texA: _tex.PbrAct1Carpet.Albedo, normA: _tex.PbrAct1Carpet.Normal, colA: new Color(0.72f, 0.77f, 0.84f), smoothA: 0.06f, metA: 0f, tileA: 0.65f, bumpA: 0.55f,
                texB: _tex.PbrAct2Floor.Albedo, normB: _tex.PbrAct2Floor.Normal, colB: new Color(0.56f, 0.48f, 0.46f), smoothB: 0.24f, metB: 0f, tileB: 0.50f, bumpB: 0.82f,
                edgeTint: new Color(0.30f, 0.07f, 0.06f), edgeDarken: 0.68f);

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var sm = r.sharedMaterial;
                if (sm == null) continue;
                if (sm == _matWall) r.sharedMaterial = mWall;
                else if (sm == _matFloor) r.sharedMaterial = mFloor;
                else if (sm == _matCeiling) r.sharedMaterial = mCeiling;
                else if (sm == _matTrim) r.sharedMaterial = mTrim;
                else if (sm == _matWallAccentAero) r.sharedMaterial = mAccent;
                else if (sm == _matCarpetLobby) r.sharedMaterial = mRug;
            }
        }

        private static Material CreateMorphMat(
            string path, Shader shader,
            Texture2D texA, Texture2D normA, Color colA, float smoothA, float metA, float tileA, float bumpA,
            Texture2D texB, Texture2D normB, Color colB, float smoothB, float metB, float tileB, float bumpB,
            Color edgeTint, float edgeDarken)
        {
            var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                UnityEditor.AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (texA != null) mat.SetTexture("_BaseMapA", texA);
            if (normA != null) mat.SetTexture("_BumpMapA", normA);
            mat.SetColor("_ColorA", colA);
            mat.SetFloat("_SmoothnessA", smoothA);
            mat.SetFloat("_MetallicA", metA);
            mat.SetFloat("_TileScaleA", tileA);
            mat.SetFloat("_BumpScaleA", bumpA);

            if (texB != null) mat.SetTexture("_BaseMapB", texB);
            if (normB != null) mat.SetTexture("_BumpMapB", normB);
            mat.SetColor("_ColorB", colB);
            mat.SetFloat("_SmoothnessB", smoothB);
            mat.SetFloat("_MetallicB", metB);
            mat.SetFloat("_TileScaleB", tileB);
            mat.SetFloat("_BumpScaleB", bumpB);

            mat.SetColor("_EdgeTint", edgeTint);
            mat.SetFloat("_EdgeDarken", edgeDarken);
            mat.SetFloat("_NoiseScale", 0.58f);
            mat.SetFloat("_NoiseAmplitude", 2.6f); // Tighter warp so rot visibly hugs the player's actual footsteps!
            UnityEditor.EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateBrickRevealMaterial(string path, bool useEastOrigin)
        {
            EnsureDirectory("Assets/_Project/Materials/Act3/LobbyMorph");
            var shader = Shader.Find("AllOfTheLights/LobbyBrickReveal");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                UnityEditor.AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            if (_tex.PbrBrickWall.Albedo != null) mat.SetTexture("_BaseMap", _tex.PbrBrickWall.Albedo);
            if (_tex.PbrBrickWall.Normal != null) mat.SetTexture("_BumpMap", _tex.PbrBrickWall.Normal);
            mat.SetColor("_Color", ArtPalette.BrickUncannyTint);
            mat.SetFloat("_BumpScale", 0.72f);
            mat.SetFloat("_Smoothness", 0.08f);
            mat.SetFloat("_TileScale", 0.62f);
            mat.SetColor("_SeamTint", new Color(0.16f, 0.05f, 0.04f, 1f));
            mat.SetFloat("_UseEastOrigin", useEastOrigin ? 1f : 0f);
            UnityEditor.EditorUtility.SetDirty(mat);
            return mat;
        }

        // =========================================================================
        // PROP & MONSTER HELPERS
        // =========================================================================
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

        private static int _mannequinVariantCursor;

        private static GameObject BuildOfficeChair(string name, Transform parent, Vector3 localPos, Quaternion localRot, Material mat, bool collider = true)
        {
            EnsurePropsLoaded();
            return SpawnReusableProp(_props.chair, name, parent, localPos, localRot, keepColliders: collider);
        }

        private static void BuildStackedChairTower(Transform parent, Vector3 basePos, int count)
        {
            var tower = new GameObject($"StackedChairTower_{basePos.x:F0}_{basePos.z:F0}");
            tower.transform.SetParent(parent, false);
            tower.transform.localPosition = basePos;

            for (int i = 0; i < count; i++)
            {
                float y = i * 0.56f;
                float yaw = i * 31f;
                float tilt = (i % 2 == 0 ? 1f : -1f) * (i * 3.0f);
                BuildOfficeChair($"Chair_{i + 1}", tower.transform, new Vector3(0f, y, 0f), Quaternion.Euler(tilt, yaw, tilt * 0.5f), _matDarkMetalAct2, collider: i == 0);
            }
        }

        private static void BuildMannequinSilhouette(string name, Transform parent, Vector3 localPos, float yaw)
        {
            SpawnMannequin(name, parent, localPos, yaw, _mannequinVariantCursor++);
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

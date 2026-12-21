using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Bespoke floor builders for Act 3 ("The Realization", Floors 10–13, UPD-004..UPD-008).
    /// Pure self-driven psychological lockdown — ZERO monsters, ZERO narrator, ZERO reused shells!
    /// Strictly obeys AGENTS.md Patches #1–#5 (zero light leaks, unscaled light parents, TwoSided structure).
    /// - Floor 10: Plank-Blocked Wing (8 sw, brutalist courtyard + diagonal timber barricaded shortcuts)
    /// - Floor 11: Chain-Link Labyrinth (10 sw, see-through alpha-cutout wire cages + padlocked gates)
    /// - Floor 12: No-Exit Spiral (9 sw, concentric concrete cell-block spiral + dual-vent fast fog)
    /// - Floor 13: Broken Elevator & Emergency Exit Stairs Climax (8 sw, Idea #3 abyss + ascending stairs UP!)
    /// </summary>
    public static partial class GreyboxCoreLoopBuilder
    {
        private static void UseAct3Theme(float wallHeight = WallH)
        {
            _activeWallMat = _matBrutalistWall;
            _activeDoorMat = _matDarkMetalAct2;
            _activeAccentMat = _matRustAct2;
            _activeWallH = wallHeight;
        }

        // =========================================================================
        // HELPER: Diagonal Timber-Barricaded Doorway (Floor 10)
        // =========================================================================
        private static void BuildPlankBlockedDoorway(Transform env, Transform props, string name, Vector3 pos, bool alongX)
        {
            var root = new GameObject(name);
            root.transform.SetParent(props, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = alongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);

            // Header above 2.3m opening (TwoSided shadow caster, +4cm collinear overlap per Patch #1!)
            float headH = Mathf.Max(0.4f, _activeWallH - 2.3f);
            CreateBox($"Header_{name}", env, pos + new Vector3(0f, 2.3f + headH * 0.5f, 0f),
                alongX ? new Vector3(1.54f, headH, WallT - 0.004f) : new Vector3(WallT - 0.004f, headH, 1.54f), _activeWallMat);
            CreateBox($"Header_{name}_Crown", env, pos + new Vector3(0f, _activeWallH - 0.037f, 0f),
                alongX ? new Vector3(1.54f, 0.074f, WallT + 0.020f) : new Vector3(WallT + 0.020f, 0.074f, 1.54f), _matTrim, collider: false);

            // Steel jamb framing
            CreateBox("Frame_L", root.transform, new Vector3(-0.71f, 1.15f, 0f), new Vector3(0.08f, 2.30f, 0.30f), _matFrame, collider: false, castShadows: true);
            CreateBox("Frame_R", root.transform, new Vector3(0.71f, 1.15f, 0f), new Vector3(0.08f, 2.30f, 0.30f), _matFrame, collider: false, castShadows: true);
            CreateBox("Frame_T", root.transform, new Vector3(0f, 2.26f, 0f), new Vector3(1.50f, 0.08f, 0.30f), _matFrame, collider: false, castShadows: true);

            // Invisible barrier collider blocking passage so player must take the long brutalist detour
            var blockCol = root.AddComponent<BoxCollider>();
            blockCol.center = new Vector3(0f, 1.15f, 0f);
            blockCol.size = new Vector3(1.42f, 2.30f, 0.24f);

            // 5 rugged weathered wood planks nailed diagonally & horizontally across BOTH sides
            float[] ys = { 0.42f, 0.88f, 1.32f, 1.76f };
            float[] tilts = { 6f, -8f, 11f, -5f };
            for (int i = 0; i < ys.Length; i++)
            {
                var pF = CreateBox($"Plank_F_{i}", root.transform, new Vector3(0f, ys[i], 0.14f), new Vector3(1.66f, 0.20f, 0.045f), _matPlankWood, collider: false, castShadows: true);
                pF.transform.localRotation = Quaternion.Euler(0f, 0f, tilts[i]);
                var pB = CreateBox($"Plank_B_{i}", root.transform, new Vector3(0f, ys[i] + 0.06f, -0.14f), new Vector3(1.66f, 0.20f, 0.045f), _matPlankWood, collider: false, castShadows: true);
                pB.transform.localRotation = Quaternion.Euler(0f, 0f, -tilts[i]);
            }
            var diagF = CreateBox("Plank_Diag_F", root.transform, new Vector3(0f, 1.12f, 0.175f), new Vector3(1.88f, 0.18f, 0.04f), _matPlankWood, collider: false, castShadows: true);
            diagF.transform.localRotation = Quaternion.Euler(0f, 0f, 38f);
            var diagB = CreateBox("Plank_Diag_B", root.transform, new Vector3(0f, 1.12f, -0.175f), new Vector3(1.88f, 0.18f, 0.04f), _matPlankWood, collider: false, castShadows: true);
            diagB.transform.localRotation = Quaternion.Euler(0f, 0f, -38f);

            root.AddComponent<LockedDoorInteractable>().Configure("Boarded Shut");
        }

        // =========================================================================
        // HELPER: Alpha-Cutout Chain-Link Cage Wall & Padlocked Gate (Floor 11)
        // =========================================================================
        private static void BuildChainLinkFence(Transform env, string name, float start, float end, float fixedCoord, bool alongX, bool padlockedGate = false)
        {
            float len = Mathf.Abs(end - start);
            if (len < 0.1f) return;
            float mid = (start + end) * 0.5f;
            Vector3 center = alongX ? new Vector3(mid, 1.6f, fixedCoord) : new Vector3(fixedCoord, 1.6f, mid);

            var root = new GameObject(name);
            root.transform.SetParent(env, false);
            root.transform.localPosition = center;
            root.transform.localRotation = alongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);

            // Solid player-blocking collider (size.y >= 1.8 blocks fog too so fog presses against & rushes around open gate!)
            var col = root.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = new Vector3(len, 3.2f, 0.14f);

            // Wire mesh panel (castShadows: false so light & eerie silhouettes pierce cleanly through cages!)
            var meshGo = CreateBox("ChainLinkMesh", root.transform, Vector3.zero, new Vector3(len, 3.06f, 0.02f), _matChainLink, collider: false, castShadows: false);
            // Tile cleanly based on length
            var mr = meshGo.GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            mpb.SetVector("_BaseMap_ST", new Vector4(Mathf.Max(1f, len * 2.2f), 6.5f, 0f, 0f));
            mr.SetPropertyBlock(mpb);

            // Steel top/middle/bottom horizontal rails + vertical posts every ~3m
            CreateBox("Rail_Top", root.transform, new Vector3(0f, 1.56f, 0f), new Vector3(len + 0.06f, 0.08f, 0.09f), _matDarkMetalAct2, collider: false, castShadows: true);
            CreateBox("Rail_Mid", root.transform, new Vector3(0f, -0.35f, 0f), new Vector3(len + 0.04f, 0.06f, 0.07f), _matDarkMetalAct2, collider: false, castShadows: true);
            CreateBox("Rail_Bot", root.transform, new Vector3(0f, -1.56f, 0f), new Vector3(len + 0.06f, 0.08f, 0.09f), _matDarkMetalAct2, collider: false, castShadows: true);

            int posts = Mathf.Max(2, Mathf.CeilToInt(len / 3.0f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float px = Mathf.Lerp(-len * 0.5f, len * 0.5f, i / (float)(posts - 1));
                CreateBox($"Post_{i}", root.transform, new Vector3(px, 0f, 0f), new Vector3(0.09f, 3.2f, 0.09f), _matDarkMetalAct2, collider: false, castShadows: true);
            }

            if (padlockedGate)
            {
                // Chunky rusted steel padlock + chain bar at eye-chest height!
                CreateBox("ChainBar", root.transform, new Vector3(0f, -0.45f, 0f), new Vector3(0.55f, 0.07f, 0.14f), _matRustAct2, collider: false);
                CreateBox("PadlockBody", root.transform, new Vector3(0f, -0.58f, 0.09f), new Vector3(0.18f, 0.22f, 0.09f), _matRustAct2, collider: false);
                CreateBox("PadlockBody_B", root.transform, new Vector3(0f, -0.58f, -0.09f), new Vector3(0.18f, 0.22f, 0.09f), _matRustAct2, collider: false);
                root.AddComponent<LockedDoorInteractable>().Configure("Gate — Padlocked");
            }
        }

        // =========================================================================
        // PREFAB 11: FLOOR 10 (Act 3 Opener / UPD-005) — PLANK-BLOCKED WING (8 sw)
        // Brutalist concrete courtyard with 5 diagonal wood-boarded shortcuts!
        // =========================================================================
        private static GameObject BuildAndSaveFloor10Prefab()
        {
            UseAct3Theme(WallH);
            var root = new GameObject("Floor_10_Layout");
            var env = new GameObject("Environment").transform; env.SetParent(root.transform, false);
            var doorsRoot = new GameObject("Doors").transform; doorsRoot.SetParent(root.transform, false);
            var zonesRoot = new GameObject("LightZones").transform; zonesRoot.SetParent(root.transform, false);
            var switchesRoot = new GameObject("LightSwitches").transform; switchesRoot.SetParent(root.transform, false);
            var ventsRoot = new GameObject("FogVents").transform; ventsRoot.SetParent(root.transform, false);
            var signsRoot = new GameObject("ExitSigns").transform; signsRoot.SetParent(root.transform, false);
            var propsRoot = new GameObject("Props").transform; propsRoot.SetParent(root.transform, false);

            var allDoors = new List<DoorController>();
            var allSwitches = new List<LightSwitch>();
            var allVents = new List<FogVent>();
            var allExitSigns = new List<ExitSignController>();
            var allMoonLights = new List<Light>();

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matFloorAct2);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, WallH + 0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matCeilingAct2);

            BuildWestElevatorAnchorWall(env, -10f, 12f, WallH, addAeroStripe: true);
            CreateWallSegment("Wall_East", env, -10f, 12f, 14f, false);
            CreateWallSegment("Wall_South", env, -14.125f, 14.125f, -10f, true, addAeroStripe: true);
            CreateWallSegment("Wall_North", env, -14.125f, 14.125f, 12f, true, addAeroStripe: true);

            // Central Brutalist Courtyard Block (X = -5..+5, Z = -4..+5) split by X = 0
            // South wall of block: boarded shortcut at X=-2.5, REAL door at X=+2.5!
            CreateWallSegment("Wall_Blk_S1", env, -5.125f, -3.25f, -4f, true);
            BuildPlankBlockedDoorway(env, propsRoot, "Boarded_SouthShortcut", new Vector3(-2.5f, 0f, -4f), alongX: true);
            CreateWallSegment("Wall_Blk_S2", env, -1.75f, 1.8f, -4f, true);
            allDoors.Add(CreateDoor("Door_F10_EastCell", doorsRoot, new Vector3(2.5f, 0f, -4f), true, 92f));
            CreateWallSegment("Wall_Blk_S3", env, 3.2f, 5.125f, -4f, true);

            // North wall of block: REAL door at X=-2.5, boarded shortcut at X=+2.5!
            CreateWallSegment("Wall_Blk_N1", env, -5.125f, -3.2f, 5f, true);
            allDoors.Add(CreateDoor("Door_F10_WestCell", doorsRoot, new Vector3(-2.5f, 0f, 5f), true, 92f));
            CreateWallSegment("Wall_Blk_N2", env, -1.8f, 1.75f, 5f, true);
            BuildPlankBlockedDoorway(env, propsRoot, "Boarded_NorthShortcut", new Vector3(2.5f, 0f, 5f), alongX: true);
            CreateWallSegment("Wall_Blk_N3", env, 3.25f, 5.125f, 5f, true);

            // West wall of block: boarded shortcut at Z=+0.5!
            CreateWallSegment("Wall_Blk_W1", env, -4.0f, -0.25f, -5f, false);
            BuildPlankBlockedDoorway(env, propsRoot, "Boarded_WestShortcut", new Vector3(-5f, 0f, 0.5f), alongX: false);
            CreateWallSegment("Wall_Blk_W2", env, 1.25f, 5.0f, -5f, false);

            // East wall of block: boarded shortcut at Z=+0.5!
            CreateWallSegment("Wall_Blk_E1", env, -4.0f, -0.25f, 5f, false);
            BuildPlankBlockedDoorway(env, propsRoot, "Boarded_EastShortcut", new Vector3(5f, 0f, 0.5f), alongX: false);
            CreateWallSegment("Wall_Blk_E2", env, 1.25f, 5.0f, 5f, false);

            // Center divider inside courtyard: boarded shortcut between West & East cell!
            CreateWallSegment("Wall_Blk_Mid1", env, -4.0f, -0.25f, 0f, false);
            BuildPlankBlockedDoorway(env, propsRoot, "Boarded_CenterCell", new Vector3(0f, 0f, 0.5f), alongX: false);
            CreateWallSegment("Wall_Blk_Mid2", env, 1.25f, 5.0f, 0f, false);

            // East Containment Cells (X = +9..+14)
            CreateWallSegment("Wall_EastN_S", env, 8.875f, 14.125f, 3f, true);
            CreateWallSegment("Wall_EastN_W1", env, 3f, 6.8f, 9f, false);
            allDoors.Add(CreateDoor("Door_F10_NE", doorsRoot, new Vector3(9f, 0f, 7.5f), false, 92f));
            CreateWallSegment("Wall_EastN_W2", env, 8.2f, 12f, 9f, false);

            CreateWallSegment("Wall_EastS_N", env, 8.875f, 14.125f, -1f, true);
            CreateWallSegment("Wall_EastS_W1", env, -10f, -6.2f, 9f, false);
            allDoors.Add(CreateDoor("Door_F10_SE", doorsRoot, new Vector3(9f, 0f, -5.5f), false, 92f));
            CreateWallSegment("Wall_EastS_W2", env, -4.8f, -1f, 9f, false);

            // Brutalist uncanny props (reused real 3D prefabs!)
            SpawnWorkstation("F10_Desk_WCell", propsRoot, new Vector3(-2.5f, 0f, -1.8f), 180f, withChair: true, includeTower: true);
            SpawnWorkstation("F10_Desk_ECell", propsRoot, new Vector3(2.5f, 0f, 2.8f), 0f, withChair: true, includeTower: true);
            SpawnMannequin("F10_Mannequin_NE", propsRoot, new Vector3(12.2f, 0f, 10.6f), -125f, 0);
            SpawnMannequin("F10_Mannequin_SE", propsRoot, new Vector3(12.4f, 0f, -8.8f), 140f, 1);

            // 8 unobstructed switches (wide concrete mounts!)
            allSwitches.Add(BuildZoneAndSwitch("West Corridor", zonesRoot, switchesRoot, new[] { new Vector3(-9.5f, 3.08f, -5.5f), new Vector3(-9.5f, 3.08f, 3.0f) }, new Vector3(-13.82f, 1.45f, 7.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("South Perimeter", zonesRoot, switchesRoot, new[] { new Vector3(-3.0f, 3.08f, -7.2f), new Vector3(3.5f, 3.08f, -7.2f) }, new Vector3(-8.0f, 1.45f, -9.82f), Quaternion.identity, ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("North Perimeter", zonesRoot, switchesRoot, new[] { new Vector3(-3.0f, 3.08f, 8.6f), new Vector3(3.5f, 3.08f, 8.6f) }, new Vector3(-8.0f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("West Cell", zonesRoot, switchesRoot, new[] { new Vector3(-2.5f, 3.08f, 0.5f) }, new Vector3(-4.82f, 1.45f, -2.2f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyGreen, 13.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("East Cell", zonesRoot, switchesRoot, new[] { new Vector3(2.5f, 3.08f, 0.5f) }, new Vector3(4.82f, 1.45f, 3.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 13.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("East Crossway", zonesRoot, switchesRoot, new[] { new Vector3(7.0f, 3.08f, -5.0f), new Vector3(7.0f, 3.08f, 1.0f), new Vector3(7.0f, 3.08f, 7.0f) }, new Vector3(8.82f, 1.45f, 1.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("NE Holding", zonesRoot, switchesRoot, new[] { new Vector3(11.5f, 3.08f, 7.5f) }, new Vector3(13.82f, 1.45f, 9.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("SE Holding", zonesRoot, switchesRoot, new[] { new Vector3(11.5f, 3.08f, -5.5f) }, new Vector3(13.82f, 1.45f, -7.8f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.5f));

            allVents.Add(BuildFogVent("FogVent_F10_East", ventsRoot, new Vector3(13.84f, 2.25f, 1.0f), Quaternion.Euler(0f, -90f, 0f), wideWarningSignage: true));
            allVents.Add(BuildFogVent("FogVent_F10_North", ventsRoot, new Vector3(5.5f, 2.25f, 11.84f), Quaternion.Euler(0f, 180f, 0f)));

            allExitSigns.Add(BuildExitSign("ExitSign_F10_North", signsRoot, new Vector3(-4.0f, 2.80f, 8.6f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F10_South", signsRoot, new Vector3(-4.0f, 2.80f, -7.2f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F10_West", signsRoot, new Vector3(-10.5f, 2.80f, 2.0f), Quaternion.identity));
            allExitSigns.Add(BuildExitSign("ExitSign_F10_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_10.prefab");
        }

        // =========================================================================
        // PREFAB 12: FLOOR 11 (Act 3 / UPD-006) — CHAIN-LINK LABYRINTH (10 sw)
        // See-through wire cages + 3 padlocked gates forcing long looping routes!
        // =========================================================================
        private static GameObject BuildAndSaveFloor11Prefab()
        {
            UseAct3Theme(WallH);
            var root = new GameObject("Floor_11_Layout");
            var env = new GameObject("Environment").transform; env.SetParent(root.transform, false);
            var doorsRoot = new GameObject("Doors").transform; doorsRoot.SetParent(root.transform, false);
            var zonesRoot = new GameObject("LightZones").transform; zonesRoot.SetParent(root.transform, false);
            var switchesRoot = new GameObject("LightSwitches").transform; switchesRoot.SetParent(root.transform, false);
            var ventsRoot = new GameObject("FogVents").transform; ventsRoot.SetParent(root.transform, false);
            var signsRoot = new GameObject("ExitSigns").transform; signsRoot.SetParent(root.transform, false);
            var propsRoot = new GameObject("Props").transform; propsRoot.SetParent(root.transform, false);

            var allDoors = new List<DoorController>();
            var allSwitches = new List<LightSwitch>();
            var allVents = new List<FogVent>();
            var allExitSigns = new List<ExitSignController>();
            var allMoonLights = new List<Light>();

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matFloorAct2);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, WallH + 0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matCeilingAct2);

            BuildWestElevatorAnchorWall(env, -10f, 12f, WallH, addAeroStripe: true);
            CreateWallSegment("Wall_East", env, -10f, 12f, 14f, false);
            CreateWallSegment("Wall_South", env, -14.125f, 14.125f, -10f, true);
            CreateWallSegment("Wall_North", env, -14.125f, 14.125f, 12f, true);

            // Chain-Link Cage Grid (100% reachable loop + 3 padlocked decoy gates!)
            // X = -9.0 line (open at Z=-4.2..-1.2 into SW Cage; padlocked gate at Z=-1.2..+1.8!)
            BuildChainLinkFence(env, "Fence_W_S", -10f, -4.2f, -9f, alongX: false);
            BuildChainLinkFence(env, "Fence_W_Gate", -1.2f, 1.8f, -9f, alongX: false, padlockedGate: true);
            BuildChainLinkFence(env, "Fence_W_N", 1.8f, 12f, -9f, alongX: false);

            // X = -2.5 line (open at Z=-8.5..-6.0 into Cell D & Z=+6.8..+9.4 looping into Cell C!)
            BuildChainLinkFence(env, "Fence_M1_S", -10f, -8.5f, -2.5f, alongX: false);
            BuildChainLinkFence(env, "Fence_M1_Mid", -6.0f, 6.8f, -2.5f, alongX: false);
            BuildChainLinkFence(env, "Fence_M1_N", 9.4f, 12f, -2.5f, alongX: false);

            // X = +4.0 line (open at Z=-7.0..-4.5 into East-S; padlocked gate at Z=+6.5..+9.5!)
            BuildChainLinkFence(env, "Fence_M2_S", -10f, -7.0f, 4f, alongX: false);
            BuildChainLinkFence(env, "Fence_M2_Mid", -4.5f, 6.5f, 4f, alongX: false);
            BuildChainLinkFence(env, "Fence_M2_Gate", 6.5f, 9.5f, 4f, alongX: false, padlockedGate: true);
            BuildChainLinkFence(env, "Fence_M2_N", 9.5f, 12f, 4f, alongX: false);

            // Horizontal Cross Fences
            // Z = +2.5 (West cell divider with padlocked decoy gate at X=-6.0..-3.5!)
            BuildChainLinkFence(env, "Fence_CrossW_L", -9f, -6.0f, 2.5f, alongX: true);
            BuildChainLinkFence(env, "Fence_CrossW_Gate", -6.0f, -3.5f, 2.5f, alongX: true, padlockedGate: true);
            BuildChainLinkFence(env, "Fence_CrossW_R", -3.5f, -2.5f, 2.5f, alongX: true);

            // Z = -2.0 (Mid cell divider, open passage at X=+0.8..+3.2!)
            BuildChainLinkFence(env, "Fence_CrossM_L", -2.5f, 0.8f, -2.0f, alongX: true);
            BuildChainLinkFence(env, "Fence_CrossM_R", 3.2f, 4f, -2.0f, alongX: true);

            // Z = +1.5 (East Wing divider, wide open East turn at X=+10.5..+14!)
            BuildChainLinkFence(env, "Fence_CrossE", 4f, 10.5f, 1.5f, alongX: true);

            // Central concrete anchor pier inside Cage E for Switch #10 (solid TwoSided mount!)
            CreateBox("Wall_Pier_E", env, new Vector3(0.8f, 1.6f, 4.8f), new Vector3(0.85f, WallH, 0.45f), _matBrutalistWall);

            // Props inside cages visible through wire mesh
            SpawnMannequin("F11_Mannequin_1", propsRoot, new Vector3(-5.8f, 0f, 7.6f), 0f, 2);
            SpawnMannequin("F11_Mannequin_2", propsRoot, new Vector3(9.2f, 0f, 4.2f), -90f, 0);
            SpawnWorkstation("F11_Desk_EastN", propsRoot, new Vector3(11.8f, 0f, 9.2f), -90f, withChair: true, includeTower: false);

            // 10 unobstructed switches mounted on solid concrete walls & pier!
            allSwitches.Add(BuildZoneAndSwitch("West Entry", zonesRoot, switchesRoot, new[] { new Vector3(-11.5f, 3.08f, -6.0f), new Vector3(-11.5f, 3.08f, 4.0f) }, new Vector3(-13.82f, 1.45f, 8.2f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("Cage SW", zonesRoot, switchesRoot, new[] { new Vector3(-5.8f, 3.08f, -6.0f), new Vector3(-5.8f, 3.08f, -0.5f) }, new Vector3(-6.0f, 1.45f, -9.82f), Quaternion.identity, ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("Cage Mid-S", zonesRoot, switchesRoot, new[] { new Vector3(0.8f, 3.08f, -6.0f) }, new Vector3(1.0f, 1.45f, -9.82f), Quaternion.identity, ArtPalette.LightUncannyGreen, 13.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("East South A", zonesRoot, switchesRoot, new[] { new Vector3(7.5f, 3.08f, -6.0f) }, new Vector3(9.5f, 1.45f, -9.82f), Quaternion.identity, ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("East South B", zonesRoot, switchesRoot, new[] { new Vector3(11.8f, 3.08f, -3.5f) }, new Vector3(13.82f, 1.45f, -3.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("East North A", zonesRoot, switchesRoot, new[] { new Vector3(11.8f, 3.08f, 5.5f) }, new Vector3(13.82f, 1.45f, 7.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("East North B", zonesRoot, switchesRoot, new[] { new Vector3(7.2f, 3.08f, 7.5f) }, new Vector3(8.5f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.LightUncannyGreen, 13.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("Cage Center N", zonesRoot, switchesRoot, new[] { new Vector3(0.8f, 3.08f, 9.2f) }, new Vector3(0.8f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("Cage NW", zonesRoot, switchesRoot, new[] { new Vector3(-5.8f, 3.08f, 7.5f) }, new Vector3(-6.0f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("Cage Core Pier", zonesRoot, switchesRoot, new[] { new Vector3(0.8f, 3.08f, 2.2f) }, new Vector3(0.8f, 1.45f, 5.04f), Quaternion.identity, ArtPalette.LightUncannyGreen, 13.5f, flicker: true));

            allVents.Add(BuildFogVent("FogVent_F11_EastN", ventsRoot, new Vector3(13.84f, 2.25f, 10.2f), Quaternion.Euler(0f, -90f, 0f), wideWarningSignage: true));
            allVents.Add(BuildFogVent("FogVent_F11_EastS", ventsRoot, new Vector3(13.84f, 2.25f, -7.8f), Quaternion.Euler(0f, -90f, 0f)));

            allExitSigns.Add(BuildExitSign("ExitSign_F11_Mid", signsRoot, new Vector3(-2.5f, 2.80f, 8.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F11_SW", signsRoot, new Vector3(-9.0f, 2.80f, -2.7f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F11_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_11.prefab");
        }

        // =========================================================================
        // PREFAB 13: FLOOR 12 (Act 3 / UPD-007) — NO-EXIT SPIRAL (9 sw, Dual-Vent!)
        // Single concentric concrete cell-block spiral winding into a core vault!
        // =========================================================================
        private static GameObject BuildAndSaveFloor12Prefab()
        {
            UseAct3Theme(WallH);
            var root = new GameObject("Floor_12_Layout");
            var env = new GameObject("Environment").transform; env.SetParent(root.transform, false);
            var doorsRoot = new GameObject("Doors").transform; doorsRoot.SetParent(root.transform, false);
            var zonesRoot = new GameObject("LightZones").transform; zonesRoot.SetParent(root.transform, false);
            var switchesRoot = new GameObject("LightSwitches").transform; switchesRoot.SetParent(root.transform, false);
            var ventsRoot = new GameObject("FogVents").transform; ventsRoot.SetParent(root.transform, false);
            var signsRoot = new GameObject("ExitSigns").transform; signsRoot.SetParent(root.transform, false);
            var propsRoot = new GameObject("Props").transform; propsRoot.SetParent(root.transform, false);

            var allDoors = new List<DoorController>();
            var allSwitches = new List<LightSwitch>();
            var allVents = new List<FogVent>();
            var allExitSigns = new List<ExitSignController>();
            var allMoonLights = new List<Light>();

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matFloorAct2);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, WallH + 0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matCeilingAct2);

            BuildWestElevatorAnchorWall(env, -10f, 12f, WallH, addAeroStripe: true);
            CreateWallSegment("Wall_East", env, -10f, 12f, 14f, false);
            CreateWallSegment("Wall_South", env, -14.125f, 14.125f, -10f, true);
            CreateWallSegment("Wall_North", env, -14.125f, 14.125f, 12f, true);

            // Ring 1 (Outer Spiral): West wall blocks Elevator direct entry -> forces North -> East -> South -> West -> Ring 2!
            CreateWallSegment("Wall_R1_W", env, -10.0f, 8.5f, -11.0f, false);
            CreateWallSegment("Wall_R1_N", env, -11.125f, 11.125f, 8.5f, true);
            CreateWallSegment("Wall_R1_E", env, -7.0f, 8.5f, 11.0f, false);
            CreateWallSegment("Wall_R1_S", env, -8.0f, 11.125f, -7.0f, true); // Leaves X=-11..-8 OPEN into Ring 2!

            // Ring 2 (Middle Spiral): North -> East -> South -> West -> Core Vault!
            CreateWallSegment("Wall_R2_W", env, -7.0f, 5.5f, -8.0f, false);
            CreateWallSegment("Wall_R2_N", env, -8.125f, 8.125f, 5.5f, true);
            CreateWallSegment("Wall_R2_E", env, -4.2f, 5.5f, 8.0f, false);
            CreateWallSegment("Wall_R2_S", env, -5.0f, 8.125f, -4.2f, true); // Leaves X=-8..-5 OPEN into Inner Core!

            // Inner Core Vault (X = -5..+5, Z = -1.4..+3.4) with door on West entry!
            CreateWallSegment("Wall_Core_W1", env, -4.2f, 0.3f, -5.0f, false);
            allDoors.Add(CreateDoor("Door_F12_CoreVault", doorsRoot, new Vector3(-5.0f, 0f, 1.0f), false, 92f));
            CreateWallSegment("Wall_Core_W2", env, 1.7f, 3.4f, -5.0f, false);
            CreateWallSegment("Wall_Core_N", env, -5.125f, 5.125f, 3.4f, true);
            CreateWallSegment("Wall_Core_E", env, -1.4f, 3.4f, 5.0f, false);
            CreateWallSegment("Wall_Core_S", env, -5.125f, 5.125f, -1.4f, true);

            // Eerie minimal cell props inside Core Vault
            BuildOfficeChair("F12_CoreChair", propsRoot, new Vector3(0.5f, 0f, 1.0f), Quaternion.Euler(0f, -90f, 0f), _matDarkMetalAct2);
            BuildBloodDecal("F12_CoreStain", propsRoot, new Vector3(0.5f, 0.008f, 1.0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.4f, 1.4f, 1f));

            // 9 unobstructed switches winding progressively deeper into the spiral
            allSwitches.Add(BuildZoneAndSwitch("Outer West", zonesRoot, switchesRoot, new[] { new Vector3(-12.5f, 3.08f, 2.5f), new Vector3(-12.5f, 3.08f, 8.5f) }, new Vector3(-11.18f, 1.45f, 3.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Outer North", zonesRoot, switchesRoot, new[] { new Vector3(-4.0f, 3.08f, 10.2f), new Vector3(5.0f, 3.08f, 10.2f) }, new Vector3(-2.0f, 1.45f, 8.68f), Quaternion.identity, ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Outer East", zonesRoot, switchesRoot, new[] { new Vector3(12.5f, 3.08f, 4.0f), new Vector3(12.5f, 3.08f, -4.0f) }, new Vector3(11.18f, 1.45f, 1.0f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Outer South", zonesRoot, switchesRoot, new[] { new Vector3(5.0f, 3.08f, -8.5f), new Vector3(-4.0f, 3.08f, -8.5f) }, new Vector3(2.0f, 1.45f, -7.18f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.LightUncannyDim, 13.5f));
            allSwitches.Add(BuildZoneAndSwitch("Mid West", zonesRoot, switchesRoot, new[] { new Vector3(-9.5f, 3.08f, -1.0f), new Vector3(-9.5f, 3.08f, 4.5f) }, new Vector3(-8.18f, 1.45f, 1.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 13f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("Mid North", zonesRoot, switchesRoot, new[] { new Vector3(-2.0f, 3.08f, 7.0f), new Vector3(4.5f, 3.08f, 7.0f) }, new Vector3(0.0f, 1.45f, 5.68f), Quaternion.identity, ArtPalette.LightUncannyDim, 13f));
            allSwitches.Add(BuildZoneAndSwitch("Mid East", zonesRoot, switchesRoot, new[] { new Vector3(9.5f, 3.08f, 2.0f), new Vector3(9.5f, 3.08f, -3.5f) }, new Vector3(8.18f, 1.45f, 0.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyGreen, 13f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("Mid South", zonesRoot, switchesRoot, new[] { new Vector3(3.0f, 3.08f, -5.6f), new Vector3(-3.0f, 3.08f, -5.6f) }, new Vector3(1.5f, 1.45f, -4.38f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.LightUncannyDim, 13f));
            allSwitches.Add(BuildZoneAndSwitch("Core Vault", zonesRoot, switchesRoot, new[] { new Vector3(-1.5f, 3.08f, 1.0f), new Vector3(2.5f, 3.08f, 1.0f) }, new Vector3(4.82f, 1.45f, 1.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 12.5f, flicker: true));

            // Dual-Vent Fast Fog (Core Vault + Far Outer NE!)
            allVents.Add(BuildFogVent("FogVent_F12_Core", ventsRoot, new Vector3(0.0f, 2.25f, 3.24f), Quaternion.Euler(0f, 180f, 0f), wideWarningSignage: true));
            allVents.Add(BuildFogVent("FogVent_F12_OuterNE", ventsRoot, new Vector3(13.84f, 2.25f, 10.6f), Quaternion.Euler(0f, -90f, 0f), wideWarningSignage: true));

            allExitSigns.Add(BuildExitSign("ExitSign_F12_OuterN", signsRoot, new Vector3(-9.5f, 2.80f, 10.2f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F12_MidS", signsRoot, new Vector3(-6.5f, 2.80f, -5.6f), Quaternion.identity));
            allExitSigns.Add(BuildExitSign("ExitSign_F12_Elevator", signsRoot, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_12.prefab");
        }

        // =========================================================================
        // PREFAB 14: FLOOR 13 (Act 3 Climax / UPD-008 / Idea #3)
        // Broken Elevator + Kick-Open Exit Stairs -> Impossible Abyss + Stairs UP!
        // =========================================================================
        private static GameObject BuildAndSaveFloor13Prefab()
        {
            UseAct3Theme(WallH);
            var root = new GameObject("Floor_13_Layout");
            var env = new GameObject("Environment").transform; env.SetParent(root.transform, false);
            var doorsRoot = new GameObject("Doors").transform; doorsRoot.SetParent(root.transform, false);
            var zonesRoot = new GameObject("LightZones").transform; zonesRoot.SetParent(root.transform, false);
            var switchesRoot = new GameObject("LightSwitches").transform; switchesRoot.SetParent(root.transform, false);
            var ventsRoot = new GameObject("FogVents").transform; ventsRoot.SetParent(root.transform, false);
            var signsRoot = new GameObject("ExitSigns").transform; signsRoot.SetParent(root.transform, false);
            var propsRoot = new GameObject("Props").transform; propsRoot.SetParent(root.transform, false);

            var allDoors = new List<DoorController>();
            var allSwitches = new List<LightSwitch>();
            var allVents = new List<FogVent>();
            var allExitSigns = new List<ExitSignController>();
            var allMoonLights = new List<Light>();

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matFloorAct2);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, WallH + 0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matCeilingAct2);

            // West Anchor Wall (uses kick-open Exit Stairs instead of locked stairs!)
            CreateWallSegment("Wall_West_S", env, -10f, -7.0f, -14f, false, addAeroStripe: true);
            CreateWallSegment("Wall_West_Mid", env, -5.0f, -3.8f, -14f, false);
            CreateWallSegment("Wall_West_N", env, -2.4f, 12f, -14f, false, addAeroStripe: true);
            float elevHeadH = Mathf.Max(0.4f, WallH - 2.4f);
            float stairHeadH = Mathf.Max(0.4f, WallH - 2.3f);
            CreateBox("Header_Elevator", env, new Vector3(-14f, 2.4f + elevHeadH * 0.5f, -6.0f), new Vector3(WallT - 0.008f, elevHeadH, 2.04f), _activeWallMat);
            CreateBox("Header_Elevator_Crown", env, new Vector3(-14f, WallH - 0.037f, -6.0f), new Vector3(WallT + 0.020f, 0.074f, 2.04f), _matTrim, collider: false);
            CreateBox("Header_Stairs", env, new Vector3(-14f, 2.3f + stairHeadH * 0.5f, -3.1f), new Vector3(WallT - 0.008f, stairHeadH, 1.44f), _activeWallMat);
            CreateBox("Header_Stairs_Crown", env, new Vector3(-14f, WallH - 0.037f, -3.1f), new Vector3(WallT + 0.020f, 0.074f, 1.44f), _matTrim, collider: false);
            BuildKickOpenExitStairsAndAbyss(env);

            CreateWallSegment("Wall_East", env, -10f, 12f, 14f, false);
            CreateWallSegment("Wall_South", env, -14.125f, 14.125f, -10f, true);
            CreateWallSegment("Wall_North", env, -14.125f, 14.125f, 12f, true);

            // Twin Heavy Containment Corridors with Central Bulkhead Spine (Z = +1.0, X = -8.5..+9.0)
            CreateWallSegment("Wall_Spine", env, -8.5f, 9.0f, 1.0f, true, addAeroStripe: true);
            // South Detention Cell (X=-3..+5, Z=-10..-5.0)
            CreateWallSegment("Wall_CellS_W", env, -10f, -5.0f, -3f, false);
            CreateWallSegment("Wall_CellS_E", env, -10f, -5.0f, 5f, false);
            CreateWallSegment("Wall_CellS_N1", env, -3.125f, 0.3f, -5f, true);
            allDoors.Add(CreateDoor("Door_F13_CellS", doorsRoot, new Vector3(1.0f, 0f, -5f), true, 92f));
            CreateWallSegment("Wall_CellS_N2", env, 1.7f, 5.125f, -5f, true);

            // North Detention Cell (X=-3..+5, Z=+6.5..+12)
            CreateWallSegment("Wall_CellN_W", env, 6.5f, 12f, -3f, false);
            CreateWallSegment("Wall_CellN_E", env, 6.5f, 12f, 5f, false);
            CreateWallSegment("Wall_CellN_S1", env, -3.125f, 0.3f, 6.5f, true);
            allDoors.Add(CreateDoor("Door_F13_CellN", doorsRoot, new Vector3(1.0f, 0f, 6.5f), true, 92f));
            CreateWallSegment("Wall_CellN_S2", env, 1.7f, 5.125f, 6.5f, true);

            // Subtle storytelling traces: abandoned chairs & mannequins facing the jammed Elevator door!
            SpawnMannequin("F13_Mannequin_Watch1", propsRoot, new Vector3(-9.5f, 0f, -2.5f), -90f, 0);
            SpawnMannequin("F13_Mannequin_Watch2", propsRoot, new Vector3(-9.5f, 0f, 4.5f), -110f, 1);
            BuildOfficeChair("F13_Chair_S", propsRoot, new Vector3(1.0f, 0f, -7.8f), Quaternion.identity, _matDarkMetalAct2);
            BuildOfficeChair("F13_Chair_N", propsRoot, new Vector3(1.0f, 0f, 9.2f), Quaternion.Euler(0f, 180f, 0f), _matDarkMetalAct2);

            // 8 unobstructed switches
            allSwitches.Add(BuildZoneAndSwitch("West Foyer", zonesRoot, switchesRoot, new[] { new Vector3(-11.2f, 3.08f, -5.5f), new Vector3(-11.2f, 3.08f, 3.5f) }, new Vector3(-13.82f, 1.45f, 7.5f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("South Hall W", zonesRoot, switchesRoot, new[] { new Vector3(-6.0f, 3.08f, -2.2f) }, new Vector3(-7.0f, 1.45f, 0.82f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("South Cell", zonesRoot, switchesRoot, new[] { new Vector3(1.0f, 3.08f, -7.5f) }, new Vector3(4.82f, 1.45f, -7.5f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 13.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("South Hall E", zonesRoot, switchesRoot, new[] { new Vector3(6.5f, 3.08f, -2.2f), new Vector3(11.5f, 3.08f, -4.5f) }, new Vector3(7.0f, 1.45f, 0.82f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("East Turn", zonesRoot, switchesRoot, new[] { new Vector3(11.5f, 3.08f, 1.0f), new Vector3(11.5f, 3.08f, 7.0f) }, new Vector3(13.82f, 1.45f, 1.0f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 13.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("North Hall E", zonesRoot, switchesRoot, new[] { new Vector3(6.5f, 3.08f, 3.8f) }, new Vector3(7.0f, 1.45f, 1.18f), Quaternion.identity, ArtPalette.LightUncannyDim, 14f));
            allSwitches.Add(BuildZoneAndSwitch("North Cell", zonesRoot, switchesRoot, new[] { new Vector3(1.0f, 3.08f, 9.2f) }, new Vector3(4.82f, 1.45f, 9.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.LightUncannyGreen, 13.5f, flicker: true));
            allSwitches.Add(BuildZoneAndSwitch("North Hall W", zonesRoot, switchesRoot, new[] { new Vector3(-6.0f, 3.08f, 3.8f) }, new Vector3(-7.0f, 1.45f, 1.18f), Quaternion.identity, ArtPalette.LightUncannyDim, 14f));

            allVents.Add(BuildFogVent("FogVent_F13_EastS", ventsRoot, new Vector3(13.84f, 2.25f, -4.5f), Quaternion.Euler(0f, -90f, 0f), wideWarningSignage: true));
            allVents.Add(BuildFogVent("FogVent_F13_EastN", ventsRoot, new Vector3(13.84f, 2.25f, 7.0f), Quaternion.Euler(0f, -90f, 0f), wideWarningSignage: true));

            allExitSigns.Add(BuildExitSign("ExitSign_F13_SpineS", signsRoot, new Vector3(-5.0f, 2.80f, -2.5f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F13_SpineN", signsRoot, new Vector3(-5.0f, 2.80f, 4.0f), Quaternion.Euler(0f, 90f, 0f)));
            allExitSigns.Add(BuildExitSign("ExitSign_F13_Stairs", signsRoot, new Vector3(-13.6f, 2.70f, -3.1f), Quaternion.Euler(0f, 90f, 0f)));

            var floorRoot = root.AddComponent<FloorInstanceRoot>();
            floorRoot.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights);
            UseAct1Theme();
            return SaveAndDestroyPrefab(root, $"{PrefabDir}/Floor_13.prefab");
        }

        // =========================================================================
        // FLOOR 13 CLIMAX SETPIECE: Kick-Open Fire Door + Abyss Shaft + Stairs UP!
        // Strictly inside Z = -4.05..+1.20 (clear of persistent Elevator at Z <= -4.30!)
        // =========================================================================
        private static void BuildKickOpenExitStairsAndAbyss(Transform env)
        {
            var root = new GameObject("KickOpenExitStairs");
            root.transform.SetParent(env, false);
            root.transform.position = new Vector3(-14.0f, 0f, -3.1f);

            // Airtight steel frame wrapping West wall (matches LockedExitStairs footprint!)
            CreateBox("StairFrame_S", root.transform, new Vector3(0f, 1.16f, -0.71f), new Vector3(0.31f, 2.32f, 0.10f), _matFrame, collider: false, castShadows: true);
            CreateBox("StairFrame_N", root.transform, new Vector3(0f, 1.16f, 0.71f), new Vector3(0.31f, 2.32f, 0.10f), _matFrame, collider: false, castShadows: true);
            CreateBox("StairFrame_Top", root.transform, new Vector3(0f, 2.30f, 0f), new Vector3(0.314f, 0.10f, 1.52f), _matFrame, collider: false, castShadows: true);

            // Hinged steel fire door leaf (hinge on north jamb Z=+0.66, slams inward into stairwell!)
            // Parent PushBar & SignPlate directly to unscaled hinge so dimensions stay exact!
            var hinge = new GameObject("StairDoorHinge").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = new Vector3(-0.04f, 0f, 0.66f);
            var doorLeaf = CreateBox("StairDoor", hinge, new Vector3(0f, 1.1275f, -0.66f), new Vector3(0.14f, 2.305f, 1.44f), _matFrame);
            CreateBox("PushBar", hinge, new Vector3(0.10f, 1.02f, -0.66f), new Vector3(0.06f, 0.08f, 1.0f), _matElevator, collider: false);

            var plate = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plate.name = "LockedSignPlate";
            plate.transform.SetParent(hinge, false);
            plate.transform.localPosition = new Vector3(0.085f, 1.78f, -0.66f);
            plate.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            plate.transform.localScale = new Vector3(0.84f, 0.22f, 1f);
            plate.GetComponent<Renderer>().sharedMaterial = _matStairsLockedFace;
            Object.DestroyImmediate(plate.GetComponent<Collider>());

            // Through-wall highlight shell (hidden until last switch jams elevator!)
            var hlShell = CreateBox("StairsHighlight_Shell", root.transform, new Vector3(0.08f, 1.15f, 0f), new Vector3(0.28f, 2.3f, 1.5f), _matHighlight, collider: false, castShadows: false);

            // Climax beacon Spot light aimed down onto the stairs door once unlocked (unscaled parent per Patch #1!)
            var beaconGo = new GameObject("StairsClimaxBeacon");
            beaconGo.transform.SetParent(root.transform, false);
            beaconGo.transform.localPosition = new Vector3(0.65f, 2.35f, 0f);
            beaconGo.transform.localRotation = Quaternion.Euler(70f, -90f, 0f);
            var beacon = beaconGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                beacon, ArtPalette.SignalSafeExit, 6.5f, 5.5f, 100f, 55f, LightShadows.Hard,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);
            beacon.enabled = false;

            // --- Exterior Brutalist Stairwell Chamber (world X: -14.12..-19.2, world Z: -4.05..+1.20) ---
            // Local coordinates relative to (-14.0, 0, -3.1): X = -0.12..-5.20, Z = -0.95..+4.30
            var chamber = new GameObject("AbyssStairwellChamber").transform;
            chamber.SetParent(root.transform, false);

            // Outer sealed concrete walls (TwoSided shadow casters -> zero exterior bleed!)
            CreateBox("Wall_Stair_BackW", chamber, new Vector3(-5.25f, 1.6f, 1.68f), new Vector3(0.25f, 9.2f, 5.50f), _matBrutalistWall);
            CreateBox("Wall_Stair_SideS", chamber, new Vector3(-2.68f, 1.6f, -1.02f), new Vector3(5.36f, 9.2f, 0.25f), _matBrutalistWall);
            CreateBox("Wall_Stair_SideN", chamber, new Vector3(-2.68f, 1.6f, 4.35f), new Vector3(5.36f, 9.2f, 0.25f), _matBrutalistWall);
            CreateBox("Wall_Stair_ReturnE", chamber, new Vector3(-0.12f, 2.4f, 2.55f), new Vector3(0.25f, 7.6f, 3.80f), _matBrutalistWall);
            CreateBox("CeilingSlab_Stair", chamber, new Vector3(-2.68f, 6.1f, 1.68f), new Vector3(5.36f, 0.25f, 5.50f), _matCeilingAct2);

            // Entry landing right inside the kicked-open door (X=-0.12..-2.1, Z=-0.9..+4.2)
            CreateBox("FloorSlab_Landing", chamber, new Vector3(-1.12f, -0.1f, 1.68f), new Vector3(2.05f, 0.2f, 5.20f), _matFloorAct2);

            // 1) IMPOSSIBLE DOWNWARD ABYSS (South half: X=-2.1..-5.1, Z=-0.9..+1.55)
            // Concrete safety parapet railing so player stares dramatically straight down into bottomless nonsense!
            CreateBox("Abyss_Parapet", chamber, new Vector3(-2.12f, 0.55f, 0.35f), new Vector3(0.14f, 1.10f, 2.40f), _matDarkMetalAct2);
            CreateBox("Abyss_GuardRail", chamber, new Vector3(-2.12f, 1.35f, 0.35f), new Vector3(0.08f, 0.08f, 2.40f), _matRustAct2, collider: false);
            var safetyBarrier = new GameObject("Abyss_SafetyBarrier");
            safetyBarrier.transform.SetParent(chamber, false);
            safetyBarrier.transform.localPosition = new Vector3(-2.12f, 1.6f, 0.35f);
            var sbCol = safetyBarrier.AddComponent<BoxCollider>();
            sbCol.size = new Vector3(0.14f, 3.2f, 2.40f);

            // Deep dark vertical shaft walls plunging to Y = -26m with fading crimson warning strips!
            CreateBox("Wall_Abyss_W", chamber, new Vector3(-5.18f, -13.0f, 0.35f), new Vector3(0.25f, 26.0f, 2.60f), _matMonsterDark, collider: false, castShadows: true);
            CreateBox("Wall_Abyss_S", chamber, new Vector3(-3.65f, -13.0f, -0.95f), new Vector3(3.20f, 26.0f, 0.25f), _matMonsterDark, collider: false, castShadows: true);
            CreateBox("Wall_Abyss_N", chamber, new Vector3(-3.65f, -13.0f, 1.62f), new Vector3(3.20f, 26.0f, 0.25f), _matMonsterDark, collider: false, castShadows: true);
            CreateBox("Wall_Abyss_E", chamber, new Vector3(-2.12f, -13.0f, 0.35f), new Vector3(0.25f, 26.0f, 2.60f), _matMonsterDark, collider: false, castShadows: true);
            for (int i = 0; i < 18; i++)
            {
                float dy = -0.5f - i * 1.15f;
                float dz = (i % 2 == 0) ? -0.25f : 0.95f;
                CreateBox($"Abyss_Step_{i}", chamber, new Vector3(-2.6f - (i % 4) * 0.55f, dy, dz), new Vector3(1.1f, 0.16f, 0.95f), _matDarkMetalAct2, collider: false);
            }
            for (int b = 0; b < 5; b++)
            {
                float by = -1.8f - b * 4.2f;
                var strip = CreateBox($"Abyss_Beacon_{b}", chamber, new Vector3(-4.95f, by, 0.35f), new Vector3(0.08f, 0.10f, 1.6f), _matMonsterEye, collider: false, castShadows: false);
                var mpb = new MaterialPropertyBlock();
                float fade = Mathf.Lerp(1.8f, 0.22f, b / 4f);
                mpb.SetColor("_EmissionColor", ArtPalette.SignalDanger * fade);
                strip.GetComponent<Renderer>().SetPropertyBlock(mpb);
            }

            // 2) ASCENDING ACT 4 STAIRS (North half: X=-2.1..-5.1, Z=+1.70..+4.20)
            // 10 crisp concrete steps rising gently Y=0 -> Y=+2.40m over 2.90m (slope ~39.6° < CharacterController 45° limit!)
            int steps = 10;
            for (int s = 0; s < steps; s++)
            {
                float sx = -2.24f - s * 0.29f;
                float sy = (s + 1) * 0.24f;
                CreateBox($"StairUp_Step_{s}", chamber, new Vector3(sx, sy * 0.5f, 2.95f), new Vector3(0.30f, sy, 2.40f), _matBrutalistWall, collider: false);
            }
            // Top landing leading straight into Act 4 glow
            CreateBox("FloorSlab_Act4Landing", chamber, new Vector3(-4.95f, 2.30f, 2.95f), new Vector3(0.95f, 0.20f, 2.40f), _matFloorAct2);
            // Smooth invisible ramp collider (~39.6°) so CharacterController sprints up smoothly without snagging!
            var rampGo = new GameObject("StairUp_WalkRamp");
            rampGo.transform.SetParent(chamber, false);
            rampGo.transform.localPosition = new Vector3(-3.55f, 1.15f, 2.95f);
            rampGo.transform.localRotation = Quaternion.Euler(0f, 0f, -39.6f);
            var rampCol = rampGo.AddComponent<BoxCollider>();
            rampCol.size = new Vector3(3.95f, 0.20f, 2.40f);

            // Bright cool-white/emerald overhead light bathing the ascending stairs (unscaled parent per Patch #1!)
            var upLightGo = new GameObject("StairsUp_DaylightBeacon");
            upLightGo.transform.SetParent(chamber, false);
            upLightGo.transform.localPosition = new Vector3(-4.5f, 5.4f, 2.95f);
            upLightGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var upLight = upLightGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                upLight, Color.Lerp(ArtPalette.LightOffice, ArtPalette.SignalSafeExit, 0.35f), 28f, 11.5f, 130f, 75f, LightShadows.Soft,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);

            // Trigger at the top landing to finish Act 3 -> tease Act 4!
            var trigGo = new GameObject("Act3CompleteTrigger");
            trigGo.transform.SetParent(chamber, false);
            trigGo.transform.localPosition = new Vector3(-4.75f, 3.8f, 2.95f);
            var tc = trigGo.AddComponent<BoxCollider>();
            tc.isTrigger = true;
            tc.size = new Vector3(1.1f, 2.6f, 2.4f);
            trigGo.AddComponent<Act3AbyssTrigger>();

            var kick = root.AddComponent<ExitStairsKickOpen>();
            kick.Configure(
                hinge,
                doorLeaf.GetComponent<Collider>(),
                plate.GetComponent<Renderer>(),
                hlShell.GetComponent<Renderer>(),
                beacon,
                _matStairsOpenFace,
                openAngleY: -108f);
        }
    }
}

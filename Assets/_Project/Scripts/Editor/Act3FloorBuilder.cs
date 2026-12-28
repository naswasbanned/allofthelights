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
            allSwitches.Add(BuildZoneAndSwitch("East Crossway", zonesRoot, switchesRoot, new[] { new Vector3(7.0f, 3.08f, -5.0f), new Vector3(7.0f, 3.08f, 1.0f), new Vector3(7.0f, 3.08f, 7.0f) }, new Vector3(5.18f, 1.45f, 3.1f), Quaternion.Euler(0f, 90f, 0f), ArtPalette.LightUncannyDim, 14f));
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

            var f11Entities = new GameObject("Entities").transform; f11Entities.SetParent(root.transform, false);
            var f11Wa = WeepingAngelSetupBuilder.SpawnWeepingAngel(f11Entities, "F11_WeepingAngel_Intro", new Vector3(-9.8f, 0f, -7.4f), 0f);
            if (f11Wa != null) f11Wa.ConfigureIntroGlide(new Vector3(-9.8f, 0f, -7.4f), new Vector3(-9.8f, 0f, -4.0f), 0.92f);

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
            // Pier centered at Z=4.8, depth=0.45 -> North face=5.025 -> mount at 5.025 + 0.060 = 5.085 (Patch #6!)
            allSwitches.Add(BuildZoneAndSwitch("Cage Core Pier", zonesRoot, switchesRoot, new[] { new Vector3(0.8f, 3.08f, 2.2f) }, new Vector3(0.8f, 1.45f, 5.085f), Quaternion.identity, ArtPalette.LightUncannyGreen, 13.5f, flicker: true));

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

            var f12Entities = new GameObject("Entities").transform; f12Entities.SetParent(root.transform, false);
            WeepingAngelSetupBuilder.SpawnWeepingAngel(f12Entities, "F12_WeepingAngel_OuterEast", new Vector3(12.5f, 0f, -2.0f), 0f);
            WeepingAngelSetupBuilder.SpawnWeepingAngel(f12Entities, "F12_WeepingAngel_MidNorth", new Vector3(2.0f, 0f, 7.0f), -90f);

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

            var f13Entities = new GameObject("Entities").transform; f13Entities.SetParent(root.transform, false);
            WeepingAngelSetupBuilder.SpawnWeepingAngel(f13Entities, "F13_WeepingAngel_SouthHall", new Vector3(7.5f, 0f, -2.5f), -90f);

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
        // FLOOR 13 CLIMAX SETPIECE: 2-Kick Fire Door + Repeating Atrium Abyss + Stairs UP!
        // Strictly inside Z >= -4.17 (clear of persistent Elevator cabin ending at Z = -4.30!)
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

            // Hinged steel fire door leaf (hinge on SOUTH jamb Z=-0.66 -> slams -96 deg flat against South wall,
            // leaving the ENTIRE vestibule open to the Abyss directly ahead & Act 4 stairs on the RIGHT!)
            var hinge = new GameObject("StairDoorHinge").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = new Vector3(-0.04f, 0f, -0.66f);
            var doorLeaf = CreateBox("StairDoor", hinge, new Vector3(0f, 1.1275f, 0.66f), new Vector3(0.14f, 2.305f, 1.44f), _matFrame);
            CreateBox("PushBar", hinge, new Vector3(0.10f, 1.02f, 0.66f), new Vector3(0.06f, 0.08f, 1.0f), _matElevator, collider: false);

            var plate = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plate.name = "LockedSignPlate";
            plate.transform.SetParent(hinge, false);
            plate.transform.localPosition = new Vector3(0.085f, 1.78f, 0.66f);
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

            // --- Exterior Stairwell Chamber & Colossal Repeating Liminal Atrium Abyss ---
            // Local coordinates relative to (-14.0, 0, -3.1):
            //   Elevator Cabin ends at world Z = -4.30 (local Z = -1.20)!
            //   Vestibule landing: X = -0.12..-2.14, Z = -0.95..+1.65 (world Z = -4.05..-1.45, clear!)
            //   Atrium void shaft: X = -2.35..-14.35 (12m), Z = +0.35..+12.35 (12m), outer face >= local -1.00 (world -4.10 -> 20cm CLEAR of Elevator!)
            //   Ascending Act 4 stairs (RIGHT / North +Z): X = -0.25..-2.05, Z = +1.65..+4.85 (Y = 0 -> +2.42m)
            // Keep AbyssStairwellChamber as a sibling of KickOpenExitStairs under Environment (same world position!)
            // so PlayerInteractor's GetComponentInParent<IInteractable>() NEVER leaks "Sealed — Hold Back the Fog"
            // onto stairwell walls, stairs, or the Next-Floor Exit Door!
            var chamber = new GameObject("AbyssStairwellChamber").transform;
            chamber.SetParent(env, false);
            chamber.position = root.transform.position;

            Material matParapetCream = GetOrCreateAbyssParapetMaterial();
            Material matAbyssAtrium = GetOrCreateAbyssAtriumMaterial();
            Mesh atriumMesh = GetOrCreateAbyssAtriumMesh();

            // Outer sealed structural walls around the vestibule + ascending stair shaft (TwoSided shadow casters -> zero bleed!)
            // Keep Wall_Stair_SideS strictly along vestibule (X=-2.48..0.0) so it NEVER clips the South atrium recessed bays!
            CreateBox("Wall_Stair_SideS", chamber, new Vector3(-1.24f, 2.4f, -1.07f), new Vector3(2.48f, 9.6f, 0.24f), _matBrutalistWall);
            CreateBox("Wall_Stair_ReturnE_Top", chamber, new Vector3(-0.12f, 4.75f, 0.35f), new Vector3(0.24f, 4.9f, 2.90f), _matBrutalistWall);
            CreateBox("Wall_Stair_ReturnE_Stairs", chamber, new Vector3(-0.12f, 3.2f, 4.00f), new Vector3(0.24f, 7.6f, 4.90f), _matBrutalistWall);
            CreateBox("Wall_Stair_NorthEnd", chamber, new Vector3(-1.18f, 3.2f, 6.47f), new Vector3(2.36f, 7.6f, 0.24f), _matBrutalistWall);
            CreateBox("CeilingSlab_Stair", chamber, new Vector3(-1.18f, 6.85f, 2.75f), new Vector3(2.36f, 0.26f, 7.65f), _matCeilingAct2);

            // Entry landing right inside the kicked-open door
            CreateBox("FloorSlab_Landing", chamber, new Vector3(-1.13f, -0.10f, 0.35f), new Vector3(2.04f, 0.20f, 2.64f), _matFloorAct2);

            // 1) THICK CREAM CONCRETE PARAPET LEDGE (zero Z-fighting: exact non-overlapping Z bounds + 6mm X inset!)
            // Solid South cheek seals X=-2.26, Z=[-1.02, +0.34] so the outer South face of the atrium shaft is never exposed!
            CreateBox("Abyss_SouthCheek", chamber, new Vector3(-2.26f, 2.50f, -0.34f), new Vector3(0.28f, 5.20f, 1.36f), _matBrutalistWall);
            CreateBox("Abyss_ParapetBody", chamber, new Vector3(-2.26f, 0.48f, 1.015f), new Vector3(0.274f, 0.98f, 1.35f), matParapetCream);
            CreateBox("Abyss_ParapetCap", chamber, new Vector3(-2.26f, 1.01f, 1.015f), new Vector3(0.34f, 0.10f, 1.35f), matParapetCream);
            // Low balustrade along West edge of the ascending stairs (exact Z=[+1.69, +6.35], zero overlap with parapet or NorthEnd!)
            CreateBox("Abyss_StairParapet", chamber, new Vector3(-2.22f, 1.65f, 4.02f), new Vector3(0.26f, 3.50f, 4.66f), matParapetCream);
            // Invisible safety collider keeping player cleanly behind the parapet edge
            var safetyBarrier = new GameObject("Abyss_SafetyBarrier");
            safetyBarrier.transform.SetParent(chamber, false);
            safetyBarrier.transform.localPosition = new Vector3(-2.26f, 1.85f, 0.36f);
            var sbCol = safetyBarrier.AddComponent<BoxCollider>();
            sbCol.size = new Vector3(0.28f, 3.7f, 2.66f);

            // 2) COLOSSAL REPEATING YELLOW-OCHRE LIMINAL ATRIUM ABYSS (1 draw call combined 3D mesh, 0 extra lights!)
            var atriumGo = new GameObject("Abyss_AtriumShaft");
            atriumGo.transform.SetParent(chamber, false);
            atriumGo.transform.localPosition = Vector3.zero;
            var mf = atriumGo.AddComponent<MeshFilter>();
            mf.sharedMesh = atriumMesh;
            var mr = atriumGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = matAbyssAtrium;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            // Soft warm ochre bounce Spot lighting the cream parapet foreground & landing (unscaled parent per Patch #1!)
            var ledgeLightGo = new GameObject("Abyss_ParapetWarmBounce");
            ledgeLightGo.transform.SetParent(chamber, false);
            ledgeLightGo.transform.localPosition = new Vector3(-0.85f, 4.30f, 0.45f);
            ledgeLightGo.transform.localRotation = Quaternion.Euler(78f, -90f, 0f);
            var ledgeLight = ledgeLightGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                ledgeLight, new Color(0.92f, 0.88f, 0.68f), 9.5f, 8.8f, 128f, 68f, LightShadows.Soft,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);

            // 3) ASCENDING ACT 4 STAIRS (RIGHT / North +Z: X = -0.25..-2.05, Z = +1.65..+4.85)
            // 11 concrete steps rising Y=0 -> Y=+2.42m over 3.20m (slope ~37.1° < CharacterController 45° limit!)
            const int steps = 11;
            const float run = 3.20f;
            const float rise = 2.42f;
            float stepD = run / steps;
            float stepH = rise / steps;
            for (int s = 0; s < steps; s++)
            {
                float sz = 1.65f + (s + 0.5f) * stepD;
                float sy = (s + 1) * stepH;
                CreateBox($"StairUp_Step_{s}", chamber, new Vector3(-1.15f, sy * 0.5f, sz), new Vector3(1.80f, sy, stepD + 0.02f), _matBrutalistWall, collider: false);
            }
            // Top landing leading straight into Act 4 glow
            CreateBox("FloorSlab_Act4Landing", chamber, new Vector3(-1.15f, rise - 0.10f, 5.60f), new Vector3(1.84f, 0.20f, 1.54f), _matFloorAct2);
            // Smooth invisible ramp collider (~37.1°) so CharacterController sprints straight UP without snagging!
            var rampGo = new GameObject("StairUp_WalkRamp");
            rampGo.transform.SetParent(chamber, false);
            rampGo.transform.localPosition = new Vector3(-1.15f, rise * 0.5f - 0.08f, 1.65f + run * 0.5f);
            rampGo.transform.localRotation = Quaternion.Euler(-37.1f, 0f, 0f);
            var rampCol = rampGo.AddComponent<BoxCollider>();
            rampCol.size = new Vector3(1.82f, 0.20f, Mathf.Sqrt(run * run + rise * rise) + 0.2f);

            // Bright cool-white/emerald overhead light bathing the top landing (unscaled parent per Patch #1!)
            var upLightGo = new GameObject("StairsUp_DaylightBeacon");
            upLightGo.transform.SetParent(chamber, false);
            upLightGo.transform.localPosition = new Vector3(-1.15f, 5.20f, 5.20f);
            upLightGo.transform.localRotation = Quaternion.Euler(88f, 180f, 0f);
            var upLight = upLightGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                upLight, Color.Lerp(ArtPalette.LightOffice, ArtPalette.SignalSafeExit, 0.32f), 28.0f, 12.5f, 140f, 80f, LightShadows.Soft,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);

            // Second angled Spot aimed straight North-Down onto ALL 11 stair risers & treads so zero step falls pitch-black!
            var stairFillGo = new GameObject("StairsUp_StepFill");
            stairFillGo.transform.SetParent(chamber, false);
            stairFillGo.transform.localPosition = new Vector3(-1.15f, 3.60f, 1.80f);
            stairFillGo.transform.localRotation = Quaternion.Euler(42f, 0f, 0f);
            var stairFill = stairFillGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                stairFill, Color.Lerp(ArtPalette.LightOffice, ArtPalette.SignalSafeExit, 0.22f), 18.0f, 10.5f, 125f, 70f, LightShadows.Soft,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);

            // 4) FULL UNBROKEN KICK #2 + DOOR SLAM + LOWER/UPPER MIRRORED ABYSS CUTSCENE (ends solidly on bottom landing!)
            var cutGo = new GameObject("AbyssCutsceneTrigger");
            cutGo.transform.SetParent(chamber, false);
            cutGo.transform.localPosition = new Vector3(-1.15f, 1.40f, 0.15f);
            var cutCol = cutGo.AddComponent<BoxCollider>();
            cutCol.isTrigger = true;
            cutCol.size = new Vector3(1.65f, 2.8f, 2.15f);
            var cutTrig = cutGo.AddComponent<AbyssCutsceneTrigger>();
            cutTrig.Configure(
                root.transform,
                localParapet: new Vector3(-2.46f, 1.98f, 1.00f),
                yawAbyss: -50f,
                pitchDownAbyss: -60f,
                pitchUpAbyss: 60f,
                fovAbyss: 84f,
                localEndPlayer: new Vector3(-1.45f, 0.05f, 0.90f),
                yawEnd: 10f,
                pitchEnd: 13f);

            // 5) Next-Floor Exit Door at top landing (player climbs the remaining steps after cutscene to enter!)
            var exitDoorGo = new GameObject("NextFloorExitDoor");
            exitDoorGo.transform.SetParent(chamber, false);
            exitDoorGo.transform.localPosition = new Vector3(-1.15f, rise, 6.26f);
            CreateBox("ExitFrame_L", exitDoorGo.transform, new Vector3(-0.74f, 1.15f, 0f), new Vector3(0.10f, 2.30f, 0.18f), _matFrame, collider: false, castShadows: true);
            CreateBox("ExitFrame_R", exitDoorGo.transform, new Vector3( 0.74f, 1.15f, 0f), new Vector3(0.10f, 2.30f, 0.18f), _matFrame, collider: false, castShadows: true);
            CreateBox("ExitFrame_T", exitDoorGo.transform, new Vector3(0f, 2.30f, 0f), new Vector3(1.58f, 0.10f, 0.18f), _matFrame, collider: false, castShadows: true);
            var nextLeaf = CreateBox("ExitDoorLeaf", exitDoorGo.transform, new Vector3(0f, 1.12f, 0.02f), new Vector3(1.38f, 2.24f, 0.09f), _matDarkMetalAct2, collider: false, castShadows: true);
            CreateBox("ExitDoorBar", exitDoorGo.transform, new Vector3(0f, 1.02f, -0.06f), new Vector3(0.95f, 0.07f, 0.07f), _matElevator, collider: false);
            var nextSign = GameObject.CreatePrimitive(PrimitiveType.Quad);
            nextSign.name = "NextFloorExitSign";
            nextSign.transform.SetParent(exitDoorGo.transform, false);
            nextSign.transform.localPosition = new Vector3(0f, 2.74f, -0.04f);
            nextSign.transform.localRotation = Quaternion.identity; // Faces -Z (straight down the stairs toward player!)
            nextSign.transform.localScale = new Vector3(1.05f, 0.34f, 1f);
            nextSign.GetComponent<Renderer>().sharedMaterial = _matExitSignFace;
            Object.DestroyImmediate(nextSign.GetComponent<Collider>());
            var tc = exitDoorGo.AddComponent<BoxCollider>();
            tc.isTrigger = true;
            tc.center = new Vector3(0f, 1.25f, -0.35f);
            tc.size = new Vector3(1.65f, 2.5f, 1.05f);
            exitDoorGo.AddComponent<Act3AbyssTrigger>();

            // Warm-emerald Spot accent highlighting the Next-Floor Exit Door (unscaled parent per Patch #1!)
            var exitDoorLightGo = new GameObject("NextFloorExitDoor_Glow");
            exitDoorLightGo.transform.SetParent(chamber, false);
            exitDoorLightGo.transform.localPosition = new Vector3(-1.15f, rise + 2.45f, 5.45f);
            exitDoorLightGo.transform.localRotation = Quaternion.Euler(52f, 0f, 0f);
            var exitDoorLight = exitDoorLightGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                exitDoorLight, ArtPalette.SignalSafeExit, 14.0f, 7.5f, 115f, 60f, LightShadows.Soft,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);

            var kick = root.AddComponent<ExitStairsKickOpen>();
            kick.Configure(
                hinge,
                doorLeaf.GetComponent<Collider>(),
                plate.GetComponent<Renderer>(),
                hlShell.GetComponent<Renderer>(),
                beacon,
                _matStairsOpenFace,
                openAngleY: -96f,
                cutsceneTrigger: cutTrig);
        }

        private static Material GetOrCreateAbyssParapetMaterial()
        {
            const string matPath = "Assets/_Project/Materials/Act3/Mat_AbyssParapetCream.mat";
            EnsureDirectory("Assets/_Project/Materials/Act3");
            var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                UnityEditor.AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetColor("_BaseColor", new Color(0.86f, 0.84f, 0.72f, 1f)); // Warm matte cream concrete ledge
            mat.SetFloat("_Smoothness", 0.14f);
            mat.SetFloat("_Metallic", 0.0f);
            mat.SetFloat("_EnvironmentReflections", 0.1f);
            UnityEditor.EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateAbyssAtriumMaterial()
        {
            const string matPath = "Assets/_Project/Materials/Act3/Mat_AbyssAtrium.mat";
            EnsureDirectory("Assets/_Project/Materials/Act3");
            var shader = Shader.Find("AllOfTheLights/AbyssAtriumLiminal");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                UnityEditor.AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            mat.SetColor("_TopColor", new Color(0.69f, 0.65f, 0.42f, 1f));  // Muted liminal yellow-ochre horizon
            mat.SetColor("_MidColor", new Color(0.24f, 0.23f, 0.13f, 1f));  // Murky olive descent & ascent
            mat.SetColor("_VoidColor", new Color(0.010f, 0.010f, 0.008f, 1f)); // Symmetrical pitch void top & bottom
            mat.SetFloat("_TopY", 1.6f);    // Horizon Y center
            mat.SetFloat("_BottomY", 40.0f); // Symmetrical half-void distance down & up!
            mat.SetFloat("_FadePower", 1.45f);
            mat.SetFloat("_RoomSeed", 0.42f);
            UnityEditor.EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureDirectory(string assetFolder)
        {
            string[] parts = assetFolder.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!UnityEditor.AssetDatabase.IsValidFolder(next))
                    UnityEditor.AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }

        private static Mesh GetOrCreateAbyssAtriumMesh()
        {
            const string meshPath = "Assets/_Project/Models/Act3/AbyssAtriumShaft.asset";
            EnsureDirectory("Assets/_Project/Models/Act3");

            var verts = new List<Vector3>(16384);
            var norms = new List<Vector3>(16384);
            var tris = new List<int>(24576);

            // Shaft interior clear opening: X in [-14.35, -2.35] (12m), Z in [+0.35, +12.35] (12m)
            // MIRRORED VERTICAL ABYSS: 18 LOWER tiers + 18 UPPER tiers = 36 tiers (Y = -52.8m .. +55.2m)!
            // With recess=1.15 + backwall=0.20, outer South face is local Z = -1.00 (world Z = -4.10 -> 20cm clear of Elevator Z=-4.30!)
            const float xMin = -14.35f;
            const float xMax = -2.35f;
            const float zMin = 0.35f;
            const float zMax = 12.35f;
            const int tiers = 36;
            const float tierH = 3.0f;
            const float topY = 55.2f;
            const float slabT = 0.24f;
            const float recess = 1.15f;
            const float pierW = 0.22f;
            const int bays = 6;
            const float baySpan = 12.0f / bays;

            void AddBox(Vector3 center, Vector3 size)
            {
                Vector3 h = size * 0.5f;
                Vector3 p000 = center + new Vector3(-h.x, -h.y, -h.z);
                Vector3 p100 = center + new Vector3( h.x, -h.y, -h.z);
                Vector3 p010 = center + new Vector3(-h.x,  h.y, -h.z);
                Vector3 p110 = center + new Vector3( h.x,  h.y, -h.z);
                Vector3 p001 = center + new Vector3(-h.x, -h.y,  h.z);
                Vector3 p101 = center + new Vector3( h.x, -h.y,  h.z);
                Vector3 p011 = center + new Vector3(-h.x,  h.y,  h.z);
                Vector3 p111 = center + new Vector3( h.x,  h.y,  h.z);

                void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
                {
                    int idx = verts.Count;
                    verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                    norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
                    tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                    tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
                }

                Quad(p011, p111, p110, p010, Vector3.up);
                Quad(p000, p100, p101, p001, Vector3.down);
                Quad(p100, p110, p111, p101, Vector3.right);
                Quad(p001, p011, p010, p000, Vector3.left);
                Quad(p101, p111, p011, p001, Vector3.forward);
                Quad(p000, p010, p110, p100, Vector3.back);
            }

            // Build all 4 repeating balcony-bay walls tier by tier
            for (int t = 0; t < tiers; t++)
            {
                float yBot = topY - (t + 1) * tierH;
                float yMid = yBot + tierH * 0.5f;
                float ySlab = yBot + slabT * 0.5f;

                bool overlapsStairOpening = (yBot < 7.0f) && (yBot + tierH > -1.8f);

                // --- Continuous balcony ledge slabs on all 4 sides ---
                AddBox(new Vector3(xMin - recess * 0.5f, ySlab, (zMin + zMax) * 0.5f), new Vector3(recess, slabT, 12.0f + recess * 2f));
                AddBox(new Vector3((xMin + xMax) * 0.5f, ySlab, zMax + recess * 0.5f), new Vector3(12.0f, slabT, recess));
                AddBox(new Vector3((xMin + xMax) * 0.5f, ySlab, zMin - recess * 0.5f), new Vector3(12.0f, slabT, recess));
                // Skip East balcony slab ONLY where vestibule doorway & ascending stairwell intersect (-1.8..+7.0m, Z < 6.70)
                if (!overlapsStairOpening)
                    AddBox(new Vector3(xMax + recess * 0.5f, ySlab, (zMin + zMax) * 0.5f), new Vector3(recess, slabT, 12.0f));
                else
                    AddBox(new Vector3(xMax + recess * 0.5f, ySlab, (6.70f + zMax) * 0.5f), new Vector3(recess, slabT, zMax - 6.70f));

                // --- Recessed outer back walls behind all bays ---
                AddBox(new Vector3(xMin - recess - 0.10f, yMid, (zMin + zMax) * 0.5f), new Vector3(0.20f, tierH, 12.0f + recess * 2f + 0.4f));
                AddBox(new Vector3((xMin + xMax) * 0.5f, yMid, zMax + recess + 0.10f), new Vector3(12.0f + recess * 2f + 0.4f, tierH, 0.20f));
                AddBox(new Vector3((xMin + xMax) * 0.5f, yMid, zMin - recess - 0.10f), new Vector3(12.0f + recess * 2f + 0.4f, tierH, 0.20f));
                if (!overlapsStairOpening)
                    AddBox(new Vector3(xMax + recess + 0.10f, yMid, (zMin + zMax) * 0.5f), new Vector3(0.20f, tierH, 12.0f + recess * 2f + 0.4f));
                else
                    AddBox(new Vector3(xMax + recess + 0.10f, yMid, (6.70f + zMax) * 0.5f), new Vector3(0.20f, tierH, zMax - 6.70f + 0.2f));

                // --- Vertical bay divider mullions (creating the crisp grid in reference photo!) ---
                for (int b = 0; b <= bays; b++)
                {
                    float bz = zMin + b * baySpan;
                    float bx = xMin + b * baySpan;

                    // West wall mullions
                    AddBox(new Vector3(xMin - recess * 0.5f, yMid, bz), new Vector3(recess, tierH, pierW));
                    // North wall mullions
                    AddBox(new Vector3(bx, yMid, zMax + recess * 0.5f), new Vector3(pierW, tierH, recess));
                    // South wall mullions
                    AddBox(new Vector3(bx, yMid, zMin - recess * 0.5f), new Vector3(pierW, tierH, recess));
                    // East wall mullions (keep doorway + stair parapet opening clear)
                    if (!overlapsStairOpening || bz > 6.35f)
                        AddBox(new Vector3(xMax + recess * 0.5f, yMid, bz), new Vector3(recess, tierH, pierW));
                }

                // Subtle desk/column silhouettes in tiers nearest eye horizon for eerie architectural scale!
                if (Mathf.Abs(yMid - 1.5f) < 18.0f)
                {
                    for (int b = 0; b < bays; b++)
                    {
                        if (((t * 7 + b * 3) % 5) == 0)
                        {
                            float bz = zMin + (b + 0.5f) * baySpan;
                            AddBox(new Vector3(xMin - recess * 0.6f, yBot + slabT + 0.38f, bz), new Vector3(0.55f, 0.76f, 0.85f));
                        }
                        if (((t * 5 + b * 11) % 6) == 0)
                        {
                            float bx = xMin + (b + 0.5f) * baySpan;
                            AddBox(new Vector3(bx, yBot + slabT + 0.40f, zMax + recess * 0.6f), new Vector3(0.85f, 0.80f, 0.55f));
                        }
                    }
                }
            }

            // Bottom pitch-black void floor cap & upper pitch-black void ceiling cap (symmetrical, clear of Elevator!)
            float botY = topY - tiers * tierH;
            float capSpan = 12.0f + (recess + 0.20f) * 2f;
            AddBox(new Vector3((xMin + xMax) * 0.5f, botY - 0.15f, (zMin + zMax) * 0.5f), new Vector3(capSpan, 0.30f, capSpan));
            AddBox(new Vector3((xMin + xMax) * 0.5f, topY + 0.15f, (zMin + zMax) * 0.5f), new Vector3(capSpan, 0.30f, capSpan));

            var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
            {
                existing.Clear();
                existing.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                existing.SetVertices(verts);
                existing.SetNormals(norms);
                existing.SetTriangles(tris, 0);
                existing.RecalculateBounds();
                existing.UploadMeshData(false);
                UnityEditor.EditorUtility.SetDirty(existing);
                return existing;
            }

            var mesh = new Mesh
            {
                name = "AbyssAtriumShaft",
                indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            UnityEditor.AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }
    }
}

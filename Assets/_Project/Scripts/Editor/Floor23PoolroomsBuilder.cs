using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Unified Curved-Geometry Builder for Act 5 Floor 23 ("Poolrooms — Serpentine Journey").
    /// Single-source procedural geometry from PoolSerpentineLayout.Waypoints:
    ///   - Open-water decks (Ch 2+3, Ch 5, Ch 9) built from arc-filleted polylines (inner radius >= width/2)
    ///     with continuous 6-segment rounded bullnose pool coping & full-depth grounded plinths!
    ///   - Enclosed corridors (Ch 1, Ch 4, Ch 6, Ch 7, Ch 8) built via CreateCurvedCorridorMesh:
    ///     single watertight floor+wall+ceiling ribbon, inner arc radius >= 0.85m, curved sanitary baseboards,
    ///     and 5-segment curved wall-to-ceiling coves -> ZERO box-to-box interpenetration, ZERO sharp corners, ZERO voids!
    ///   - True 16-segment semicircular curved arches (CreateTrueCurvedArchMesh) for Ch 3, Ch 8 & Landmarks!
    ///   - Grand Ocean & Ch 10 walls finished with curved vertical corner fillets (>= 1.2m) & ceiling coves!
    ///   - Fixes all 4 user bugs: Ch 8 ghost sky wall moved strictly outside Wall_Ocean_E (X=68.38),
    ///     Ch 7->8 stair bottom floor continuous, Ch 7 underwater glass sealed flush, dry stairs free of fake caustics!
    /// </summary>
    public static class Floor23PoolroomsBuilder
    {
        private const string MatDir = "Assets/_Project/Materials/Act5";
        private const string PrefabDir = "Assets/_Project/Prefabs/Floors";
        private const string PropDir = "Assets/_Project/Prefabs/Props";
        private const string PoolMeshDir = "Assets/_Project/Models/Poolrooms_F23_V4";
        private const string CfgDir = "Assets/_Project/ScriptableObjects";
        private const string DefDir = "Assets/_Project/ScriptableObjects/Floors";
        private const float OceanFloorY = -2.60f;
        private const float OceanH = 10.6f;

        private static Material _matSwPoly, _matSwScrew, _matSwRecess, _matSwLens;
        private static AudioClip _swAudio;

        [MenuItem("All of the Lights/Rebuild Floor 23 (Serpentine Journey)")]
        public static void BuildMenu()
        {
            Build();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var m = PoolSerpentineLayout.ComputeMetrics();
            Debug.Log($"[Floor23PoolroomsBuilder] Rebuilt Curved Serpentine Journey: len={m.totalLen:F1}m, ratio={m.ratio:F2}:1, turns120={m.turns120}");
        }

        public static FloorDefinitionSO Build()
        {
            Directory.CreateDirectory(PoolMeshDir);
            PoolroomsPropsBuilder.BuildAll();

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var matTile = LoadOrFallback($"{MatDir}/Mat_Pool_WhiteTile.mat", lit, ArtPalette.PoolTileIvory);
            var matTileCol = LoadOrFallback($"{MatDir}/Mat_Pool_ColumnTile.mat", lit, ArtPalette.PoolTileIvory);
            var matTileFloor = LoadOrFallback($"{MatDir}/Mat_Pool_FloorTile.mat", lit, ArtPalette.PoolTileFloorIvory);
            var matWarmTile = LoadOrFallback($"{MatDir}/Mat_Pool_WarmTile.mat", lit, ArtPalette.PoolTileWarmNat);
            var matDrainedTile = MakeDryTileMat($"{MatDir}/Mat_Pool_DrainedBasinTile.mat", matTileFloor);
            var matDryWarmTile = MakeDryTileMat($"{MatDir}/Mat_Pool_DryWarmTile.mat", matWarmTile);
            var matWater = LoadOrFallback($"{MatDir}/Mat_Pool_Water.mat", lit, ArtPalette.PoolWaterShallow);
            var matIndWall = MakeSimpleMat($"{MatDir}/Mat_Pool_IndustrialWall.mat", lit, new Color(0.50f, 0.54f, 0.52f), 0.22f, 0.0f);
            var matIndFloor = MakeSimpleMat($"{MatDir}/Mat_Pool_IndustrialFloor.mat", lit, new Color(0.30f, 0.33f, 0.32f), 0.28f, 0.05f);
            var matLaneStripe = MakeSimpleMat($"{MatDir}/Mat_Pool_LaneStripe.mat", lit, new Color(0.11f, 0.28f, 0.30f), 0.30f, 0.0f);
            var matDarkTrim = MakeSimpleMat($"{MatDir}/Mat_Pool_DarkTrim.mat", lit, new Color(0.18f, 0.20f, 0.20f), 0.35f, 0.40f);
            var matPipeSteel = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Pool_LadderSteel.mat")
                            ?? MakeSimpleMat($"{MatDir}/Mat_Pool_PipeFallback.mat", lit, ArtPalette.PoolLadderSteel, 0.80f, 0.88f);
            var matBrass = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Props/Mat_Prop_GaugeBrass.mat")
                        ?? MakeSimpleMat($"{MatDir}/Mat_Pool_BrassFallback.mat", lit, new Color(0.76f, 0.62f, 0.32f), 0.72f, 0.85f);
            var matEmissiveWarm = MakeEmissiveMat($"{MatDir}/Mat_Pool_PanelWarm.mat", lit, ArtPalette.PoolSkylightWarm, ArtPalette.PoolSunKeyWarm * 1.85f);
            var matAmberCue = MakeEmissiveMat($"{MatDir}/Mat_Pool_AmberCue.mat", lit, ArtPalette.ElevatorButtonAmber, ArtPalette.ElevatorButtonAmber * 2.1f);
            var matTealCue = MakeEmissiveMat($"{MatDir}/Mat_Pool_TealBeacon.mat", lit, ArtPalette.PoolWaterShallow, ArtPalette.PoolWaterShallow * 1.9f);
            // Pure blinding-white UNLIT HDR exterior light source behind giant windows (never turns grey/shadowed!)
            Shader unlitSh = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;
            var matSkyGlow = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Pool_DaylightSkyGlow.mat") ?? new Material(unlitSh);
            matSkyGlow.shader = unlitSh;
            matSkyGlow.SetColor("_BaseColor", new Color(2.8f, 2.78f, 2.72f, 1.0f));
            if (!AssetDatabase.Contains(matSkyGlow)) AssetDatabase.CreateAsset(matSkyGlow, $"{MatDir}/Mat_Pool_DaylightSkyGlow.mat");
            EditorUtility.SetDirty(matSkyGlow);
            var matWindowGlass = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Pool_ClerestoryGlass.mat")
                              ?? MakeTransparentMat($"{MatDir}/Mat_Pool_ClerestoryGlass.mat", lit, new Color(0.95f, 0.97f, 0.98f, 0.14f));
            matWindowGlass.DisableKeyword("_EMISSION");
            matWindowGlass.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(matWindowGlass);
            var matLightShaft = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Pool_LightShaft.mat");
            if (matLightShaft != null)
            {
                matLightShaft.SetColor("_ShaftColor", new Color(1.0f, 0.99f, 0.95f, 1.0f));
                matLightShaft.SetFloat("_Intensity", 0.022f);
                matLightShaft.SetFloat("_FadePower", 2.2f);
                EditorUtility.SetDirty(matLightShaft);
            }
            var matUnderwaterGlass = MakeTransparentMat($"{MatDir}/Mat_Pool_UnderwaterGlass.mat", lit, new Color(0.24f, 0.72f, 0.68f, 0.26f));

            _matSwPoly = LoadOrFallback("Assets/_Project/Materials/Mat_SwitchPolymer.mat", lit, ArtPalette.SwitchBodyWhite);
            _matSwScrew = LoadOrFallback("Assets/_Project/Materials/Mat_SwitchScrewMetal.mat", lit, new Color(0.84f, 0.87f, 0.90f));
            _matSwRecess = LoadOrFallback("Assets/_Project/Materials/Mat_SwitchRecessDark.mat", lit, new Color(0.06f, 0.07f, 0.08f));
            _matSwLens = LoadOrFallback("Assets/_Project/Materials/Mat_SwitchIndicatorLens.mat", lit, new Color(0.02f, 0.72f, 0.14f));
            _swAudio = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_SwitchToggle_371372.mp3");
            var dirCloudCookie = PoolroomsProceduralGeometry.EnsureCloudDirCookie();

            var root = new GameObject("Floor_23_Poolrooms");
            var fir = root.AddComponent<FloorInstanceRoot>();
            var floors = MakeChild(root.transform, "Geometry/Floors");
            var ceilings = MakeChild(root.transform, "Geometry/Ceilings");
            var walls = MakeChild(root.transform, "Geometry/Walls");
            var guards = MakeChild(root.transform, "Geometry/WaterGuards");
            var waterRoot = MakeChild(root.transform, "Water");
            var openings = MakeChild(root.transform, "Part2_Openings");
            var landmarks = MakeChild(root.transform, "Landmarks");
            var props = MakeChild(root.transform, "Props");
            var lights = MakeChild(root.transform, "Lights");
            var switchesRoot = MakeChild(root.transform, "LightSwitches");
            var zonesRoot = MakeChild(root.transform, "LightZones");

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.position = PoolSerpentineLayout.SpawnPos;
            spawn.rotation = Quaternion.Euler(0f, PoolSerpentineLayout.SpawnYaw, 0f);

            // =================================================================
            // 1. GRAND POOL OCEAN SHELL — 100% OPEN WATER + GIANT SOUTH CATHEDRAL WINDOWS!
            //    NO mid-ocean box! ONE single monumental Directional Sun pours through giant
            //    pure-white South windows (Wall_Ocean_S, Z=-6) across the entire open ocean!
            // =================================================================
            CreateBox("Floor_OceanDeep", floors, new Vector3(1.0f, OceanFloorY - 0.10f, 39.0f), new Vector3(136.0f, 0.20f, 92.0f), matTileFloor, true);

            // GIANT Cathedral Windows on South wall (Z = -6.0, 4 massive 16m x 7.6m pure-white daylight bays!)
            Vector3 sunDirVec = Quaternion.Euler(12.5f, 20.0f, 0f) * Vector3.forward;
            BuildGiantWindowWallX(walls, openings, "OceanS", -66f, 68f, -6f,
                new[] { -46f, -20f, 6f, 32f }, 16.0f, 1.0f, 8.6f, OceanFloorY, OceanH,
                +1f, sunDirVec, 34f, matTile, matWindowGlass, matPipeSteel, matSkyGlow, matLightShaft);

            AddWallSegZ(walls, "Wall_Ocean_W_S", -66f, -6f, -2.1f, OceanFloorY, OceanH - OceanFloorY, matTile);
            CreateBox("Header_Ch1_ToOcean", walls, new Vector3(-66f, 3.2f + (OceanH - 3.2f) * 0.5f, 0f), new Vector3(0.28f, OceanH - 3.2f, 4.24f), matTile, true);
            AddWallSegZ(walls, "Wall_Ocean_W_Mid", -66f, 2.1f, 84f, OceanFloorY, OceanH - OceanFloorY, matTile);
            AddWallSegX(walls, "Wall_Ocean_N_W", -66f, -22.4f, 84f, OceanFloorY, OceanH - OceanFloorY, matTile);
            CreateBox("Header_Ch9_ToCh10", walls, new Vector3(-20f, 8.6f + (OceanH - 8.6f) * 0.5f, 84f), new Vector3(4.84f, OceanH - 8.6f, 0.28f), matTile, true);
            AddWallSegX(walls, "Wall_Ocean_N_E", -17.6f, 68f, 84f, OceanFloorY, OceanH - OceanFloorY, matTile);

            // East wall (X=+68.0) SEALED SOLID (only Ch 7->8 and Ch 8->9 portals)
            AddWallSegZ(walls, "Wall_Ocean_E_S", 68f, -6f, 1.9f, OceanFloorY, OceanH - OceanFloorY, matTile);
            CreateBox("Header_Ch7_ExitE", walls, new Vector3(68f, 1.2f + (OceanH - 1.2f) * 0.5f, 4.0f), new Vector3(0.28f, OceanH - 1.2f, 4.24f), matTile, true);
            AddWallSegZ(walls, "Wall_Ocean_E_Mid", 68f, 6.1f, 69.8f, OceanFloorY, OceanH - OceanFloorY, matTile);
            CreateBox("Header_Ch8_ToCh9", walls, new Vector3(68f, 3.5f + (OceanH - 3.5f) * 0.5f, 72.0f), new Vector3(0.28f, OceanH - 3.5f, 4.44f), matTile, true);
            AddWallSegZ(walls, "Wall_Ocean_E_N", 68f, 74.2f, 84f, OceanFloorY, OceanH - OceanFloorY, matTile);

            // Smooth 1.8m concave vertical fillets at all 4 Grand Pool Ocean room corners + sweeping ceiling coves!
            PoolroomsMeshUtil.CreateVerticalCornerFillet("Fillet_Ocean_SW", walls, new Vector3(-65.86f, 0f, -5.86f), OceanFloorY, OceanH, 1.8f, 0f, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateVerticalCornerFillet("Fillet_Ocean_SE", walls, new Vector3( 67.86f, 0f, -5.86f), OceanFloorY, OceanH, 1.8f, 90f, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateVerticalCornerFillet("Fillet_Ocean_NE", walls, new Vector3( 67.86f, 0f, 83.86f), OceanFloorY, OceanH, 1.8f, 180f, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateVerticalCornerFillet("Fillet_Ocean_NW", walls, new Vector3(-65.86f, 0f, 83.86f), OceanFloorY, OceanH, 1.8f, 270f, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateSplineCeilingCove("Cove_Ocean_S", ceilings, new List<Vector2> { new Vector2(-65.8f, -5.8f), new Vector2(67.8f, -5.8f) }, OceanH, 1.6f, false, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateSplineCeilingCove("Cove_Ocean_N", ceilings, new List<Vector2> { new Vector2(67.8f, 83.8f), new Vector2(-65.8f, 83.8f) }, OceanH, 1.6f, false, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateSplineCeilingCove("Cove_Ocean_W", ceilings, new List<Vector2> { new Vector2(-65.8f, 83.8f), new Vector2(-65.8f, -5.8f) }, OceanH, 1.6f, false, matTile, PoolMeshDir);

            // Grand Ocean Ceiling SEALED SOLID (no overhead sky wash; all daylight enters sideways through giant windows!)
            CreateBox("Ceil_Ocean_Solid", ceilings, new Vector3(1f, OceanH + 0.15f, 39f), new Vector3(136.4f, 0.30f, 92.4f), matTile, true);

            // Watertight non-overlapping Ocean Water Panels (Y=-0.05m, strictly OUTSIDE Ch 6 dry basin & Ch 7 underwater glass!)
            var waterRenderers = new List<Renderer>();
            void AddWaterPanel(string name, float x0, float x1, float z0, float z1)
            {
                var wp = CreateBox(name, waterRoot, new Vector3((x0 + x1) * 0.5f, -0.05f, (z0 + z1) * 0.5f),
                    new Vector3(x1 - x0, 0.02f, z1 - z0), matWater, false);
                var r = wp.GetComponent<Renderer>(); r.shadowCastingMode = ShadowCastingMode.Off;
                waterRenderers.Add(r);
            }
            AddWaterPanel("Water_Ocean_MainW", -65.8f, 30.50f, -5.8f, 83.8f);
            AddWaterPanel("Water_Ocean_Ch7Glass", 30.50f, 31.78f, -5.8f, 18.60f); // stops cleanly outside Ch 7 glass!
            AddWaterPanel("Water_Ocean_SE_Rim", 31.78f, 67.80f, -5.8f, 1.65f);
            // Split NorthMid cleanly around the rounded Ch 6 inner cofferdam corner (zero water triangle poking into Ch 6!)
            AddWaterPanel("Water_Ocean_NorthMid_W", 30.50f, 49.40f, 25.65f, 83.8f);
            AddWaterPanel("Water_Ocean_NorthMid_E", 49.40f, 50.32f, 27.10f, 83.8f);
            AddWaterPanel("Water_Ocean_NE_Far", 50.32f, 67.80f, 57.60f, 83.8f);
            AddWaterSlowTrigger(waterRoot, "SlowZone_Ch05_FloodedAtrium", new Vector3(10.0f, 0.55f, 55.0f), new Vector3(74.0f, 1.9f, 14.0f));

            // =================================================================
            // 2. SINGLE-SOURCE ARC-FILLETED OPEN-WATER RIBBONS + BULLNOSE COPING
            //    Inner corner radius >= width/2 -> ZERO sharp turns, ZERO crossing curbs!
            // =================================================================
            var wps = PoolSerpentineLayout.Waypoints;

            // Ribbon A: Ch 2 + Ch 3 (WP 2 -> WP 9, Y=0.0, grounded down to OceanFloorY, bullnose coping!)
            BuildOpenWaterCurvedRibbon("Ch02_Ch03", wps, 2, 9, 0.00f, OceanFloorY, 0.28f, 0.28f, false,
                floors, guards, props, matTileFloor, matTile, matPipeSteel);

            // Ribbon B: Ch 5 Shallow Flooded Atrium (WP 14 -> WP 16, Y=-0.22m wading deck, bullnose coping!)
            BuildOpenWaterCurvedRibbon("Ch05_Atrium", wps, 14, 16, -0.22f, OceanFloorY, 0.28f, 0.28f, false,
                floors, guards, props, matTileFloor, matTile, matPipeSteel);
            BuildGentleWadingRamp("Ramp_Ch04_To_Ch05", new Vector3(-34.2f, 0.00f, 54.0f), new Vector3(-25.8f, -0.22f, 54.0f), 4.0f, floors, guards, matTileFloor, matTile);
            BuildGentleWadingRamp("Ramp_Ch05_To_Ch06", new Vector3(45.8f, -0.22f, 54.0f), new Vector3(50.8f, 0.00f, 54.0f), 6.4f, floors, guards, matTileFloor, matTile);
            BuildReturnBullnoseWing("BullnoseFlare_Ch05_W_N", new Vector3(-26.0f, -0.22f, 56.0f), new Vector3(-26.0f, -0.22f, 58.95f), floors, guards, matTile);
            BuildReturnBullnoseWing("BullnoseFlare_Ch05_W_S", new Vector3(-26.0f, -0.22f, 52.0f), new Vector3(-26.0f, -0.22f, 49.05f), floors, guards, matTile);
            BuildReturnBullnoseWing("BullnoseFlare_Ch05_E_N", new Vector3( 46.0f, -0.22f, 57.2f), new Vector3( 46.0f, -0.22f, 58.95f), floors, guards, matTile);
            BuildReturnBullnoseWing("BullnoseFlare_Ch05_E_S", new Vector3( 46.0f, -0.22f, 50.8f), new Vector3( 46.0f, -0.22f, 49.05f), floors, guards, matTile);

            // Ribbon C: Ch 9 Mezzanine Catwalk (WP 30 -> WP 33, Y=+6.00m, arc-filleted corner, bullnose parapet, 36-seg support piers!)
            BuildOpenWaterCurvedRibbon("Ch09_Catwalk", wps, 30, 33, 6.00f, 5.45f, 0.98f, 0.26f, true,
                floors, guards, props, matTileFloor, matTile, matPipeSteel);
            foreach (float px in new[] { 42f, 28f, 14f, 0f, -14f, -20f })
                PoolroomsMeshUtil.CreateSmoothColumn($"Wall_Pier_Ch09_{px:F0}", walls,
                    new Vector3(px, (5.52f + OceanFloorY) * 0.5f, 72.0f), 0.72f, 5.52f - OceanFloorY, matTileCol, PoolMeshDir, 36);
            BuildOpenWaterCurvedRibbon("Ch09_Approach", wps, 28, 29, 0.00f, OceanFloorY, 0.98f, 0.26f, true,
                floors, guards, props, matTileFloor, matTile, matPipeSteel);

            // =================================================================
            // 3. SINGLE-SOURCE CURVED ENCLOSED CORRIDORS (CreateCurvedCorridorMesh!)
            //    Arc-filleted turns (rInner >= 0.85m), curved baseboards, curved ceiling coves,
            //    grounded plinths -> ZERO overlapping floor boxes, ZERO sharp corners, ZERO voids!
            // =================================================================
            // Ch 1: Arrival Vestibule (-76,-12.88) -> (-76,0) -> (-64,0)
            PoolroomsMeshUtil.CreateCurvedCorridorMesh("Ch01_Vestibule", floors, walls, ceilings,
                new[] { new Vector2(-76f, -12.88f), new Vector2(-76f, 0f), new Vector2(-64f, 0f) },
                new[] { 4.2f, 4.2f, 4.2f }, 0.00f, OceanFloorY, 3.05f, 1.10f, true, false, Vector2.zero,
                matDryWarmTile, matDryWarmTile, matDryWarmTile, PoolMeshDir);

            // Ch 4: Locker Winding Corridor (-44,26) -> (-58,26) -> (-58,42) -> (-36.8,42) -> (-36.8,54) -> (-33.6,54)
            // Straight middle segment at Z=42 keeps Switch #1 (-47, 1.25, 43.94) flush Patch #6; 3.2m final stub gives rInner >= 0.85m!
            PoolroomsMeshUtil.CreateCurvedCorridorMesh("Ch04_Lockers", floors, walls, ceilings,
                new[] { new Vector2(-44f, 26f), new Vector2(-58f, 26f), new Vector2(-58f, 42f), new Vector2(-36.8f, 42f), new Vector2(-36.8f, 54f), new Vector2(-33.6f, 54f) },
                new[] { 4.0f, 4.0f, 4.0f, 4.0f, 4.0f, 4.0f }, 0.00f, OceanFloorY, 3.05f, 0.90f, true, false, Vector2.zero,
                matDryWarmTile, matDryWarmTile, matDryWarmTile, PoolMeshDir);

            // Ch 6 Upper Dry Landing: (49.5,54) -> (54,54) -> (54,46) (4.5m entry stub gives clean rInner >= 0.70m!)
            PoolroomsMeshUtil.CreateCurvedCorridorMesh("Ch06_UpperLanding", floors, walls, ceilings,
                new[] { new Vector2(49.5f, 54f), new Vector2(54f, 54f), new Vector2(54f, 46f) },
                new[] { 6.8f, 6.8f, 6.8f }, 0.00f, OceanFloorY, 5.20f, 0.75f, false, false, Vector2.zero,
                matDrainedTile, matDrainedTile, matDrainedTile, PoolMeshDir);

            // Ch 6 Stair Descent: (54, 46, 0) -> (54, 34, -2.20) (dry basin walls!)
            AddGroundedPitchedStaircase(floors, guards, props, walls, "Stair_Ch06_Descent",
                new Vector3(54f, 0.00f, 46f), new Vector3(54f, -2.20f, 34f), 6.8f, 14, false, 0f,
                matDrainedTile, matDrainedTile, matPipeSteel, matTileCol);
            CreateBox("Wall_Ch06_StairW", walls, new Vector3(50.46f, 1.30f, 40f), new Vector3(0.28f, 7.8f, 12.2f), matDrainedTile, true);
            CreateBox("Wall_Ch06_StairE", walls, new Vector3(57.54f, 1.30f, 40f), new Vector3(0.28f, 7.8f, 12.2f), matDrainedTile, true);

            // Ch 6 Lower Drained Basin: (54,34) -> (54,22) -> (34,22) -> (34,18.6) (clean taper to 4.4m at (34,22) so inner arc never folds!)
            PoolroomsMeshUtil.CreateCurvedCorridorMesh("Ch06_LowerBasin", floors, walls, ceilings,
                new[] { new Vector2(54f, 34f), new Vector2(54f, 22f), new Vector2(34f, 22f), new Vector2(34f, 18.6f) },
                new[] { 6.8f, 6.8f, 4.4f, 4.2f }, -2.20f, OceanFloorY, 5.40f, 0.90f, false, false, Vector2.zero,
                matDrainedTile, matDrainedTile, matDrainedTile, PoolMeshDir);
            // Solid masonry pocket cap behind the Ch 6 inner arc corner so outer Ocean edge is watertight
            CreateBox("Wall_Ch06_ArcCornerFill", walls, new Vector3(49.88f, 0.30f, 26.35f), new Vector3(1.10f, 5.80f, 1.60f), matDrainedTile, true);

            // Dark swimming lane stripes cleanly inside Ch 6 lower dry basin
            for (int ln = -1; ln <= 1; ln++)
            {
                CreateBox($"LaneStripe_Ch06_N_{ln + 1}", props, new Vector3(54f + ln * 1.65f, -2.192f, 28.5f), new Vector3(0.22f, 0.012f, 10.0f), matLaneStripe, false);
                CreateBox($"LaneStripe_Ch06_W_{ln + 1}", props, new Vector3(44f, -2.192f, 22f + ln * 1.65f), new Vector3(13.0f, 0.012f, 0.22f), matLaneStripe, false);
            }

            // Ch 7 + Ch 8 Lower Foot (SINGLE continuous curved tunnel from Z=18.6 -> (34,4) -> (72,4) -> (72,7.4)!)
            // 3.4m north stub at (72,4)->(72,7.4) gives positive rInner >= 0.90m (ZERO inner-wall fold, ZERO void at Ch 8 stair bottom!)
            PoolroomsMeshUtil.CreateCurvedCorridorMesh("Ch07_UnderwaterTunnel", floors, walls, ceilings,
                new[] { new Vector2(34f, 18.6f), new Vector2(34f, 4f), new Vector2(72f, 4f), new Vector2(72f, 7.4f) },
                new[] { 4.0f, 4.0f, 4.0f, 4.2f }, -2.20f, OceanFloorY, 3.20f, 0.90f, true, true, new Vector2(7.4f, 17.6f),
                matIndFloor, matIndWall, matIndWall, PoolMeshDir);
            // Watertight underwater glass bay overlapping +0.65m into curved wall ends (seals cove edge completely!)
            BuildUnderwaterWindowWall(walls, openings, "Wall_Ch07_UnderwaterView",
                new Vector3(31.88f, -2.20f, 18.45f), new Vector3(31.88f, -2.20f, 6.55f), 180f, -2.20f, 3.20f,
                matIndWall, matUnderwaterGlass, matPipeSteel);
            // Curved masonry portal bulkhead framing Ch 6 -> Ch 7 entry at Z=18.6
            PoolroomsMeshUtil.CreateTrueCurvedArchMesh("CurvedArch_Ch06_ToCh07", walls, new Vector3(34f, -2.20f, 18.6f), 0f,
                3.9f, 1.45f, 0.45f, 1.65f, -0.4f, matDrainedTile, PoolMeshDir, true);

            // Ch 8 Dry Stair Climb: (72, 7.4, -2.20) -> (72, 22, 0.0) (uses matDryWarmTile -> ZERO fake underwater caustics!)
            AddGroundedPitchedStaircase(floors, guards, props, walls, "Stair_Ch08_Climb",
                new Vector3(72f, -2.20f, 7.4f), new Vector3(72f, 0.00f, 22f), 4.2f, 14, false, 0f,
                matDryWarmTile, matDryWarmTile, matPipeSteel, matTileCol);
            CreateBox("Wall_Ch08_StairW", walls, new Vector3(69.76f, 0.50f, 14.7f), new Vector3(0.28f, 6.2f, 15.0f), matDryWarmTile, true);
            CreateBox("Wall_Ch08_StairE", walls, new Vector3(74.24f, 0.50f, 14.7f), new Vector3(0.28f, 6.2f, 15.0f), matDryWarmTile, true);
            CreateBox("Ceil_Ch08_Stair", ceilings, new Vector3(72f, 3.55f, 14.7f), new Vector3(4.9f, 0.30f, 15.4f), matDryWarmTile, true);

            // Ch 8 Upper Steam & Sauna Corridor: (72,22) -> (72,72) -> (67.8,72) (arc-filleted corner + curved cove + dry warm tile!)
            PoolroomsMeshUtil.CreateCurvedCorridorMesh("Ch08_SaunaUpper", floors, walls, ceilings,
                new[] { new Vector2(72f, 22f), new Vector2(72f, 72f), new Vector2(67.8f, 72f) },
                new[] { 4.4f, 4.4f, 4.4f }, 0.00f, OceanFloorY, 3.40f, 1.00f, true, false, Vector2.zero,
                matDryWarmTile, matDryWarmTile, matDryWarmTile, PoolMeshDir);

            // Ch 9 Climb Staircase: (62, 72, 0) -> (42, 72, +6.0) (pitched bullnose parapets, steel rails, grounded pier!)
            AddGroundedPitchedStaircase(floors, guards, props, walls, "Stair_Ch09_Climb",
                new Vector3(62f, 0.00f, 72f), new Vector3(42f, 6.00f, 72f), 4.2f, 32, true, 0f,
                matTileFloor, matTile, matPipeSteel, matTileCol);

            // Ch 9 -> Ch 10 North Descent Staircase: (-20, 76, +6.0) -> (-20, 92, 0.0) (rails stop at Z=84 barrier!)
            AddGroundedPitchedStaircase(floors, guards, props, walls, "Stair_Ch09_ToCh10_Descent",
                new Vector3(-20f, 6.00f, 76f), new Vector3(-20f, 0.00f, 92f), 4.4f, 32, true, 7.6f,
                matTileFloor, matTile, matPipeSteel, matTileCol);

            // Repeating TRUE 16-segment Semicircular Curved Arches in Ch 3 & Ch 8!
            for (int k = 0; k < 7; k++)
            {
                float ax = Mathf.Lerp(10f, -38f, k / 6f);
                float az = (ax > -14f) ? Mathf.Lerp(26.2f, 28.0f, (10f - ax) / 24f) : Mathf.Lerp(28.0f, 26.2f, (-14f - ax) / 24f);
                PoolroomsMeshUtil.CreateTrueCurvedArchMesh($"CurvedArch_Ch03_{k}", walls, new Vector3(ax, 0f, az), 90f,
                    4.6f, 2.35f, 0.48f, 0.48f, OceanFloorY, matTile, PoolMeshDir, true);
            }
            for (int k = 0; k < 5; k++)
            {
                float az = 28f + k * 8.5f;
                PoolroomsMeshUtil.CreateTrueCurvedArchMesh($"CurvedArch_Ch08_{k}", walls, new Vector3(72f, 0f, az), 0f,
                    3.9f, 1.55f, 0.36f, 0.36f, OceanFloorY, matDryWarmTile, PoolMeshDir, true);
            }

            // =================================================================
            // 4. CH 1 ENTRY ELEVATOR + CH 10 PILLAR FOREST (CURVED FILLETS/COVES!) & SEALED EXIT
            // =================================================================
            AddElevatorPocketWallAlongZ(walls, "Wall_Ch01_EntryS", -78.5f, -73.5f, -76.0f, -13.0f, OceanFloorY, 3.05f - OceanFloorY, matDryWarmTile, createEntryPlug: true);
            CreateBox("Sill_EntryLift_Threshold", openings, new Vector3(-76.0f, 0.008f, -12.94f), new Vector3(2.24f, 0.016f, 0.18f), matDarkTrim, false);

            const float Ch10H = 8.6f;
            // Grounded Ch 10 hall slab + SOLID ceiling (daylight enters strictly sideways via Ch 10 North right-side windows!)
            CreateBox("Floor_Ch10_Hall", floors, new Vector3(-39.0f, (0.0f + OceanFloorY) * 0.5f, 98.0f), new Vector3(58.4f, -OceanFloorY, 28.4f), matTileFloor, true);
            CreateBox("Ceil_Ch10_Solid", ceilings, new Vector3(-39.0f, Ch10H + 0.15f, 98.0f), new Vector3(58.8f, 0.30f, 28.8f), matTile, true);

            // Ch 10 Pillar Forest: GIANT pure-white West window receiving the SAME ONE Directional Sun (+20° NE, 12.5° down)!
            BuildGiantWindowWallZ(walls, openings, "Ch10W", -68.0f, 84f, 112f,
                new[] { 96f }, 16.0f, 1.0f, 7.4f, OceanFloorY, Ch10H,
                +1f, sunDirVec, 26f, matTile, matWindowGlass, matPipeSteel, matSkyGlow, matLightShaft);
            AddWallSegZ(walls, "Wall_Ch10_E", -10.0f, 84f, 112f, OceanFloorY, Ch10H - OceanFloorY, matTile);
            AddWallSegX(walls, "Wall_Ch10_N", -68.0f, -10.0f, 112f, OceanFloorY, Ch10H - OceanFloorY, matTile);

            // Curved vertical fillets & ceiling coves in Ch 10 Pillar Forest (radius 1.4m!)
            PoolroomsMeshUtil.CreateVerticalCornerFillet("Fillet_Ch10_SW", walls, new Vector3(-67.86f, 0f, 84.14f), 0f, Ch10H, 1.4f, 0f, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateVerticalCornerFillet("Fillet_Ch10_SE", walls, new Vector3(-10.14f, 0f, 84.14f), 0f, Ch10H, 1.4f, 90f, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateVerticalCornerFillet("Fillet_Ch10_NE", walls, new Vector3(-10.14f, 0f, 111.86f), 0f, Ch10H, 1.4f, 180f, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateVerticalCornerFillet("Fillet_Ch10_NW", walls, new Vector3(-67.86f, 0f, 111.86f), 0f, Ch10H, 1.4f, 270f, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateSplineCeilingCove("Cove_Ch10_S", ceilings, new List<Vector2> { new Vector2(-67.8f, 84.2f), new Vector2(-10.2f, 84.2f) }, Ch10H, 1.2f, false, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateSplineCeilingCove("Cove_Ch10_N", ceilings, new List<Vector2> { new Vector2(-10.2f, 111.8f), new Vector2(-67.8f, 111.8f) }, Ch10H, 1.2f, false, matTile, PoolMeshDir);

            // Sealed blind Exit Alcove (0 LOS from Ch 1-9 AND 0 LOS > 12m!) with curved inner fillet + curved cove!
            AddWallSegX(walls, "Wall_Ch10_ExitBlindScreen", -53.0f, -44.8f, 105.8f, 0f, Ch10H, matTile);
            AddWallSegZ(walls, "Wall_Ch10_ExitBaffleW", -56.7f, 103.4f, 110.6f, 0f, Ch10H, matTile);
            AddWallSegX(walls, "Wall_Ch10_ExitNorthTrim", -56.7f, -44.8f, 110.4f, 0f, Ch10H, matTile);
            PoolroomsMeshUtil.CreateVerticalCornerFillet("Fillet_Ch10_ExitNW", walls, new Vector3(-56.56f, 0f, 110.26f), 0f, 3.65f, 0.85f, 270f, matTile, PoolMeshDir);
            AddElevatorPocketWallAlongX(walls, "Wall_Ch10_ExitE", -45.0f, 105.8f, 110.4f, 108.0f, 0f, 3.6f, matTile);
            CreateBox("Header_Ch10_ExitE_Top", walls, new Vector3(-45.0f, 3.6f + (Ch10H - 3.6f) * 0.5f, 108.1f), new Vector3(0.28f, Ch10H - 3.6f, 4.9f), matTile, true);
            CreateBox("Sill_ExitLift_Threshold", openings, new Vector3(-45.06f, 0.008f, 108.0f), new Vector3(0.18f, 0.016f, 2.24f), matDarkTrim, false);
            CreateBox("Ceil_Ch10_ExitAlcove", ceilings, new Vector3(-50.8f, 3.65f, 108.1f), new Vector3(11.8f, 0.28f, 4.9f), matTile, true);

            // Ch 10 Pillar Forest 36-seg cylindrical columns
            for (int cx = 0; cx < 5; cx++)
                for (int cz = 0; cz < 2; cz++)
                    PoolroomsMeshUtil.CreateSmoothColumn($"Wall_Col_Ch10_{cx}_{cz}", walls,
                        new Vector3(-56f + cx * 9.5f, Ch10H * 0.5f, 88.5f + cz * 10.5f), 0.72f, Ch10H + 0.2f, matTileCol, PoolMeshDir, 36);

            // Grand Pool Ocean hero 36-seg columns in 100% open unobstructed water!
            foreach (var cp in new[] {
                new Vector2(-46f, 11f), new Vector2(-24f, 13f), new Vector2(-2f, 15f), new Vector2(22f, 8f),
                new Vector2(-34f, 36f), new Vector2(-6f, 38f), new Vector2(20f, 36f),
                new Vector2(-10f, 64f), new Vector2(26f, 64f), new Vector2(25f, 16f) })
                PoolroomsMeshUtil.CreateSmoothColumn($"Wall_Col_Ocean_{cp.x:F0}_{cp.y:F0}", walls,
                    new Vector3(cp.x, (OceanH + OceanFloorY) * 0.5f, cp.y), 0.85f, OceanH - OceanFloorY + 0.2f, matTileCol, PoolMeshDir, 36);

            // =================================================================
            // 5. 10 CHAPTER LANDMARKS (TRUE CURVED ARCHES, ALL GROUNDED!)
            // =================================================================
            BuildCurvedLandmarkArch(landmarks, "Landmark_01_ArrivalPortal", new Vector3(-62f, 0f, 0f), 90f, 4.4f, 2.2f, OceanFloorY, matTile, matAmberCue);
            BuildCurvedLandmarkArch(landmarks, "Landmark_02_GrandTriumphalArch", new Vector3(16f, 0f, 12f), 20f, 8.0f, 4.2f, OceanFloorY, matTile, matAmberCue);
            BuildDepthTower(landmarks, "Landmark_03_DepthMarkerTower", new Vector3(-44f, 0f, 29.4f), matTile, matLaneStripe, matTealCue);
            BuildCurvedLandmarkArch(landmarks, "Landmark_04_LockerExitPortal", new Vector3(-33.8f, 0f, 54f), 90f, 4.2f, 2.0f, OceanFloorY, matDryWarmTile, matAmberCue);
            // Offset Obelisk cleanly to Z=60.5 (North edge of Ch 5!) so +40% / -40% CharacterController lanes NEVER snag!
            BuildObeliskLandmark(landmarks, "Landmark_05_AtriumObelisk", new Vector3(14f, -0.22f, 60.5f), matTileCol, matTealCue, matBrass);
            BuildHighDiveLandmark(landmarks, "Landmark_06_HighDiveTower", new Vector3(54f, -2.20f, 19.2f), matDrainedTile, matPipeSteel, matAmberCue);
            BuildCurvedLandmarkArch(landmarks, "Landmark_07_PressureManifoldArch", new Vector3(62f, -2.20f, 4f), 90f, 3.8f, 1.5f, -0.4f, matIndWall, matAmberCue);
            BuildCurvedLandmarkArch(landmarks, "Landmark_08_SaunaSanctuaryArch", new Vector3(72f, 0f, 67f), 0f, 4.2f, 1.7f, OceanFloorY, matDryWarmTile, matEmissiveWarm);
            BuildChandelierLandmark(landmarks, "Landmark_09_CatwalkChandelier", new Vector3(6f, 9.7f, 72f), matBrass, matEmissiveWarm);
            BuildCurvedLandmarkArch(landmarks, "Landmark_10_FinalExitArch", new Vector3(-54.78f, 0f, 105.8f), 0f, 3.2f, 2.0f, OceanFloorY, matTile, matAmberCue, 0.45f);

            // =================================================================
            // 6. REUSABLE PROPS (Patch #5) + TRACE #3 (Ch 6) + 2 SWITCHES (Patch #6!)
            // =================================================================
            SpawnProp(props, "Prop_PoolLocker_Row", "Locker_Ch01_1", new Vector3(-77.7f, 0f, -6.5f), 90f);
            SpawnProp(props, "Prop_LockerBench", "Bench_Ch01_1", new Vector3(-74.6f, 0f, -6.5f), 90f);
            SpawnProp(props, "Prop_PoolLocker_Row", "Locker_Ch04_1", new Vector3(-59.6f, 0f, 34.0f), 90f);
            SpawnProp(props, "Prop_PoolLocker_Row", "Locker_Ch04_2", new Vector3(-59.6f, 0f, 37.5f), 90f);
            SpawnProp(props, "Prop_PoolLocker_Row", "Locker_Ch04_3", new Vector3(-50.5f, 0f, 40.4f), 0f);
            SpawnProp(props, "Prop_LockerBench", "Bench_Ch04_1", new Vector3(-43.0f, 0f, 40.6f), 0f);
            SpawnProp(props, "Prop_PoolLadder_CC0", "Ladder_Ch02_1", new Vector3(-22f, 0.006f, 8.7f), 0f);
            SpawnProp(props, "Prop_PoolLadder_CC0", "Ladder_Ch02_2", new Vector3(2f, 0.006f, 9.8f), 0f);
            SpawnProp(props, "Prop_PoolLadder_CC0", "Ladder_Ch06_1", new Vector3(57.2f, -2.20f, 27.0f), -90f);
            SpawnProp(props, "Prop_PoolLadder_CC0", "Ladder_Ch06_2", new Vector3(44.0f, -2.20f, 25.2f), 180f);
            SpawnTraceSet(props, "Trace3_DrainedBasin", new Vector3(44.5f, -2.20f, 19.55f), 15f);
            SpawnProp(props, "Prop_PoolPump_Unit", "Pump_Ch07_1", new Vector3(41.5f, -2.20f, 2.48f), 0f);
            SpawnProp(props, "Prop_PoolPump_Unit", "Pump_Ch07_2", new Vector3(54.5f, -2.20f, 2.48f), 0f);
            SpawnProp(props, "Prop_LockerBench", "Bench_Ch08_1", new Vector3(73.8f, 0f, 32.0f), -90f);
            SpawnProp(props, "Prop_LockerBench", "Bench_Ch08_2", new Vector3(73.8f, 0f, 54.0f), -90f);

            var allSwitches = new List<LightSwitch>();
            allSwitches.Add(BuildSwitchZone(zonesRoot, switchesRoot, "Locker Filtration",
                new Vector3(-47.0f, 1.25f, 43.940f), Vector3.back,
                new Vector3(-47.0f, 2.72f, 42.0f), ArtPalette.PoolSunKeyWarm, 6.0f, 15.0f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium));
            allSwitches.Add(BuildSwitchZone(zonesRoot, switchesRoot, "Main Circulation",
                new Vector3(48.0f, -0.95f, 5.940f), Vector3.back,
                new Vector3(48.0f, 0.72f, 4.0f), ArtPalette.PoolFillCream, 6.0f, 15.0f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium));

            // =================================================================
            // 7. SINGLE MONUMENTAL SUN LIGHT (1 Directional Sun + 7 Dim Enclosed Practicals + 2 Switch LEDs = 10 total!)
            //    ZERO light culling pop across the vast open ocean! Shadow distance 165m covers entire hall!
            // =================================================================
            var dirGo = new GameObject("Poolrooms_SunDir"); dirGo.transform.SetParent(lights, false);
            dirGo.transform.rotation = Quaternion.Euler(12.5f, 20.0f, 0f);
            var sunDir = dirGo.AddComponent<Light>();
            sunDir.type = LightType.Directional;
            sunDir.color = ArtPalette.PoolSunKeyWarm;
            sunDir.intensity = 3.6f;
            sunDir.shadows = LightShadows.Soft;
            sunDir.shadowStrength = 0.90f;
            sunDir.shadowBias = 0.004f;
            sunDir.shadowNormalBias = 0.015f;
            sunDir.shadowNearPlane = 0.25f;
            var sunData = dirGo.GetComponent<UniversalAdditionalLightData>() ?? dirGo.AddComponent<UniversalAdditionalLightData>();
            sunData.usePipelineSettings = false;

            int md = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            var clusters = new List<PoolroomsZoneLightCuller.ChapterCluster>();
            Light AddClusterSpot(string chName, Vector3 chCenter, float rad, string lName, Vector3 pos, Quaternion rot, Color col, float inten, float range, float angle, float inner, int tier)
            {
                var l = AddSpot(lights, lName, pos, rot, col, inten, range, angle, inner, tier);
                var cl = clusters.Find(c => c.chapterName == chName);
                if (cl == null) { cl = new PoolroomsZoneLightCuller.ChapterCluster { chapterName = chName, center = chCenter, activateRadius = rad }; clusters.Add(cl); }
                cl.lights.Add(l); return l;
            }

            // --- DIM ENCLOSED CHAPTER PRACTICAL SPOTS ONLY (5 Medium + 2 Switch Zone Medium = 7 dim practicals, NO windows!) ---
            AddClusterSpot("Ch01_Vestibule", new Vector3(-73f, 1.5f, -5f),  40f, "DimSpot_Ch01_Vest",   new Vector3(-76f, 2.72f, -6.0f), Quaternion.Euler(90f, 0f, 0f), ArtPalette.PoolSunKeyWarm, 4.5f, 14f, 130f, 65f, md);
            AddClusterSpot("Ch06_Drained",   new Vector3( 46f, 0f,  26f),   46f, "DimSpot_Ch06_Basin",  new Vector3( 46f, 4.80f, 22.0f), Quaternion.Euler(90f, 0f, 0f), ArtPalette.PoolSunKeyWarm, 8.0f, 24f, 135f, 70f, md);
            AddClusterSpot("Ch08_Sauna",     new Vector3( 72f, 1.5f, 42f),  48f, "DimSpot_Ch08_SaunaS", new Vector3( 72f, 3.05f, 30.0f), Quaternion.Euler(90f, 0f, 0f), ArtPalette.PoolSunKeyWarm, 5.5f, 16f, 130f, 65f, md);
            AddClusterSpot("Ch08_Sauna",     new Vector3( 72f, 1.5f, 42f),  48f, "DimSpot_Ch08_SaunaN", new Vector3( 72f, 3.05f, 56.0f), Quaternion.Euler(90f, 0f, 0f), ArtPalette.PoolSunKeyWarm, 5.5f, 16f, 130f, 65f, md);
            AddClusterSpot("Ch10_Exit",      new Vector3(-50f, 1.5f, 108f), 30f, "DimSpot_Ch10_Exit",   new Vector3(-49f, 3.10f, 108f),  Quaternion.Euler(90f, 0f, 0f), ArtPalette.LightElevatorCabin, 6.5f, 14f, 130f, 65f, md);

            // Dim chapter ambient volumes (Ch 1, 4, 6, 7, 8 & Ch 10 Exit Alcove drop smoothly to low ambient!)
            var dimZones = new List<PoolroomsZoneLightCuller.DimZoneBox>
            {
                new PoolroomsZoneLightCuller.DimZoneBox { name = "Ch01_Vestibule", bounds = new Bounds(new Vector3(-72f, 2f, -6f),  new Vector3(14f, 8f, 18f)) },
                new PoolroomsZoneLightCuller.DimZoneBox { name = "Ch04_Lockers",   bounds = new Bounds(new Vector3(-48f, 2f, 40f),  new Vector3(28f, 8f, 32f)) },
                new PoolroomsZoneLightCuller.DimZoneBox { name = "Ch06_Drained",   bounds = new Bounds(new Vector3( 46f, 1f, 34f),  new Vector3(26f, 12f, 36f)) },
                new PoolroomsZoneLightCuller.DimZoneBox { name = "Ch07_Tunnel",    bounds = new Bounds(new Vector3( 52f,-1f, 10f),  new Vector3(44f, 6f, 18f)) },
                new PoolroomsZoneLightCuller.DimZoneBox { name = "Ch08_Sauna",     bounds = new Bounds(new Vector3( 72f, 2f, 40f),  new Vector3( 8f, 9f, 70f)) },
                new PoolroomsZoneLightCuller.DimZoneBox { name = "Ch10_ExitAlcove",bounds = new Bounds(new Vector3(-50f, 2f, 108f), new Vector3(13f, 6f, 5.5f)) },
            };
            var culler = root.AddComponent<PoolroomsZoneLightCuller>(); culler.Configure(clusters, dimZones);
            var planar = waterRoot.gameObject.AddComponent<PoolroomsPlanarReflection>(); planar.SetWaterRenderers(waterRenderers.ToArray());

            var rpGo = new GameObject("Poolrooms_ReflectionProbe"); rpGo.transform.SetParent(root.transform, false);
            rpGo.transform.localPosition = new Vector3(0f, 4.5f, 38f);
            var rp = rpGo.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime; rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            rp.resolution = 512; rp.boxProjection = true; rp.size = new Vector3(156f, 18f, 128f);
            rp.backgroundColor = ArtPalette.PoolAmbientSky; rp.clearFlags = ReflectionProbeClearFlags.SolidColor; rp.hdr = true;

            AddFloorAmbienceAudio(root.transform, "Act5_PoolWaterLapAudio", "Assets/_Project/Audio/SFX/SFX_Act5_PoolWaterLap_817173.mp3", 0.26f);

            fir.SetReferences(allSwitches, new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Floor_23_Poolrooms.prefab");
            Object.DestroyImmediate(root);

            var cfgPath = $"{CfgDir}/FloorConfig_Act5_F23.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(cfgPath) ?? ScriptableObject.CreateInstance<FloorConfigSO>();
            cfg.presetName = "Act5_F23 (Poolrooms V4 Curved — Serpentine Journey)";
            cfg.description = "10-chapter (~695m) arc-filleted serpentine poolrooms with continuous bullnose coping, curved coves & true vaulted arches.";
            cfg.walkSpeed = 3.5f; cfg.sprintSpeed = 6.0f; cfg.crouchSpeed = 1.9f;
            cfg.standHeight = 1.8f; cfg.standCameraY = 1.62f;
            cfg.ambientLitSky = new Color(0.34f, 0.32f, 0.28f); cfg.ambientLitEquator = new Color(0.26f, 0.25f, 0.22f); cfg.ambientLitGround = new Color(0.18f, 0.17f, 0.15f);
            cfg.ambientDarkSky = new Color(0.08f, 0.08f, 0.07f); cfg.ambientDarkEquator = new Color(0.06f, 0.06f, 0.055f); cfg.ambientDarkGround = new Color(0.045f, 0.045f, 0.04f);
            cfg.moonlightIntensity = 0f; cfg.flashlightIntensity = 36f; cfg.flashlightRange = 22f; cfg.flashlightSpotAngle = 60f;
            if (!AssetDatabase.Contains(cfg)) AssetDatabase.CreateAsset(cfg, cfgPath);
            EditorUtility.SetDirty(cfg);

            var defPath = $"{DefDir}/FloorDef_23_Floor23.asset";
            var def = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(defPath) ?? ScriptableObject.CreateInstance<FloorDefinitionSO>();
            def.floorId = "floor_23"; def.floorDisplayCode = "B-∞"; def.floorTitle = "Floor 23 · Poolrooms";
            def.description = "Monumental 10-chapter serpentine poolrooms journey with curved arc geometry, bullnose coping & hidden ExitLift.";
            def.isSafeLobby = false; def.enableFog = false; def.preserveDaylightOnEscape = true; def.useFloorFogMode = false;
            def.outdoorFogMood = OutdoorFogMood.None;
            def.useIndoorDistanceFog = true; def.indoorFogColor = ArtPalette.PoolHazeCream; def.indoorFogDensity = 0.0018f;
            def.postFilterPreset = FloorPostFilterPreset.PoolroomsShinyBlue;
            def.hidePersistentElevator = false; def.useRelocatingElevator = true; def.elevatorHasEntryAnchor = true;
            def.elevatorEntryWorldPos = PoolSerpentineLayout.EntryElevatorPos; def.elevatorEntryWorldYaw = PoolSerpentineLayout.EntryElevatorYaw;
            def.elevatorExitWorldPos = PoolSerpentineLayout.ExitElevatorPos; def.elevatorExitWorldYaw = PoolSerpentineLayout.ExitElevatorYaw;
            def.useWildcardQuestionPanel = true; def.floorConfig = cfg; def.layoutPrefab = prefab;
            def.panelButtonLabel = "B-∞"; def.hiddenUntilUnlocked = true;
            def.overrideSpawnPoint = true; def.spawnWorldPosition = PoolSerpentineLayout.SpawnPos; def.spawnYaw = PoolSerpentineLayout.SpawnYaw;
            def.watcherMode = WatcherMode.None;
            if (!AssetDatabase.Contains(def)) AssetDatabase.CreateAsset(def, defPath);
            EditorUtility.SetDirty(def);
            return def;
        }

        // =====================================================================
        // ARC-FILLETED OPEN-WATER RIBBON + ROUNDED BULLNOSE COPING + RAILS
        // =====================================================================
        private static void BuildOpenWaterCurvedRibbon(string name, SerpentineWaypoint[] wps, int startIdx, int endIdx,
            float topY, float bottomY, float curbH, float curbThick, bool addSteelHandrail,
            Transform floors, Transform guards, Transform props, Material deckMat, Material curbMat, Material steelMat)
        {
            int count = endIdx - startIdx + 1;
            var ctrl = new Vector2[count];
            var widths = new float[count];
            float minW = 999f;
            for (int k = 0; k < count; k++)
            {
                ctrl[k] = wps[startIdx + k].XZ;
                widths[k] = wps[startIdx + k].Width;
                if (widths[k] < minW) minW = widths[k];
            }
            // Inner radius >= pathWidth / 2 (strictly >= 2.1m!) with 8 arc segments per corner!
            PoolroomsMeshUtil.BuildArcFilletedPolyline(ctrl, widths, Mathf.Max(minW * 0.5f, 1.2f), 8, out var pts, out var hws, out var right);
            int n = pts.Length;
            var leftIn = new Vector2[n]; var rightIn = new Vector2[n];
            var leftOutDir = new Vector2[n]; var rightOutDir = new Vector2[n];
            for (int k = 0; k < n; k++)
            {
                leftIn[k] = pts[k] - right[k] * hws[k];
                rightIn[k] = pts[k] + right[k] * hws[k];
                leftOutDir[k] = -right[k];
                rightOutDir[k] = right[k];
            }

            // 1. Single watertight arc-filleted deck + full-depth masonry plinth!
            PoolroomsMeshUtil.CreateSerpentineRibbonMesh($"Floor_CurvedRibbon_{name}", floors, leftIn, rightIn, topY, bottomY, deckMat, PoolMeshDir, true);

            // 2. Continuous 6-segment rounded BULLNOSE pool coping / parapet on both sides!
            PoolroomsMeshUtil.CreateBullnoseCurbRibbon($"Bullnose_{name}_L", floors, leftIn, leftOutDir, topY, curbH, curbThick, false, curbMat, PoolMeshDir, true);
            PoolroomsMeshUtil.CreateBullnoseCurbRibbon($"Bullnose_{name}_R", floors, rightIn, rightOutDir, topY, curbH, curbThick, true, curbMat, PoolMeshDir, true);

            if (addSteelHandrail)
            {
                var lRail = new Vector2[n]; var rRail = new Vector2[n];
                for (int k = 0; k < n; k++) { lRail[k] = leftIn[k] + leftOutDir[k] * (curbThick * 0.35f); rRail[k] = rightIn[k] + rightOutDir[k] * (curbThick * 0.35f); }
                PoolroomsMeshUtil.CreateBullnoseCurbRibbon($"Rail_{name}_L", props, lRail, leftOutDir, topY + curbH + 0.04f, 0.09f, 0.08f, false, steelMat, PoolMeshDir, false);
                PoolroomsMeshUtil.CreateBullnoseCurbRibbon($"Rail_{name}_R", props, rRail, rightOutDir, topY + curbH + 0.04f, 0.09f, 0.08f, true, steelMat, PoolMeshDir, false);
            }

            // 3. Exact arc-following invisible WaterGuard colliders (never crossing!)
            for (int k = 0; k < n - 1; k++)
            {
                AddEdgeGuardBox(guards, $"WaterGuard_{name}_L_{k}", leftIn[k] + leftOutDir[k] * (curbThick * 0.5f), leftIn[k + 1] + leftOutDir[k + 1] * (curbThick * 0.5f), topY);
                AddEdgeGuardBox(guards, $"WaterGuard_{name}_R_{k}", rightIn[k] + rightOutDir[k] * (curbThick * 0.5f), rightIn[k + 1] + rightOutDir[k + 1] * (curbThick * 0.5f), topY);
            }
        }

        private static void AddEdgeGuardBox(Transform parent, string name, Vector2 p0, Vector2 p1, float floorY)
        {
            Vector2 seg = p1 - p0; float len = seg.magnitude;
            if (len < 0.05f) return;
            float yaw = Mathf.Atan2(seg.x, seg.y) * Mathf.Rad2Deg;
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((p0.x + p1.x) * 0.5f, floorY + 1.05f, (p0.y + p1.y) * 0.5f);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<BoxCollider>().size = new Vector3(0.24f, 2.10f, len + 0.04f);
        }

        private static void BuildGentleWadingRamp(string name, Vector3 pa, Vector3 pb, float w,
            Transform floors, Transform guards, Material deckMat, Material curbMat)
        {
            Vector3 flat = new Vector3(pb.x - pa.x, 0f, pb.z - pa.z);
            float run = flat.magnitude; float rise = pb.y - pa.y;
            float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float diag = Mathf.Sqrt(run * run + rise * rise);
            Vector3 dir = flat / run; Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 mid = (pa + pb) * 0.5f;

            // Grounded solid masonry plinth + ramp top (zero floating!)
            var plinth = CreateBox($"Floor_Plinth_{name}", floors, new Vector3(mid.x, (Mathf.Min(pa.y, pb.y) + OceanFloorY) * 0.5f, mid.z),
                new Vector3(w, Mathf.Min(pa.y, pb.y) - OceanFloorY, run + 0.16f), deckMat, true);
            plinth.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var ramp = CreateBox($"Floor_{name}", floors, new Vector3(mid.x, mid.y - 0.14f, mid.z), new Vector3(w, 0.28f, diag + 0.28f), deckMat, true);
            ramp.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 ep = mid + right * (side * (w * 0.5f + 0.14f));
                var c = CreateBox($"Bullnose_{name}_{(side < 0 ? "L" : "R")}", floors, new Vector3(ep.x, ep.y + 0.12f, ep.z), new Vector3(0.26f, 0.30f, diag + 0.20f), curbMat, true);
                c.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
                var g = new GameObject($"WaterGuard_{name}_{(side < 0 ? "L" : "R")}"); g.transform.SetParent(guards, false);
                g.transform.localPosition = new Vector3(ep.x, ep.y + 1.05f, ep.z); g.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
                g.AddComponent<BoxCollider>().size = new Vector3(0.24f, 2.10f, diag + 0.20f);
            }
        }

        private static void BuildReturnBullnoseWing(string name, Vector3 a, Vector3 b, Transform floors, Transform guards, Material curbMat)
        {
            Vector2 p0 = new Vector2(a.x, a.z), p1 = new Vector2(b.x, b.z);
            Vector2 dir = (p1 - p0).normalized;
            Vector2 outDir = new Vector2(dir.y, -dir.x);
            PoolroomsMeshUtil.CreateBullnoseCurbRibbon(name, floors, new[] { p0, p1 }, new[] { outDir, outDir }, a.y, 0.28f, 0.26f, true, curbMat, PoolMeshDir, true);
            AddEdgeGuardBox(guards, $"WaterGuard_{name}", p0 + outDir * 0.13f, p1 + outDir * 0.13f, a.y);
        }

        private static void AddGroundedPitchedStaircase(Transform floors, Transform guards, Transform props, Transform walls,
            string name, Vector3 start, Vector3 end, float width, int steps, bool openRailings, float railEndTrim,
            Material treadMat, Material sideMat, Material steelMat, Material colMat)
        {
            var g = new GameObject(name).transform; g.SetParent(floors, false);
            Vector3 flat = new Vector3(end.x - start.x, 0f, end.z - start.z);
            float run = flat.magnitude; float rise = end.y - start.y; float yLow = Mathf.Min(start.y, end.y);
            Vector3 dir = flat / run; Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float diag = Mathf.Sqrt(run * run + rise * rise); float stepRun = run / steps;

            for (int i = 0; i < steps; i++)
            {
                float t = (i + 0.5f) / steps; Vector3 wp = Vector3.Lerp(start, end, t);
                float topY = start.y + rise * ((i + 1) / (float)steps);
                float botY = openRailings ? (topY - 0.52f) : Mathf.Min(yLow - 0.30f, OceanFloorY);
                float stepH = Mathf.Max(0.24f, topY - botY);
                var s = CreateBox($"StairStep_{i:00}", g, new Vector3(wp.x, botY + stepH * 0.5f, wp.z), new Vector3(width, stepH, stepRun + 0.08f), treadMat, false);
                s.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                s.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            }
            Vector3 mid = (start + end) * 0.5f;
            var soffit = CreateBox($"{name}_SoffitBeam", g, mid - new Vector3(0f, 0.36f, 0f), new Vector3(width + 0.46f, 0.42f, diag + 0.36f), sideMat, false);
            soffit.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            soffit.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;

            var ramp = new GameObject($"{name}_SmoothRamp"); ramp.transform.SetParent(g, false);
            ramp.transform.localPosition = mid - new Vector3(0f, 0.06f, 0f); ramp.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            ramp.AddComponent<BoxCollider>().size = new Vector3(width + 0.15f, 0.16f, diag + 0.40f);

            if (openRailings)
            {
                float rFrac = Mathf.Clamp01(1f - railEndTrim / Mathf.Max(1f, run));
                Vector3 rEnd = Vector3.Lerp(start, end, rFrac);
                Vector3 rMid = (start + rEnd) * 0.5f; float rDiag = Vector3.Distance(start, rEnd);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 ep = rMid + right * (side * (width * 0.5f + 0.12f));
                    var par = CreateBox($"{name}_Parapet_{(side < 0 ? "L" : "R")}", g, ep + new Vector3(0f, 0.36f, 0f), new Vector3(0.24f, 1.18f, rDiag + 0.30f), sideMat, true);
                    par.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
                    var rail = CreateBox($"{name}_Rail_{(side < 0 ? "L" : "R")}", props, ep + new Vector3(0f, 1.02f, 0f), new Vector3(0.09f, 0.07f, rDiag + 0.30f), steelMat, false);
                    rail.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
                    var wg = new GameObject($"WaterGuard_{name}_{(side < 0 ? "L" : "R")}"); wg.transform.SetParent(guards, false);
                    wg.transform.localPosition = ep + new Vector3(0f, 1.05f, 0f); wg.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
                    wg.AddComponent<BoxCollider>().size = new Vector3(0.24f, 2.10f, rDiag + 0.25f);
                }
                float colTop = mid.y - 0.35f;
                if (colTop > OceanFloorY + 0.5f && railEndTrim < 0.5f)
                    PoolroomsMeshUtil.CreateSmoothColumn($"Wall_StairPier_{name}", walls,
                        new Vector3(mid.x, (colTop + OceanFloorY) * 0.5f, mid.z), 0.65f, colTop - OceanFloorY, colMat, PoolMeshDir, 36);
            }
        }

        // --- ARCHITECTURAL & LANDMARK HELPERS ---
        private static Material MakeDryTileMat(string path, Material src)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
            else m.CopyPropertiesFromMaterial(src);
            m.SetFloat("_WaterLineY", -10.0f); m.SetFloat("_UnderwaterCausticsInt", 0.0f); m.SetFloat("_CausticsIntensity", 0.0f);
            EditorUtility.SetDirty(m); return m;
        }

        private static void BuildUnderwaterWindowWall(Transform walls, Transform openings, string name, Vector3 a, Vector3 b,
            float yaw, float yBase, float fullH, Material wallMat, Material glassMat, Material steelMat)
        {
            float len = Vector3.Distance(a, b); Vector3 mid = (a + b) * 0.5f;
            var sill = CreateBox($"{name}_Sill", walls, new Vector3(mid.x + 0.05f, yBase + 0.40f, mid.z), new Vector3(0.42f, 0.80f, len + 0.40f), wallMat, true);
            sill.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var head = CreateBox($"{name}_Header", walls, new Vector3(mid.x + 0.05f, yBase + fullH - 0.28f, mid.z), new Vector3(0.42f, 0.84f, len + 0.40f), wallMat, true);
            head.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var glass = CreateBox("UnderwaterView_Ch07_Glass", openings, new Vector3(mid.x, yBase + 1.65f, mid.z), new Vector3(0.08f, 1.95f, len + 0.10f), glassMat, true);
            glass.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            glass.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            int posts = Mathf.Max(3, Mathf.FloorToInt(len / 3.2f));
            for (int p = 0; p <= posts; p++)
            {
                Vector3 pp = Vector3.Lerp(a, b, p / (float)posts);
                var m = CreateBox($"{name}_Mullion_{p}", walls, new Vector3(pp.x, yBase + 1.65f, pp.z), new Vector3(0.30f, 1.98f, 0.24f), steelMat, true);
                m.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        private static void BuildCurvedLandmarkArch(Transform parent, string name, Vector3 pos, float yaw,
            float spanW, float springH, float plinthY, Material bodyMat, Material glowMat, float pierThick = 0.68f)
        {
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = pos; g.localRotation = Quaternion.Euler(0f, yaw, 0f);
            PoolroomsMeshUtil.CreateTrueCurvedArchMesh($"CurvedArch_{name}", g, Vector3.zero, 0f,
                spanW, springH, pierThick, pierThick, plinthY - pos.y, bodyMat, PoolMeshDir, true);
            CreateBox("GlowBand", g, new Vector3(0f, springH + spanW * 0.5f + pierThick * 0.82f, 0f), new Vector3(spanW + pierThick * 0.6f, 0.14f, pierThick + 0.06f), glowMat, false);
        }

        private static void BuildDepthTower(Transform parent, string name, Vector3 pos, Material bodyMat, Material stripeMat, Material glowMat)
        {
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = pos;
            PoolroomsMeshUtil.CreateSmoothColumn("TowerCylinder", g, new Vector3(0f, (7.2f + OceanFloorY) * 0.5f, 0f), 0.76f, 7.2f - OceanFloorY, bodyMat, PoolMeshDir, 36);
            for (int k = 0; k < 4; k++)
            {
                var st = GameObject.CreatePrimitive(PrimitiveType.Cylinder); st.name = $"DepthStripe_{k}";
                st.transform.SetParent(g, false); st.transform.localPosition = new Vector3(0f, 1.2f + k * 1.4f, 0f);
                st.transform.localScale = new Vector3(1.56f, 0.14f, 1.56f); st.GetComponent<Renderer>().sharedMaterial = stripeMat;
                Object.DestroyImmediate(st.GetComponent<Collider>());
            }
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder); cap.name = "BeaconCap";
            cap.transform.SetParent(g, false); cap.transform.localPosition = new Vector3(0f, 7.35f, 0f);
            cap.transform.localScale = new Vector3(1.62f, 0.16f, 1.62f); cap.GetComponent<Renderer>().sharedMaterial = glowMat;
            Object.DestroyImmediate(cap.GetComponent<Collider>());
        }

        private static void BuildObeliskLandmark(Transform parent, string name, Vector3 pos, Material colMat, Material glowMat, Material brassMat)
        {
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = pos;
            PoolroomsMeshUtil.CreateSmoothColumn("ObeliskBase", g, new Vector3(0f, (0.90f + OceanFloorY) * 0.5f, 0f), 1.45f, 0.90f - OceanFloorY, colMat, PoolMeshDir, 36);
            PoolroomsMeshUtil.CreateSmoothColumn("ObeliskShaft", g, new Vector3(0f, 5.1f, 0f), 0.80f, 9.4f, colMat, PoolMeshDir, 36);
            var h1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder); h1.name = "HaloRing_1"; h1.transform.SetParent(g, false);
            h1.transform.localPosition = new Vector3(0f, 3.2f, 0f); h1.transform.localScale = new Vector3(2.15f, 0.10f, 2.15f);
            h1.GetComponent<Renderer>().sharedMaterial = glowMat; Object.DestroyImmediate(h1.GetComponent<Collider>());
            var h2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder); h2.name = "HaloRing_2"; h2.transform.SetParent(g, false);
            h2.transform.localPosition = new Vector3(0f, 6.4f, 0f); h2.transform.localScale = new Vector3(2.15f, 0.10f, 2.15f);
            h2.GetComponent<Renderer>().sharedMaterial = brassMat; Object.DestroyImmediate(h2.GetComponent<Collider>());
        }

        private static void BuildHighDiveLandmark(Transform parent, string name, Vector3 pos, Material bodyMat, Material steelMat, Material glowMat)
        {
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = pos;
            PoolroomsMeshUtil.CreateSmoothColumn("DiveTower", g, new Vector3(0f, 2.8f, 0f), 0.72f, 6.4f, bodyMat, PoolMeshDir, 36);
            CreateBox("DiveBoard", g, new Vector3(0f, 5.9f, 1.6f), new Vector3(1.1f, 0.18f, 3.4f), bodyMat, false);
            CreateBox("DiveRail_L", g, new Vector3(-0.52f, 6.45f, 0.8f), new Vector3(0.08f, 0.95f, 2.0f), steelMat, false);
            CreateBox("DiveRail_R", g, new Vector3( 0.52f, 6.45f, 0.8f), new Vector3(0.08f, 0.95f, 2.0f), steelMat, false);
            CreateBox("DiveBeacon", g, new Vector3(0f, 6.05f, 3.25f), new Vector3(1.14f, 0.14f, 0.18f), glowMat, false);
        }

        private static void BuildChandelierLandmark(Transform parent, string name, Vector3 pos, Material brassMat, Material glowMat)
        {
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = pos;
            foreach (var r in new[] { new Vector2(-2.4f, -2.4f), new Vector2(2.4f, -2.4f), new Vector2(-2.4f, 2.4f), new Vector2(2.4f, 2.4f) })
                CreateBox("Rod", g, new Vector3(r.x, 0.55f, r.y), new Vector3(0.06f, 1.1f, 0.06f), brassMat, false);
            CreateBox("Ring_N", g, new Vector3(0f, 0f, 2.6f), new Vector3(5.4f, 0.22f, 0.24f), brassMat, false);
            CreateBox("Ring_S", g, new Vector3(0f, 0f, -2.6f), new Vector3(5.4f, 0.22f, 0.24f), brassMat, false);
            CreateBox("Ring_E", g, new Vector3(2.6f, 0f, 0f), new Vector3(0.24f, 0.22f, 5.0f), brassMat, false);
            CreateBox("Ring_W", g, new Vector3(-2.6f, 0f, 0f), new Vector3(0.24f, 0.22f, 5.0f), brassMat, false);
            CreateBox("GlowBar_N", g, new Vector3(0f, -0.14f, 2.6f), new Vector3(5.0f, 0.10f, 0.14f), glowMat, false);
            CreateBox("GlowBar_S", g, new Vector3(0f, -0.14f, -2.6f), new Vector3(5.0f, 0.10f, 0.14f), glowMat, false);
        }

        private static void AddElevatorPocketWallAlongZ(Transform parent, string name, float xMin, float xMax, float elevCenterX, float z,
            float botY, float fullH, Material wallMat, bool createEntryPlug)
        {
            const float doorHalfW = 1.04f; const float doorH = 2.400f;
            float topY = botY + fullH;
            AddWallSegX(parent, $"{name}_L", xMin, elevCenterX - doorHalfW, z, botY, fullH, wallMat);
            AddWallSegX(parent, $"{name}_R", elevCenterX + doorHalfW, xMax, z, botY, fullH, wallMat);
            float headH = Mathf.Max(0.20f, topY - doorH);
            CreateBox($"Header_Elevator_{name}", parent, new Vector3(elevCenterX, doorH + headH * 0.5f, z),
                new Vector3(doorHalfW * 2f + 0.04f, headH, 0.276f), wallMat, true);
            if (createEntryPlug)
                CreateBox("Wall_EntryPlug", parent, new Vector3(elevCenterX, (doorH + botY) * 0.5f, z),
                    new Vector3(doorHalfW * 2f + 0.04f, doorH - botY, 0.276f), wallMat, true);
        }

        private static void AddElevatorPocketWallAlongX(Transform parent, string name, float x, float zMin, float zMax, float elevCenterZ,
            float floorY, float ceilH, Material wallMat)
        {
            const float doorHalfW = 1.04f; const float doorH = 2.400f;
            AddWallSegZ(parent, $"{name}_S", x, zMin, elevCenterZ - doorHalfW, floorY, ceilH, wallMat);
            AddWallSegZ(parent, $"{name}_N", x, elevCenterZ + doorHalfW, zMax, floorY, ceilH, wallMat);
            float headH = Mathf.Max(0.20f, ceilH - doorH);
            CreateBox($"Header_Elevator_{name}", parent, new Vector3(x, floorY + doorH + headH * 0.5f, elevCenterZ),
                new Vector3(0.272f, headH, doorHalfW * 2f + 0.04f), wallMat, true);
        }

        /// <summary>
        /// Builds a continuous X-aligned wall with GIANT cathedral-scale pure-white windows, clean steel mullions,
        /// non-emissive _Glass (castShadows=Off), pure-white exterior light panels (castShadows=Off), and ultra-soft natural light shafts!
        /// </summary>
        private static void BuildGiantWindowWallX(Transform walls, Transform openings, string chTag,
            float xStart, float xEnd, float z, float[] winCentersX, float winW, float sillY, float headY,
            float botY, float topY, float inwardSignZ, Vector3 sunDir, float shaftLen,
            Material wallMat, Material glassMat, Material mullionMat, Material skyMat, Material shaftMat)
        {
            System.Array.Sort(winCentersX);
            float curX = xStart;
            float winH = headY - sillY;
            float midY = (sillY + headY) * 0.5f;

            for (int i = 0; i < winCentersX.Length; i++)
            {
                float wx = winCentersX[i];
                float w0 = wx - winW * 0.5f;
                float w1 = wx + winW * 0.5f;
                if (w0 > curX + 0.05f)
                    AddWallSegX(walls, $"Wall_{chTag}_Pier_{i:00}", curX, w0, z, botY, topY - botY, wallMat);

                CreateBox($"Wall_Sill_{chTag}_{i:00}", walls, new Vector3(wx, (sillY + botY) * 0.5f, z),
                    new Vector3(winW + 0.04f, sillY - botY, 0.276f), wallMat, true);
                CreateBox($"Header_{chTag}_{i:00}", walls, new Vector3(wx, headY + (topY - headY) * 0.5f, z),
                    new Vector3(winW + 0.04f, topY - headY, 0.276f), wallMat, true);

                var mk = new GameObject($"Window_{chTag}_{i:00}");
                mk.transform.SetParent(openings, false);
                mk.transform.localPosition = new Vector3(wx, midY, z);

                // Clean architectural vertical & horizontal mullions (casting crisp monumental window grids!)
                for (int mv = -1; mv <= 1; mv++)
                    CreateBox($"Mullion_{chTag}_{i:00}_V{mv + 1}", walls, new Vector3(wx + mv * (winW * 0.25f), midY, z),
                        new Vector3(0.14f, winH + 0.04f, 0.24f), mullionMat, true);
                CreateBox($"Mullion_{chTag}_{i:00}_H", walls, new Vector3(wx, midY, z),
                    new Vector3(winW + 0.04f, 0.14f, 0.24f), mullionMat, true);

                var glass = CreateBox($"GlassPane_{chTag}_{i:00}_Glass", openings, new Vector3(wx, midY, z),
                    new Vector3(winW - 0.04f, winH - 0.04f, 0.04f), glassMat, true);
                glass.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

                // Pure blinding-white exterior light panel behind glass (castShadows=Off so Directional Sun passes cleanly!)
                var sky = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sky.name = $"ExteriorSky_{chTag}_{i:00}";
                sky.transform.SetParent(openings, false);
                sky.transform.localPosition = new Vector3(wx, midY, z - inwardSignZ * 0.36f);
                sky.transform.localRotation = Quaternion.Euler(0f, inwardSignZ > 0f ? 180f : 0f, 0f);
                sky.transform.localScale = new Vector3(winW + 1.0f, winH + 1.0f, 1f);
                var skyR = sky.GetComponent<Renderer>();
                skyR.sharedMaterial = skyMat;
                skyR.shadowCastingMode = ShadowCastingMode.Off;
                Object.DestroyImmediate(sky.GetComponent<Collider>());

                // Ultra-soft wide atmospheric shaft aligned to exact sunDir (view-angle Fresnel fades grazing edges!)
                if (shaftMat != null)
                {
                    Vector3 beamDir = sunDir.normalized;
                    Vector3 shaftCenter = new Vector3(wx, midY, z + inwardSignZ * 0.30f) + beamDir * (shaftLen * 0.5f);
                    Vector3 side = Vector3.Cross(Vector3.up, beamDir).normalized;
                    Vector3 baseFwd = Vector3.Cross(side, -beamDir).normalized;
                    var shaft = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    shaft.name = $"LightShaft_{chTag}_{i:00}";
                    shaft.transform.SetParent(openings, false);
                    shaft.transform.localPosition = shaftCenter;
                    shaft.transform.localRotation = Quaternion.LookRotation(baseFwd, -beamDir);
                    shaft.transform.localScale = new Vector3(winW * 1.05f, shaftLen, 1f);
                    var sr = shaft.GetComponent<Renderer>();
                    sr.sharedMaterial = shaftMat;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;
                    Object.DestroyImmediate(shaft.GetComponent<Collider>());
                }
                curX = w1;
            }
            if (xEnd > curX + 0.05f)
                AddWallSegX(walls, $"Wall_{chTag}_Pier_End", curX, xEnd, z, botY, topY - botY, wallMat);
        }

        private static void BuildGiantWindowWallZ(Transform walls, Transform openings, string chTag,
            float x, float zStart, float zEnd, float[] winCentersZ, float winW, float sillY, float headY,
            float botY, float topY, float inwardSignX, Vector3 sunDir, float shaftLen,
            Material wallMat, Material glassMat, Material mullionMat, Material skyMat, Material shaftMat)
        {
            System.Array.Sort(winCentersZ);
            float curZ = zStart;
            float winH = headY - sillY;
            float midY = (sillY + headY) * 0.5f;

            for (int i = 0; i < winCentersZ.Length; i++)
            {
                float wz = winCentersZ[i];
                float w0 = wz - winW * 0.5f;
                float w1 = wz + winW * 0.5f;
                if (w0 > curZ + 0.05f)
                    AddWallSegZ(walls, $"Wall_{chTag}_Pier_{i:00}", x, curZ, w0, botY, topY - botY, wallMat);

                CreateBox($"Wall_Sill_{chTag}_{i:00}", walls, new Vector3(x, (sillY + botY) * 0.5f, wz),
                    new Vector3(0.276f, sillY - botY, winW + 0.04f), wallMat, true);
                CreateBox($"Header_{chTag}_{i:00}", walls, new Vector3(x, headY + (topY - headY) * 0.5f, wz),
                    new Vector3(0.276f, topY - headY, winW + 0.04f), wallMat, true);

                var mk = new GameObject($"Window_{chTag}_{i:00}");
                mk.transform.SetParent(openings, false);
                mk.transform.localPosition = new Vector3(x, midY, wz);

                for (int mv = -1; mv <= 1; mv++)
                    CreateBox($"Mullion_{chTag}_{i:00}_V{mv + 1}", walls, new Vector3(x, midY, wz + mv * (winW * 0.25f)),
                        new Vector3(0.24f, winH + 0.04f, 0.14f), mullionMat, true);
                CreateBox($"Mullion_{chTag}_{i:00}_H", walls, new Vector3(x, midY, wz),
                    new Vector3(0.24f, 0.14f, winW + 0.04f), mullionMat, true);

                var glass = CreateBox($"GlassPane_{chTag}_{i:00}_Glass", openings, new Vector3(x, midY, wz),
                    new Vector3(0.04f, winH - 0.04f, winW - 0.04f), glassMat, true);
                glass.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

                var sky = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sky.name = $"ExteriorSky_{chTag}_{i:00}";
                sky.transform.SetParent(openings, false);
                sky.transform.localPosition = new Vector3(x - inwardSignX * 0.36f, midY, wz);
                sky.transform.localRotation = Quaternion.Euler(0f, inwardSignX > 0f ? -90f : 90f, 0f);
                sky.transform.localScale = new Vector3(winW + 1.0f, winH + 1.0f, 1f);
                var skyR = sky.GetComponent<Renderer>();
                skyR.sharedMaterial = skyMat;
                skyR.shadowCastingMode = ShadowCastingMode.Off;
                Object.DestroyImmediate(sky.GetComponent<Collider>());

                if (shaftMat != null)
                {
                    Vector3 beamDir = sunDir.normalized;
                    Vector3 shaftCenter = new Vector3(x + inwardSignX * 0.30f, midY, wz) + beamDir * (shaftLen * 0.5f);
                    Vector3 side = Vector3.Cross(Vector3.up, beamDir).normalized;
                    Vector3 baseFwd = Vector3.Cross(side, -beamDir).normalized;
                    var shaft = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    shaft.name = $"LightShaft_{chTag}_{i:00}";
                    shaft.transform.SetParent(openings, false);
                    shaft.transform.localPosition = shaftCenter;
                    shaft.transform.localRotation = Quaternion.LookRotation(baseFwd, -beamDir);
                    shaft.transform.localScale = new Vector3(winW * 1.05f, shaftLen, 1f);
                    var sr = shaft.GetComponent<Renderer>();
                    sr.sharedMaterial = shaftMat;
                    sr.shadowCastingMode = ShadowCastingMode.Off;
                    sr.receiveShadows = false;
                    Object.DestroyImmediate(shaft.GetComponent<Collider>());
                }
                curZ = w1;
            }
            if (zEnd > curZ + 0.05f)
                AddWallSegZ(walls, $"Wall_{chTag}_Pier_End", x, curZ, zEnd, botY, topY - botY, wallMat);
        }

        private static void AddWallWindowBayZ(Transform walls, Transform markers, string markerName, float x, float z0, float z1,
            float sillY, float headY, float ceilH, Material mat)
        {
            float len = z1 - z0; float cz = (z0 + z1) * 0.5f;
            CreateBox($"Wall_Sill_{markerName}", walls, new Vector3(x, (sillY + OceanFloorY) * 0.5f, cz), new Vector3(0.276f, sillY - OceanFloorY, len + 0.04f), mat, true);
            float hTop = ceilH - headY;
            CreateBox($"Header_{markerName}", walls, new Vector3(x, headY + hTop * 0.5f, cz), new Vector3(0.272f, hTop, len + 0.04f), mat, true);
            CreateBox($"Mullion_{markerName}", walls, new Vector3(x, (sillY + headY) * 0.5f, cz), new Vector3(0.24f, headY - sillY + 0.04f, 0.24f), mat, true);
            var mk = new GameObject(markerName); mk.transform.SetParent(markers, false);
            mk.transform.localPosition = new Vector3(x, (sillY + headY) * 0.5f, cz);
        }

        private static void AddSkylightMarker(Transform markers, Transform ceilings, string name, Vector3 pos, Vector2 sizeXZ, Material frameMat)
        {
            CreateBox($"Curb_{name}_W", ceilings, new Vector3(pos.x - sizeXZ.x * 0.5f, pos.y + 0.16f, pos.z), new Vector3(0.26f, 0.36f, sizeXZ.y + 0.04f), frameMat, true);
            CreateBox($"Curb_{name}_E", ceilings, new Vector3(pos.x + sizeXZ.x * 0.5f, pos.y + 0.16f, pos.z), new Vector3(0.26f, 0.36f, sizeXZ.y + 0.04f), frameMat, true);
            CreateBox($"Curb_{name}_S", ceilings, new Vector3(pos.x, pos.y + 0.16f, pos.z - sizeXZ.y * 0.5f), new Vector3(sizeXZ.x + 0.04f, 0.36f, 0.26f), frameMat, true);
            CreateBox($"Curb_{name}_N", ceilings, new Vector3(pos.x, pos.y + 0.16f, pos.z + sizeXZ.y * 0.5f), new Vector3(sizeXZ.x + 0.04f, 0.36f, 0.26f), frameMat, true);
            var mk = new GameObject(name); mk.transform.SetParent(markers, false); mk.transform.localPosition = pos;
        }

        private static void AddWallSegX(Transform parent, string name, float x0, float x1, float z, float botY, float height, Material mat)
        {
            float len = Mathf.Max(0.1f, Mathf.Abs(x1 - x0));
            CreateBox(name, parent, new Vector3((x0 + x1) * 0.5f, botY + height * 0.5f, z), new Vector3(len + 0.04f, height, 0.280f), mat, true);
        }

        private static void AddWallSegZ(Transform parent, string name, float x, float z0, float z1, float botY, float height, Material mat)
        {
            float len = Mathf.Max(0.1f, Mathf.Abs(z1 - z0));
            CreateBox(name, parent, new Vector3(x, botY + height * 0.5f, (z0 + z1) * 0.5f), new Vector3(0.276f, height, len + 0.04f), mat, true);
        }

        private static LightSwitch BuildSwitchZone(Transform zonesRoot, Transform switchesRoot, string zoneName,
            Vector3 switchPos, Vector3 outwardNormal, Vector3 lightPos, Color lightCol, float intensity, float range, int shadowTier)
        {
            var zoneGo = new GameObject($"Zone_{zoneName}"); zoneGo.transform.SetParent(zonesRoot, false);
            var lz = zoneGo.AddComponent<LightZone>();
            var l = AddSpot(zoneGo.transform, "ZoneSpot", lightPos, Quaternion.Euler(90f, 0f, 0f), lightCol, intensity, range, 156f, 94f, shadowTier);
            lz.Configure(zoneName, new List<Light> { l }, new List<Renderer>());

            var meshes = SwitchMeshGenerator.GenerateAll();
            var swGo = new GameObject($"Switch_{zoneName}"); swGo.transform.SetParent(switchesRoot, false);
            swGo.transform.position = switchPos; swGo.transform.rotation = Quaternion.LookRotation(outwardNormal, Vector3.up);
            var col = swGo.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = new Vector3(0f, 0f, -0.02f); col.size = new Vector3(0.32f, 0.42f, 0.22f);

            var vis = new GameObject("SwitchVisual").transform; vis.SetParent(swGo.transform, false);
            vis.localPosition = new Vector3(0f, 0f, -0.052f); vis.localScale = Vector3.one * 1.9f;
            AddMesh("Switch_Faceplate", vis, meshes.faceplate, _matSwPoly, Vector3.zero);
            AddMesh("Switch_RecessPocket", vis, meshes.recessPocket, _matSwRecess, Vector3.zero);
            AddMesh("Switch_Screw_Top", vis, meshes.screwHead, _matSwScrew, Vector3.zero);
            AddMesh("Switch_Screw_Slot", vis, meshes.screwSlot, _matSwRecess, Vector3.zero);
            var lever = AddMesh("Switch_Lever", vis, meshes.lever, _matSwPoly, new Vector3(0f, -0.008f, 0.0055f));
            var lens = AddMesh("Switch_IndicatorLens", lever.transform, meshes.indicatorLens, _matSwLens, Vector3.zero);

            var indGo = new GameObject("IndicatorSpot"); indGo.transform.SetParent(swGo.transform, false);
            indGo.transform.localPosition = new Vector3(0f, 0f, 0.03f);
            var ind = indGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(ind, ArtPalette.SwitchLedGreen, 1.35f, 1.6f, 120f, 55f,
                LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow, 0.005f, 0.015f, 0.12f);

            var sw = swGo.AddComponent<LightSwitch>();
            sw.Configure(lz, lever.transform, lens.GetComponent<Renderer>(), ind, _swAudio);
            return sw;
        }

        private static PoolWaterSlowZone AddWaterSlowTrigger(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
            return go.AddComponent<PoolWaterSlowZone>();
        }

        private static void SpawnProp(Transform parent, string prefabName, string instName, Vector3 pos, float yaw)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/{prefabName}.prefab");
            if (pf == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            inst.name = instName; inst.transform.localPosition = pos; inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private static void SpawnTraceSet(Transform parent, string name, Vector3 pos, float yaw)
        {
            var g = new GameObject(name).transform; g.SetParent(parent, false);
            g.localPosition = pos; g.localRotation = Quaternion.Euler(0f, yaw, 0f);
            SpawnProp(g, "Prop_OfficeDesk_OakWhite", "Desk", Vector3.zero, 0f);
            SpawnProp(g, "Prop_OfficeChair", "Chair", new Vector3(0f, 0f, 0.72f), 162f);
            var mug = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Props_Tier3/Prop_CoffeeMug_V2.fbx");
            if (mug != null) { var m = (GameObject)PrefabUtility.InstantiatePrefab(mug, g); m.transform.localPosition = new Vector3(0.26f, 0.76f, -0.06f); }
            var matNote = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Act5_NotePaper.mat");
            var matFlash = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Act5_DeadFlash.mat");
            if (matNote != null) CreateBox("FoldedNote", g, new Vector3(-0.18f, 0.765f, 0.05f), new Vector3(0.24f, 0.012f, 0.30f), matNote, false).transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
            if (matFlash != null)
            {
                var fl = GameObject.CreatePrimitive(PrimitiveType.Cylinder); fl.name = "DeadFlashlight";
                fl.transform.SetParent(g, false); fl.transform.localPosition = new Vector3(0.22f, 0.79f, 0.08f);
                fl.transform.localRotation = Quaternion.Euler(90f, 28f, 0f); fl.transform.localScale = new Vector3(0.065f, 0.14f, 0.065f);
                fl.GetComponent<Renderer>().sharedMaterial = matFlash; Object.DestroyImmediate(fl.GetComponent<Collider>());
            }
        }

        private static Light AddSpot(Transform parent, string name, Vector3 pos, Quaternion rot, Color col, float intensity, float range, float angle, float inner, int shadowTier)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.rotation = rot;
            var l = go.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(l, col, intensity, range, angle, inner, LightShadows.Soft, shadowTier, 0.005f, 0.015f, 0.12f);
            return l;
        }

        private static GameObject AddMesh(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static void AddFloorAmbienceAudio(Transform parent, string name, string clipPath, float vol)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>(); src.playOnAwake = false; src.loop = true; src.spatialBlend = 0f; src.volume = vol;
            var binder = go.AddComponent<Act5FluorescentAudio>();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            var so = new SerializedObject(binder); so.FindProperty("volume").floatValue = vol;
            if (clip != null) so.FindProperty("customHumClip").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform MakeChild(Transform parent, string path)
        {
            var cur = parent;
            foreach (string part in path.Split('/'))
            {
                var f = cur.Find(part);
                if (f == null) { var g = new GameObject(part); g.transform.SetParent(cur, false); f = g.transform; }
                cur = f;
            }
            return cur;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = collider ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off; mr.receiveShadows = true;
            if (!collider) { var c = go.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c); }
            return go;
        }

        private static Material LoadOrFallback(string path, Shader sh, Color fb)
            => AssetDatabase.LoadAssetAtPath<Material>(path) ?? MakeSimpleMat(path, sh, fb, 0.30f, 0f);

        private static Material MakeSimpleMat(string path, Shader sh, Color col, float smooth, float metal)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path) ?? new Material(sh);
            m.shader = sh; m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (!AssetDatabase.Contains(m)) AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m); return m;
        }

        private static Material MakeEmissiveMat(string path, Shader sh, Color col, Color emit)
        {
            var m = MakeSimpleMat(path, sh, col, 0.12f, 0f);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit);
            EditorUtility.SetDirty(m); return m;
        }

        private static Material MakeTransparentMat(string path, Shader sh, Color col)
        {
            var m = MakeSimpleMat(path, sh, col, 0.72f, 0f);
            m.SetFloat("_Surface", 1f); m.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetShaderPassEnabled("ShadowCaster", false); m.SetShaderPassEnabled("DepthOnly", false);
            EditorUtility.SetDirty(m); return m;
        }
    }
}

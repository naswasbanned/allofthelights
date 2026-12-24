using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Builds the first 3 linear exploration realms of Act 5 (standard/basic assets first for
    /// level-design review before art polish passes):
    ///   - Floor 20 (999) : Backrooms Yellow Corridor (expanded linear + Trace #1 + 2 switches + ExitLift -> 404)
    ///   - Floor 21 (404) : Green Suburban Basement (street, 6 houses, 3 walk-in switches, Trace #2 + ExitLift -> B-∞)
    ///   - Floor 23 (B-∞) : Poolrooms Linear Promenade (vaulted tile canal, wading slow-zone, 2 switches, Trace #3 + ExitLift)
    ///
    /// Strictly obeys AGENTS.md Patch #1 (Spot + Soft shadows + tight biases + unscaled parents) & Patch #6
    /// (wall switches placed strictly at wallSurface + 0.060m * outwardNormal).
    ///
    /// Menu: All of the Lights -> Build Act 5 Trio (Backrooms, Suburban, Poolrooms)
    /// </summary>
    public static class Act5LevelsBuilder
    {
        private const string MatDir = "Assets/_Project/Materials/Act5";
        private const string PrefabDir = "Assets/_Project/Prefabs/Floors";
        private const string CfgDir = "Assets/_Project/ScriptableObjects";
        private const string DefDir = "Assets/_Project/ScriptableObjects/Floors";
        private const string ScenePath = "Assets/_Project/Scenes/Greybox_CoreLoop.unity";

        private static Material _matElevSteel, _matElevWall, _matElevDark, _matElevBrass, _matElevChrome, _matElevFloor, _matElevMirror, _matElevCeilLight, _matElevLantern;
        private static Material _matNotePaper, _matNoteInk, _matDeadFlash;
        private static Material _matSwPoly, _matSwScrew, _matSwRecess, _matSwLens;
        private static AudioClip _swAudio;

        [MenuItem("All of the Lights/Build Act 5 Trio (Backrooms, Suburban, Poolrooms)")]
        public static void BuildAllMenu()
        {
            string res = BuildAll();
            Debug.Log($"[Act5LevelsBuilder] {res}");
        }

        public static string BuildAll()
        {
            Directory.CreateDirectory(MatDir);
            PrepareSharedAssets();

            var def20 = BuildFloor20Backrooms();
            var def21 = BuildFloor21Suburban();
            var def23 = Floor23PoolroomsBuilder.Build();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            WireIntoScene(
                AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>($"{DefDir}/FloorDef_21_Floor20.asset"),
                AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>($"{DefDir}/FloorDef_22_Floor21.asset"),
                AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>($"{DefDir}/FloorDef_23_Floor23.asset"));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Built Floor_20 (999, 2 sw), Floor_21_Suburban MAZE (404, 3 sw), Floor_23_Poolrooms 3-ZONE MAZE (B-∞, 2 sw) & wired Greybox_CoreLoop.unity!";
        }

        private static void PrepareSharedAssets()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Reuse the EXACT hero Elevator PBR materials built by ElevatorBuilder.cs!
            _matElevSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorPanelSteel.mat")
                ?? GetMat($"{MatDir}/Mat_Act5_ElevSteel.mat", lit, ArtPalette.ElevatorSteel, null, null, Vector2.one, 0.48f, 0f, false, Color.black, 0.80f);
            _matElevWall = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorWallSteel.mat") ?? _matElevSteel;
            _matElevDark = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorDarkRecess.mat")
                ?? GetMat($"{MatDir}/Mat_Act5_ElevDark.mat", lit, ArtPalette.ElevatorDarkRecess, null, null, Vector2.one, 0.28f, 0f, false, Color.black, 0.30f);
            _matElevBrass = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorBrassTrim.mat")
                ?? GetMat($"{MatDir}/Mat_Act5_ElevBrass.mat", lit, ArtPalette.ElevatorBrassTrim, null, null, Vector2.one, 0.62f, 0f, false, Color.black, 0.82f);
            _matElevChrome = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorChromeBezel.mat") ?? _matElevSteel;
            _matElevFloor = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorFloorStone.mat") ?? _matElevDark;
            _matElevMirror = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorMirrorGlass.mat") ?? _matElevDark;
            _matElevCeilLight = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorCeilLight.mat")
                ?? GetMat($"{MatDir}/Mat_Act5_ElevLantern.mat", lit, ArtPalette.LightElevatorCabin, null, null, Vector2.one, 0.15f, 0f, true, ArtPalette.LightElevatorCabin * 1.85f);
            _matElevLantern = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorLantern.mat")
                ?? GetMat($"{MatDir}/Mat_Act5_ElevLantern.mat", lit, ArtPalette.SignalSafeExit, null, null, Vector2.one, 0.15f, 0f, true, ArtPalette.SignalSafeExit * 2.2f);
            _matNotePaper = GetMat($"{MatDir}/Mat_Act5_NotePaper.mat", lit, new Color(0.94f, 0.91f, 0.80f), null, null, Vector2.one, 0.08f, 0f, false, Color.black);
            _matNoteInk = GetMat($"{MatDir}/Mat_Act5_NoteInk.mat", lit, new Color(0.18f, 0.18f, 0.20f), null, null, Vector2.one, 0.10f, 0f, false, Color.black);
            _matDeadFlash = GetMat($"{MatDir}/Mat_Act5_DeadFlash.mat", lit, new Color(0.22f, 0.24f, 0.26f), null, null, Vector2.one, 0.38f, 0f, false, Color.black, 0.35f);

            _matSwPoly = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SwitchPolymer.mat")
                ?? GetMat($"{MatDir}/Mat_Act5_SwPoly.mat", lit, ArtPalette.SwitchBodyWhite, null, null, Vector2.one, 0.30f, 0f, false, Color.black);
            _matSwScrew = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SwitchScrewMetal.mat")
                ?? GetMat($"{MatDir}/Mat_Act5_SwScrew.mat", lit, new Color(0.84f, 0.87f, 0.90f), null, null, Vector2.one, 0.72f, 0f, false, Color.black, 0.35f);
            _matSwRecess = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SwitchRecessDark.mat")
                ?? GetMat($"{MatDir}/Mat_Act5_SwRecess.mat", lit, new Color(0.06f, 0.07f, 0.08f), null, null, Vector2.one, 0.12f, 0f, false, Color.black);
            _matSwLens = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SwitchIndicatorLens.mat")
                ?? GetMat($"{MatDir}/Mat_Act5_SwLens.mat", lit, new Color(0.02f, 0.72f, 0.14f), null, null, Vector2.one, 0.25f, 0f, true, ArtPalette.SwitchLedGreen * 2.1f);
            _swAudio = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_SwitchToggle_371372.mp3");
        }

        // =====================================================================
        // FLOOR 20 (999) — BACKROOMS (Preserves exact wake-up sightline + extends north!)
        // =====================================================================
        private static FloorDefinitionSO BuildFloor20Backrooms()
        {
            const float CeilH = 2.95f;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var matWall = GetMat($"{MatDir}/Mat_Act5_Wallpaper.mat", lit, new Color(1.0f, 0.98f, 0.88f),
                "Assets/_Project/Textures/Act5/Act5_YellowWallpaper_Color.png",
                "Assets/_Project/Textures/PBR/Plaster002/Plaster002_NormalGL.jpg",
                new Vector2(1.4f, 1.0f), 0.12f, 0.36f, false, Color.black);
            var matCarpet = GetMat($"{MatDir}/Mat_Act5_Carpet.mat", lit, new Color(1.0f, 0.97f, 0.84f),
                "Assets/_Project/Textures/Act5/Act5_YellowCarpet_Color.png",
                "Assets/_Project/Textures/PBR/Carpet012/Carpet012_NormalGL.jpg",
                new Vector2(6.5f, 6.5f), 0.06f, 1.35f, false, Color.black);
            var matCeiling = GetMat($"{MatDir}/Mat_Act5_Ceiling.mat", lit, new Color(0.98f, 0.95f, 0.78f),
                "Assets/_Project/Textures/Act5/Act5_YellowCeiling_Color.png",
                "Assets/_Project/Textures/PBR/OfficeCeiling001/OfficeCeiling001_NormalGL.jpg",
                new Vector2(2.2f, 2.2f), 0.08f, 0.45f, false, Color.black);
            var matSkirt = GetMat($"{MatDir}/Mat_Act5_Skirting.mat", lit, new Color(0.66f, 0.62f, 0.30f), null, null, Vector2.one, 0.12f, 0f, false, Color.black);
            var matTrim = GetMat($"{MatDir}/Mat_Act5_PanelTrim.mat", lit, new Color(0.76f, 0.72f, 0.40f), null, null, Vector2.one, 0.22f, 0f, false, Color.black);
            var matFluoro = GetMat($"{MatDir}/Mat_Act5_FluoroPanel.mat", lit, new Color(1.0f, 0.99f, 0.90f), null, null, Vector2.one, 0.08f, 0f, true, new Color(1.0f, 0.98f, 0.84f) * 2.95f);

            var root = new GameObject("Floor_20");
            var fir = root.AddComponent<FloorInstanceRoot>();
            var floors = MakeChild(root.transform, "Geometry/Floors");
            var ceilings = MakeChild(root.transform, "Geometry/Ceilings");
            var walls = MakeChild(root.transform, "Geometry/Walls");
            var panels = MakeChild(root.transform, "CeilingPanels");
            var props = MakeChild(root.transform, "Props");
            var lights = MakeChild(root.transform, "Lights");
            var switchesRoot = MakeChild(root.transform, "LightSwitches");
            var zonesRoot = MakeChild(root.transform, "LightZones");

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.position = new Vector3(-0.35f, 0.05f, -5.0f);
            spawn.rotation = Quaternion.Euler(0f, 2f, 0f);

            // Extended floor/ceiling across X[-32..32], Z[-16..84] (100m long linear yellow maze!)
            int sIdx = 0;
            for (float x = -32f; x < 32f; x += 8f)
            {
                for (float z = -16f; z < 84f; z += 8f)
                {
                    float d = Mathf.Min(8f, 84f - z);
                    CreateBox($"FloorSlab_{sIdx:00}", floors, new Vector3(x + 4f, -0.10f, z + d * 0.5f), new Vector3(8f, 0.20f, d), matCarpet, true);
                    CreateBox($"CeilingSlab_{sIdx:00}", ceilings, new Vector3(x + 4f, CeilH + 0.10f, z + d * 0.5f), new Vector3(8f, 0.20f, d), matCeiling, true);
                    sIdx++;
                }
            }

            // Perimeter walls
            AddWall(walls, "Wall_Perim_W", -32f, -16f, -32f, 84f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Perim_E",  32f, -16f,  32f, 84f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Perim_S", -32f, -16f,  32f, -16f, CeilH, matWall, matSkirt, false);
            // Exact persistent Elevator doorway pocket (X=-1..+1, Y=0..2.400m) hides +/-1.77m open doors & cabin completely!
            AddElevatorPocketWall(walls, "Wall_Perim_N", -32f, 32f, 84f, 0f, CeilH, matWall, matSkirt, createEntryPlug: false);

            // Hero arrival corridor (IDENTICAL Z=-9.5..52 silhouettes for Act 4->5 reference framing!)
            AddWall(walls, "Wall_Hero_BackW", -12f, -9.5f, -1.6f, -9.5f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_BackE",  1.6f, -9.5f,  12f, -9.5f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_BackPillar", -1.6f, -12.8f, 1.6f, -12.8f, CeilH, matWall, matSkirt, false);

            AddWall(walls, "Wall_Hero_L0", -4.0f, -9.5f, -4.0f, 1.2f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_L0_Fin", -4.0f, 1.2f, -1.85f, 1.2f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_L1_Pillar", -3.9f, 5.8f, -1.70f, 5.8f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_L1_Body", -3.9f, 5.8f, -3.9f, 11.4f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_L2_Body", -4.2f, 15.2f, -4.2f, 22.8f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_L2_Fin", -4.2f, 15.2f, -1.95f, 15.2f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_L3_Fin", -4.0f, 27.6f, -1.65f, 27.6f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_L3_Body", -4.0f, 27.6f, -4.0f, 34.4f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_L4_Body", -4.1f, 39.2f, -4.1f, 47.0f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_L4_Fin", -4.1f, 39.2f, -2.05f, 39.2f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_L5_Body", -4.0f, 51.0f, -4.0f, 58.0f, CeilH, matWall, matSkirt, true);

            AddWall(walls, "Wall_Hero_R0", 4.0f, -9.5f, 4.0f, 2.2f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_R0_Fin", 1.85f, 2.2f, 4.0f, 2.2f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_R1_Fin", 2.00f, 7.4f, 4.2f, 7.4f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_R1_Body", 4.2f, 7.4f, 4.2f, 13.8f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_R2_Fin", 1.75f, 18.0f, 4.0f, 18.0f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_R2_Body", 4.0f, 18.0f, 4.0f, 24.5f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_R3_Body", 4.2f, 29.0f, 4.2f, 37.5f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_R3_Fin", 1.95f, 32.0f, 4.2f, 32.0f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_R4_Fin", 1.85f, 42.6f, 4.0f, 42.6f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_R4_Body", 4.0f, 42.6f, 4.0f, 52.0f, CeilH, matWall, matSkirt, true);

            // Outer linear side bays & pillars + North gallery leading to Exit Lift (Z=58..84)
            AddPillar(walls, "Pillar_L_A", -10.5f, 4.0f, 0.95f, CeilH, matWall, matSkirt);
            AddPillar(walls, "Pillar_L_B", -10.5f, 14.5f, 0.95f, CeilH, matWall, matSkirt);
            AddPillar(walls, "Pillar_L_C", -18.5f, 8.5f, 1.10f, CeilH, matWall, matSkirt);
            AddPillar(walls, "Pillar_L_D", -18.5f, 22.0f, 1.10f, CeilH, matWall, matSkirt);
            AddPillar(walls, "Pillar_L_E", -12.0f, 31.0f, 1.00f, CeilH, matWall, matSkirt);
            AddPillar(walls, "Pillar_R_A", 10.5f, 4.8f, 0.95f, CeilH, matWall, matSkirt);
            AddPillar(walls, "Pillar_R_B", 11.0f, 16.5f, 1.05f, CeilH, matWall, matSkirt);
            AddPillar(walls, "Pillar_R_C", 19.0f, 10.0f, 1.10f, CeilH, matWall, matSkirt);
            AddPillar(walls, "Pillar_R_D", 18.5f, 26.0f, 1.05f, CeilH, matWall, matSkirt);
            AddPillar(walls, "Pillar_R_E", 11.5f, 36.5f, 1.00f, CeilH, matWall, matSkirt);

            AddWall(walls, "Wall_Side_L1", -15.0f, -2.0f, -15.0f, 12.0f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Side_L2", -24.0f, 5.0f, -14.0f, 5.0f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Side_L3", -22.0f, 18.0f, -22.0f, 38.0f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Side_R1", 15.5f, -3.0f, 15.5f, 13.0f, CeilH, matWall, matSkirt, true);
            AddWall(walls, "Wall_Side_R2", 12.0f, 21.0f, 25.0f, 21.0f, CeilH, matWall, matSkirt, false);
            AddWall(walls, "Wall_Side_R3", 23.0f, 29.0f, 23.0f, 48.0f, CeilH, matWall, matSkirt, true);

            // Switch mounting walls: East Hum Alcove (Switch #1) & North Gallery Pillar (Switch #2)
            AddWall(walls, "Wall_Sw_EastBack", 13.6f, 23.5f, 13.6f, 31.0f, CeilH, matWall, matSkirt, true);
            AddPillar(walls, "Pillar_N_A", -5.2f, 64.0f, 1.15f, CeilH, matWall, matSkirt);
            AddPillar(walls, "Pillar_N_B",  5.2f, 64.0f, 1.15f, CeilH, matWall, matSkirt);
            AddPillar(walls, "Pillar_N_C", -5.2f, 72.5f, 1.15f, CeilH, matWall, matSkirt);
            AddPillar(walls, "Pillar_N_D",  5.2f, 72.5f, 1.15f, CeilH, matWall, matSkirt);
            AddWall(walls, "Wall_N_SwBack", -9.5f, 61.5f, -9.5f, 68.5f, CeilH, matWall, matSkirt, true);

            // Trace #1 (Idea #10): Desk + Chair + Folded Note + Dead Flashlight in East alcove sightline (X=7.2, Z=26.5)
            SpawnTraceSet(props, "Trace1_Backrooms", new Vector3(7.6f, 0f, 26.8f), 180f, includeDeadFlashlight: true, includeCoffeeMug: false);

            // Ceiling fluorescent panels
            int pIdx = 0;
            for (float z = -4.2f; z <= 80.0f; z += 4.35f)
            {
                var lens = AddFluoroPanel(panels, $"Fluoro_Hero_{pIdx:00}", new Vector3(0f, CeilH - 0.015f, z), new Vector3(0.72f, 0.03f, 1.72f), matTrim, matFluoro);
                if (pIdx == 3 || pIdx == 8 || pIdx == 13)
                {
                    var pulse = lens.AddComponent<SlowFluorescentHumPulse>();
                    var so = new SerializedObject(pulse);
                    so.FindProperty("targetRenderer").objectReferenceValue = lens.GetComponent<Renderer>();
                    so.FindProperty("phaseOffset").floatValue = pIdx * 1.73f;
                    so.FindProperty("speed").floatValue = 0.22f + (pIdx % 3) * 0.06f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                pIdx++;
            }
            foreach (float sx in new[] { -11.5f, 11.5f, -20.5f, 20.5f })
                for (float z = -2f; z <= 74f; z += 8.7f)
                    AddFluoroPanel(panels, $"Fluoro_Side_{sx:F0}_{z:F0}", new Vector3(sx, CeilH - 0.015f, z), new Vector3(0.68f, 0.03f, 1.60f), matTrim, matFluoro);

            // 8 Patch #1 Soft Spot lights along linear hall + 2 Switch Zone Lights + 1 ExitLift lantern
            Color warmYellow = new Color(1.0f, 0.97f, 0.74f);
            float[] lzs = { -2f, 9f, 21f, 33f, 45f, 57f, 68f, 77f };
            for (int i = 0; i < lzs.Length; i++)
                AddSpot(lights, $"Spot_Hero_{i:00}", new Vector3(0f, CeilH - 0.14f, lzs[i]), Quaternion.Euler(90f, 0f, 0f), warmYellow, 22.0f, 22.0f, 162f, 102f);

            var allSwitches = new List<LightSwitch>();
            // Switch #1: East Hum Alcove (Wall_Sw_EastBack X=13.6, thick=0.276 -> West face 13.462 -> mount 13.402, facing -X)
            allSwitches.Add(BuildSwitchZone(zonesRoot, switchesRoot, "East Alcove", new Vector3(13.402f, 1.25f, 27.2f), Vector3.left,
                new Vector3(10.8f, CeilH - 0.14f, 27.2f), warmYellow, 18.0f, 18.0f));
            // Switch #2: North Gallery (Wall_N_SwBack X=-9.5, thick=0.276 -> East face -9.362 -> mount -9.302, facing +X)
            allSwitches.Add(BuildSwitchZone(zonesRoot, switchesRoot, "North Gallery", new Vector3(-9.302f, 1.25f, 65.0f), Vector3.right,
                new Vector3(-7.0f, CeilH - 0.14f, 65.0f), warmYellow, 18.0f, 18.0f));

            // Real persistent Elevator waits behind Wall_Perim_N at (0, 0, 85.50), yaw = +90 (local +X faces South -Z!)

            // Ambient yellow fluorescent hum (wired directly to CC0 Freesound #119838!)
            var humGo = new GameObject("Act5_FluorescentHum");
            humGo.transform.SetParent(root.transform, false);
            var humSrc = humGo.AddComponent<AudioSource>();
            humSrc.playOnAwake = false; humSrc.loop = true; humSrc.spatialBlend = 0f; humSrc.volume = 0.16f;
            var humComp = humGo.AddComponent<Act5FluorescentAudio>();
            var humClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_Act5_FluorescentHum_119838.mp3");
            if (humClip != null)
            {
                var hso = new SerializedObject(humComp);
                hso.FindProperty("customHumClip").objectReferenceValue = humClip;
                hso.ApplyModifiedPropertiesWithoutUndo();
            }

            fir.SetReferences(allSwitches, new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn);
            var prefab = SavePrefab(root, $"{PrefabDir}/Floor_20.prefab");

            var cfg = SaveConfig($"{CfgDir}/FloorConfig_Act5_F20.asset", "Act5_F20 (Backrooms 999)",
                "Linear yellow corridor + Trace #1 + 2 switches + relocating ExitLift.",
                new Color(0.90f, 0.85f, 0.50f), new Color(0.79f, 0.74f, 0.43f), new Color(0.60f, 0.56f, 0.29f));

            return SaveFloorDef($"{DefDir}/FloorDef_21_Floor20.asset", "floor_20", "999", "Floor 20 · Yellow Corridor",
                "Act 5 Opener (80% explore, 2 switches, Trace #1, real relocating Elevator).", cfg, prefab,
                useHaze: true, hazeCol: new Color(0.76f, 0.71f, 0.39f), hazeDens: 0.046f,
                spawnPos: new Vector3(-0.35f, 0.05f, -5.0f), spawnYaw: 2f, isSafe: false,
                useRelocatingElev: true, hasEntryAnchor: false,
                entryPos: Vector3.zero, entryYaw: 0f,
                exitPos: new Vector3(0f, 0f, 85.50f), exitYaw: 90f,
                filterPreset: FloorPostFilterPreset.BackroomsGrainy);
        }

        // =====================================================================
        // FLOOR 21 (404) — GREEN SUBURBAN BASEMENT (Hedge Maze + Gazebo + 2-Story House + Elevated Terrace)
        // Inspired by indoor warehouse suburbia reference (rows of industrial lights, hedge labyrinth, gazebo, winding paths)
        // =====================================================================
        private static FloorDefinitionSO BuildFloor21Suburban()
        {
            const float CeilH = 11.4f;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var matBunker = GetMat($"{MatDir}/Mat_Sub_BunkerConcrete.mat", lit, new Color(0.76f, 0.72f, 0.64f),
                "Assets/_Project/Textures/PBR/Plaster003/Plaster003_Color.jpg",
                "Assets/_Project/Textures/PBR/Concrete033/Concrete033_NormalGL.jpg",
                new Vector2(4.0f, 2.0f), 0.12f, 0.35f, false, Color.black);
            var matWarehouseCeil = GetMat($"{MatDir}/Mat_Sub_PaintedSky.mat", lit, new Color(0.74f, 0.70f, 0.60f),
                "Assets/_Project/Textures/PBR/OfficeCeiling001/OfficeCeiling001_Color.jpg",
                "Assets/_Project/Textures/PBR/OfficeCeiling001/OfficeCeiling001_NormalGL.jpg",
                new Vector2(10.0f, 16.0f), 0.10f, 0.40f, false, Color.black);
            var matStripLight = GetMat($"{MatDir}/Mat_Sub_SkyPanel.mat", lit, new Color(1.0f, 0.96f, 0.86f), null, null, Vector2.one, 0.05f, 0f, true, new Color(1.0f, 0.95f, 0.82f) * 2.55f);
            var matWalk = GetMat($"{MatDir}/Mat_Sub_Sidewalk.mat", lit, new Color(0.78f, 0.75f, 0.69f),
                "Assets/_Project/Textures/PBR/Tiles107/Tiles107_Color.jpg", null, new Vector2(3.0f, 8.0f), 0.14f, 0f, false, Color.black);
            var matRoad = GetMat($"{MatDir}/Mat_Sub_Asphalt.mat", lit, new Color(0.56f, 0.54f, 0.49f),
                "Assets/_Project/Textures/PBR/Concrete033/Concrete033_Color.jpg",
                "Assets/_Project/Textures/PBR/Concrete033/Concrete033_NormalGL.jpg",
                new Vector2(2.0f, 10.0f), 0.14f, 0.40f, false, Color.black);
            var matCurb = GetMat($"{MatDir}/Mat_Sub_RoadLine.mat", lit, new Color(0.90f, 0.88f, 0.82f), null, null, Vector2.one, 0.16f, 0f, false, Color.black);
            var matGrass = GetMat($"{MatDir}/Mat_Sub_Astroturf.mat", lit, new Color(0.42f, 0.58f, 0.32f),
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/Grass004/Grass004_1K-JPG_Color.jpg",
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/Grass004/Grass004_1K-JPG_NormalGL.jpg",
                new Vector2(14.0f, 18.0f), 0.08f, 0.85f, false, Color.black);
            var matHedge = GetMat($"{MatDir}/Mat_Sub_Hedge.mat", lit, new Color(0.28f, 0.46f, 0.22f),
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/Grass004/Grass004_1K-JPG_Color.jpg",
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/Grass004/Grass004_1K-JPG_NormalGL.jpg",
                new Vector2(3.5f, 2.2f), 0.06f, 1.05f, false, Color.black);
            var matHedgeTop = GetMat($"{MatDir}/Mat_Sub_HedgeTop.mat", lit, new Color(0.36f, 0.54f, 0.27f),
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/Grass004/Grass004_1K-JPG_Color.jpg",
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/Grass004/Grass004_1K-JPG_NormalGL.jpg",
                new Vector2(4.0f, 2.0f), 0.08f, 0.90f, false, Color.black);
            var matRoof = GetMat($"{MatDir}/Mat_Sub_Roof.mat", lit, new Color(0.46f, 0.43f, 0.39f),
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/RoofingTiles012A/RoofingTiles012A_1K-JPG_Color.jpg",
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/RoofingTiles012A/RoofingTiles012A_1K-JPG_NormalGL.jpg",
                new Vector2(3.0f, 3.0f), 0.16f, 0.70f, false, Color.black);
            var matTrim = GetMat($"{MatDir}/Mat_Sub_TrimWhite.mat", lit, new Color(0.93f, 0.91f, 0.86f), null, null, Vector2.one, 0.18f, 0f, false, Color.black);
            var matShutter = GetMat($"{MatDir}/Mat_Sub_Shutter.mat", lit, new Color(0.18f, 0.20f, 0.19f), null, null, Vector2.one, 0.18f, 0f, false, Color.black);
            var matWood = GetMat($"{MatDir}/Mat_Sub_WoodFloor.mat", lit, new Color(0.68f, 0.56f, 0.40f),
                "Assets/_Project/Textures/PBR/Wood051/Wood051_Color.jpg",
                "Assets/_Project/Textures/PBR/Wood051/Wood051_NormalGL.jpg",
                new Vector2(3.0f, 3.0f), 0.22f, 0.45f, false, Color.black);
            var matWinWarm = GetMat($"{MatDir}/Mat_Sub_WindowWarm.mat", lit, new Color(1.0f, 0.91f, 0.68f), null, null, Vector2.one, 0.12f, 0f, true, new Color(1.0f, 0.88f, 0.58f) * 1.65f);
            var matGazeboGlow = GetMat($"{MatDir}/Mat_Sub_GazeboGlow.mat", lit, new Color(1.0f, 0.95f, 0.78f), null, null, Vector2.one, 0.08f, 0f, true, new Color(1.0f, 0.92f, 0.68f) * 2.40f);
            var matHouseCream = GetMat($"{MatDir}/Mat_Sub_HouseCream.mat", lit, new Color(0.95f, 0.91f, 0.82f),
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/WoodSiding009/WoodSiding009_1K-JPG_Color.jpg",
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/WoodSiding009/WoodSiding009_1K-JPG_NormalGL.jpg",
                new Vector2(2.6f, 2.0f), 0.18f, 0.65f, false, Color.black);
            var matHouseSage = GetMat($"{MatDir}/Mat_Sub_HouseSage.mat", lit, new Color(0.80f, 0.85f, 0.75f),
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/WoodSiding009/WoodSiding009_1K-JPG_Color.jpg",
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/WoodSiding009/WoodSiding009_1K-JPG_NormalGL.jpg",
                new Vector2(2.6f, 2.0f), 0.18f, 0.65f, false, Color.black);
            var matHouseStone = GetMat($"{MatDir}/Mat_Sub_HouseBlue.mat", lit, new Color(0.86f, 0.83f, 0.77f),
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/WoodSiding009/WoodSiding009_1K-JPG_Color.jpg",
                "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG/WoodSiding009/WoodSiding009_1K-JPG_NormalGL.jpg",
                new Vector2(2.6f, 2.0f), 0.18f, 0.65f, false, Color.black);

            var root = new GameObject("Floor_21_Suburban");
            var fir = root.AddComponent<FloorInstanceRoot>();
            var floors = MakeChild(root.transform, "Geometry/Floors");
            var ceilings = MakeChild(root.transform, "Geometry/Ceilings");
            var walls = MakeChild(root.transform, "Geometry/Walls");
            var hedges = MakeChild(root.transform, "HedgeMaze");
            var houses = MakeChild(root.transform, "Houses");
            var lamps = MakeChild(root.transform, "StreetLamps");
            var props = MakeChild(root.transform, "Props");
            var lights = MakeChild(root.transform, "Lights");
            var switchesRoot = MakeChild(root.transform, "LightSwitches");
            var zonesRoot = MakeChild(root.transform, "LightZones");

            // Arrival Spawn on elevated South Terrace (Y=3.2m) framing the winding path, hedge maze, gazebo & warehouse strip lights!
            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.position = new Vector3(0f, 3.25f, -3.6f);
            spawn.rotation = Quaternion.Euler(0f, 0f, 0f);

            // Base astroturf ground across X[-30..30], Z[-12..98.12] (meets north CabinFloor without Z-fighting!)
            CreateBox("FloorSlab_GrassMain", floors, new Vector3(0f, -0.10f, 43.06f), new Vector3(60.4f, 0.20f, 110.24f), matGrass, true);

            // Giant warm-beige indoor warehouse enclosure + exact persistent Elevator wall pockets (South Entry Y=3.20, North Exit Y=0.00)!
            AddWall(walls, "Wall_Bunker_W", -30f, -12f, -30f, 98f, CeilH, matBunker, matTrim, true);
            AddWall(walls, "Wall_Bunker_E",  30f, -12f,  30f, 98f, CeilH, matBunker, matTrim, true);
            AddElevatorPocketWall(walls, "Wall_Bunker_S", -30f, 30f, -12f, 3.20f, CeilH, matBunker, matTrim, createEntryPlug: true);
            AddElevatorPocketWall(walls, "Wall_Bunker_N", -30f, 30f,  98f, 0.00f, CeilH, matBunker, matTrim, createEntryPlug: false);
            CreateBox("CeilingSlab_Warehouse", ceilings, new Vector3(0f, CeilH + 0.15f, 43f), new Vector3(60.4f, 0.30f, 110.4f), matWarehouseCeil, true);

            // Transverse warehouse steel/concrete girders
            for (float z = -4f; z <= 92f; z += 16f)
                CreateBox($"WarehouseGirder_{z:F0}", ceilings, new Vector3(0f, CeilH - 0.34f, z), new Vector3(60.0f, 0.68f, 0.72f), matBunker, false);

            // 5 longitudinal rows of endless industrial fluorescent strip lights (matches Reference #4!)
            foreach (float lx in new[] { -22f, -11f, 0f, 11f, 22f })
            {
                CreateBox($"LightRail_{lx:F0}", ceilings, new Vector3(lx, CeilH - 0.08f, 43f), new Vector3(1.15f, 0.14f, 108f), matBunker, false);
                for (float lz = -6f; lz <= 92f; lz += 6.2f)
                    CreateBox($"LightStrip_{lx:F0}_{lz:F0}", ceilings, new Vector3(lx, CeilH - 0.16f, lz), new Vector3(0.82f, 0.04f, 4.1f), matStripLight, false);
            }

            // Elevated South Arrival Terrace (Y=3.2m, south edge at -12.12 flush to Entry CabinFloor!)
            CreateBox("FloorSlab_SouthTerrace", floors, new Vector3(0f, 1.60f, -5.91f), new Vector3(16.0f, 3.20f, 12.42f), matWalk, true);
            // Balustrade left/right of stair opening (opening X=-2.2..2.2)
            AddBalustrade(floors, "TerraceRail_L", new Vector3(-5.1f, 3.20f, 0.15f), 5.8f, alongZ: false, matTrim);
            AddBalustrade(floors, "TerraceRail_R", new Vector3( 5.1f, 3.20f, 0.15f), 5.8f, alongZ: false, matTrim);
            AddLampPost(lamps, "Lamp_Terrace_L", new Vector3(-2.35f, 3.20f, 0.15f), 1.35f, matTrim, matWinWarm);
            AddLampPost(lamps, "Lamp_Terrace_R", new Vector3( 2.35f, 3.20f, 0.15f), 1.35f, matTrim, matWinWarm);
            // Smooth staircase descending from (0, 3.2, 0.3) down to (0, 0.0, 8.3)
            AddStaircase(floors, "Stair_Arrival", new Vector3(0f, 3.20f, 0.3f), new Vector3(0f, 0.0f, 8.3f), 4.2f, 18, matWalk, matTrim);
            AddBalustrade(floors, "TerraceStairRail_L", new Vector3(-2.25f, 0f, 4.3f), 8.0f, alongZ: true, matTrim, slopedStartY: 3.20f, slopedEndY: 0f);
            AddBalustrade(floors, "TerraceStairRail_R", new Vector3( 2.25f, 0f, 4.3f), 8.0f, alongZ: true, matTrim, slopedStartY: 3.20f, slopedEndY: 0f);
            AddLampPost(lamps, "Lamp_StairFoot_L", new Vector3(-2.25f, 0f, 8.35f), 1.15f, matTrim, matWinWarm);
            AddLampPost(lamps, "Lamp_StairFoot_R", new Vector3( 2.25f, 0f, 8.35f), 1.15f, matTrim, matWinWarm);

            // Real persistent Elevator docks at South Entry (0, 3.20, -13.50, yaw=-90) -> vanishes & plugs Wall_Bunker_S -> relocates to North Exit (0, 0, 99.50, yaw=+90)!

            // Clean seamless winding garden walkway from foot of stairs (Z=8) into Hedge Maze South entrance (Z=24)!
            // (No protruding crossing side-curbs at segment bends.)
            AddWalkSegment(floors, "Path_Curve0", new Vector3(0.0f, 0.015f, 10.6f), new Vector3(3.4f, 0.03f, 5.4f), 0f, matRoad, null);
            AddWalkSegment(floors, "Path_Curve1", new Vector3(1.1f, 0.018f, 14.5f), new Vector3(3.4f, 0.03f, 5.6f), 26f, matRoad, null);
            AddWalkSegment(floors, "Path_Curve2", new Vector3(1.7f, 0.015f, 18.2f), new Vector3(3.4f, 0.03f, 5.2f), -12f, matRoad, null);
            AddWalkSegment(floors, "Path_Curve3", new Vector3(0.4f, 0.018f, 22.0f), new Vector3(3.6f, 0.03f, 5.6f), -22f, matRoad, null);
            AddLampPost(lamps, "Lamp_Path0", new Vector3(-2.1f, 0f, 11.2f), 2.15f, matTrim, matWinWarm);
            AddLampPost(lamps, "Lamp_Path1", new Vector3( 4.1f, 0f, 16.0f), 2.15f, matTrim, matWinWarm);
            AddLampPost(lamps, "Lamp_Path2", new Vector3(-2.0f, 0f, 21.8f), 2.15f, matTrim, matWinWarm);

            // Side walkways branching to West 2-Story House & East Trace House
            CreateBox("Path_ToWestAlley", floors, new Vector3(-11.0f, 0.015f, 22.2f), new Vector3(16.0f, 0.03f, 2.4f), matWalk, false);
            CreateBox("Path_WestAlley", floors, new Vector3(-16.2f, 0.015f, 41.0f), new Vector3(2.8f, 0.03f, 40.0f), matWalk, false);
            CreateBox("Path_ToEastAlley", floors, new Vector3( 11.2f, 0.015f, 22.2f), new Vector3(16.0f, 0.03f, 2.4f), matWalk, false);
            CreateBox("Path_EastAlley", floors, new Vector3( 16.2f, 0.015f, 41.0f), new Vector3(2.8f, 0.03f, 40.0f), matWalk, false);
            // North Avenue stretching from Maze North exit (Z=58) flush to North Elevator threshold (Z=98.0)!
            AddWalkSegment(floors, "North_Avenue", new Vector3(0f, 0.015f, 78.0f), new Vector3(5.6f, 0.03f, 40.0f), 0f, matRoad, matCurb);
            CreateBox("North_WalkW", floors, new Vector3(-3.8f, 0.02f, 78.0f), new Vector3(2.0f, 0.04f, 40.0f), matWalk, false);
            CreateBox("North_WalkE", floors, new Vector3( 3.8f, 0.02f, 78.0f), new Vector3(2.0f, 0.04f, 40.0f), matWalk, false);

            // Side framing hedges along south winding path (forces real exploration!)
            AddHedge(hedges, "Hedge_PathL0", -3.1f, 8.5f, -3.1f, 20.5f, 1.55f, matHedge, matHedgeTop, isAlongZ: true);
            AddHedge(hedges, "Hedge_PathR0",  4.2f, 8.5f,  4.2f, 20.5f, 1.55f, matHedge, matHedgeTop, isAlongZ: true);

            // =========================================================
            // CENTRAL HEDGE MAZE (X[-13.5..13.5], Z[24..58]) with Glowing Gazebo at (0, 0, 41)!
            // 4 portals: South (X=0, Z=24), West (X=-13.5, Z=41), East (X=+13.5, Z=41), North (X=0, Z=58)
            // =========================================================
            // Outer maze ring with 4 doorway openings
            AddHedge(hedges, "HM_S_L", -13.5f, 24f, -1.8f, 24f, 2.25f, matHedge, matHedgeTop, false);
            AddHedge(hedges, "HM_S_R",   1.8f, 24f, 13.5f, 24f, 2.25f, matHedge, matHedgeTop, false);
            AddHedge(hedges, "HM_N_L", -13.5f, 58f, -1.8f, 58f, 2.25f, matHedge, matHedgeTop, false);
            AddHedge(hedges, "HM_N_R",   1.8f, 58f, 13.5f, 58f, 2.25f, matHedge, matHedgeTop, false);
            AddHedge(hedges, "HM_W_S", -13.5f, 24f, -13.5f, 39.0f, 2.25f, matHedge, matHedgeTop, true);
            AddHedge(hedges, "HM_W_N", -13.5f, 43.0f, -13.5f, 58f, 2.25f, matHedge, matHedgeTop, true);
            AddHedge(hedges, "HM_E_S",  13.5f, 24f,  13.5f, 39.0f, 2.25f, matHedge, matHedgeTop, true);
            AddHedge(hedges, "HM_E_N",  13.5f, 43.0f,  13.5f, 58f, 2.25f, matHedge, matHedgeTop, true);

            // Inner concentric labyrinth rings (creates true twists, dead ends, and rewarding center reveal!)
            AddHedge(hedges, "HM_R1_S_L", -9.2f, 29.0f, -2.6f, 29.0f, 2.15f, matHedge, matHedgeTop, false);
            AddHedge(hedges, "HM_R1_S_R",  2.6f, 29.0f,  9.2f, 29.0f, 2.15f, matHedge, matHedgeTop, false);
            AddHedge(hedges, "HM_R1_W_S", -9.2f, 29.0f, -9.2f, 37.5f, 2.15f, matHedge, matHedgeTop, true);
            AddHedge(hedges, "HM_R1_W_N", -9.2f, 44.5f, -9.2f, 53.0f, 2.15f, matHedge, matHedgeTop, true);
            AddHedge(hedges, "HM_R1_E_S",  9.2f, 29.0f,  9.2f, 36.5f, 2.15f, matHedge, matHedgeTop, true);
            AddHedge(hedges, "HM_R1_E_N",  9.2f, 43.5f,  9.2f, 53.0f, 2.15f, matHedge, matHedgeTop, true);
            AddHedge(hedges, "HM_R1_N_L", -9.2f, 53.0f, -3.2f, 53.0f, 2.15f, matHedge, matHedgeTop, false);
            AddHedge(hedges, "HM_R1_N_R",  3.2f, 53.0f,  9.2f, 53.0f, 2.15f, matHedge, matHedgeTop, false);

            // Inner baffle walls around Gazebo court (X[-5.2..5.2], Z[34.5..47.5]) — forces curving around corners!
            AddHedge(hedges, "HM_R2_S", -5.2f, 34.5f,  5.2f, 34.5f, 2.10f, matHedge, matHedgeTop, false); // blocks straight rush!
            AddHedge(hedges, "HM_R2_W", -5.2f, 34.5f, -5.2f, 42.5f, 2.10f, matHedge, matHedgeTop, true);
            AddHedge(hedges, "HM_R2_E",  5.2f, 39.5f,  5.2f, 47.5f, 2.10f, matHedge, matHedgeTop, true);
            AddHedge(hedges, "HM_R2_N", -5.2f, 47.5f,  1.2f, 47.5f, 2.10f, matHedge, matHedgeTop, false);
            // Small dead-end wing baffles for maze flavor
            AddHedge(hedges, "HM_Baf_SW", -11.4f, 33.5f, -9.2f, 33.5f, 2.10f, matHedge, matHedgeTop, false);
            AddHedge(hedges, "HM_Baf_NE",   9.2f, 48.0f, 11.4f, 48.0f, 2.10f, matHedge, matHedgeTop, false);
            AddHedge(hedges, "HM_Baf_SE",   2.6f, 24.0f,  2.6f, 27.0f, 2.10f, matHedge, matHedgeTop, true);
            AddHedge(hedges, "HM_Baf_NW",  -3.2f, 53.0f, -3.2f, 56.0f, 2.10f, matHedge, matHedgeTop, true);

            // Central Gazebo Pavilion Floor + Glowing Lantern Dome + Solid Control Pillar (for Patch #6 Switch #1!)
            CreateBox("FloorSlab_Gazebo", floors, new Vector3(0f, 0.04f, 41f), new Vector3(6.4f, 0.08f, 6.4f), matWalk, true);
            foreach (float gx in new[] { -2.6f, 2.6f })
                foreach (float gz in new[] { 38.4f, 43.6f })
                    CreateBox($"GazeboCol_{gx:F0}_{gz:F0}", houses, new Vector3(gx, 1.55f, gz), new Vector3(0.24f, 3.1f, 0.24f), matTrim, true);
            CreateBox("GazeboRoof_Base", houses, new Vector3(0f, 3.18f, 41f), new Vector3(6.0f, 0.24f, 6.0f), matTrim, true);
            CreateBox("GazeboLantern_Glass", houses, new Vector3(0f, 3.95f, 41f), new Vector3(2.8f, 1.35f, 2.8f), matGazeboGlow, false);
            CreateBox("GazeboLantern_Cap", houses, new Vector3(0f, 4.72f, 41f), new Vector3(3.3f, 0.22f, 3.3f), matTrim, true);
            // Solid center kiosk pillar (0.80 x 2.80 x 0.80 at (0, 1.4, 41) -> South face Z = 40.60!)
            CreateBox("Wall_GazeboPillar", walls, new Vector3(0f, 1.40f, 41.0f), new Vector3(0.80f, 2.80f, 0.80f), matTrim, true);
            CreateBox("GazeboPillar_Cap", walls, new Vector3(0f, 2.88f, 41.0f), new Vector3(0.96f, 0.16f, 0.96f), matRoof, false);

            // =========================================================
            // SUBURBAN HOUSES (Classic Colonial Cream/Sage/Stone w/ Shutters, Porches, Windows)
            // =========================================================
            // Flanking South Garden Lane
            BuildSuburbanHouse(houses, "House_S_W", new Vector3(-13.8f, 0f, 14f), facingEast: true, walkIn: false, twoStory: true, matHouseCream, matRoof, matTrim, matShutter, matWinWarm, matWalk, matWood);
            BuildSuburbanHouse(houses, "House_S_E", new Vector3( 13.8f, 0f, 14f), facingEast: false, walkIn: false, twoStory: true, matHouseSage, matRoof, matTrim, matShutter, matWinWarm, matWalk, matWood);
            // WEST WALK-IN TWO-STORY HOUSE (Staircase inside to Upper Mezzanine overlooking Hedge Maze! Switch #2 upstairs!)
            var hWestUpperWall = BuildSuburbanHouse(houses, "House_W2_MazeView", new Vector3(-22.2f, 0f, 41f), facingEast: true, walkIn: true, twoStory: true, matHouseCream, matRoof, matTrim, matShutter, matWinWarm, matWalk, matWood);
            // EAST WALK-IN HOUSE (Trace #2 + Switch #3!)
            var hEastWall = BuildSuburbanHouse(houses, "House_E2_Trace", new Vector3(22.2f, 0f, 41f), facingEast: false, walkIn: true, twoStory: false, matHouseStone, matRoof, matTrim, matShutter, matWinWarm, matWalk, matWood);
            // North Avenue Neighborhood (4 framing houses leading eye to ExitLift!)
            BuildSuburbanHouse(houses, "House_N1_W", new Vector3(-14.2f, 0f, 67f), facingEast: true, walkIn: false, twoStory: true, matHouseSage, matRoof, matTrim, matShutter, matWinWarm, matWalk, matWood);
            BuildSuburbanHouse(houses, "House_N2_W", new Vector3(-14.2f, 0f, 82f), facingEast: true, walkIn: false, twoStory: true, matHouseCream, matRoof, matTrim, matShutter, matWinWarm, matWalk, matWood);
            BuildSuburbanHouse(houses, "House_N1_E", new Vector3( 14.2f, 0f, 67f), facingEast: false, walkIn: false, twoStory: true, matHouseCream, matRoof, matTrim, matShutter, matWinWarm, matWalk, matWood);
            BuildSuburbanHouse(houses, "House_N2_E", new Vector3( 14.2f, 0f, 82f), facingEast: false, walkIn: false, twoStory: true, matHouseStone, matRoof, matTrim, matShutter, matWinWarm, matWalk, matWood);

            // Avenue globe lamps
            foreach (float lz in new[] { 62f, 74f, 86f })
            {
                AddLampPost(lamps, $"Lamp_N_W_{lz:F0}", new Vector3(-4.5f, 0f, lz), 2.35f, matTrim, matWinWarm);
                AddLampPost(lamps, $"Lamp_N_E_{lz:F0}", new Vector3( 4.5f, 0f, lz), 2.35f, matTrim, matWinWarm);
            }

            // Trace #2 inside House_E2_Trace!
            SpawnTraceSet(props, "Trace2_HouseEast", new Vector3(22.2f, 0.08f, 38.6f), 270f, includeDeadFlashlight: false, includeCoffeeMug: true);

            // 3 Switches (max 3!) strictly mounted on solid walls (Patch #6: surface + 0.060m * normal!)
            Color warmHome = new Color(1.0f, 0.92f, 0.72f);
            Color whLight = new Color(1.0f, 0.95f, 0.84f);
            var allSwitches = new List<LightSwitch>();
            // Switch #1: Gazebo Center Kiosk Pillar (South face Z = 40.60 -> mount Z = 40.540, facing -Z)
            allSwitches.Add(BuildSwitchZone(zonesRoot, switchesRoot, "Maze Gazebo",
                new Vector3(0f, 1.25f, 40.540f), Vector3.back,
                new Vector3(0f, 3.00f, 39.2f), warmHome, 24.0f, 18.0f));
            // Switch #2: West Two-Story House Upper Landing (floor Y = 3.60 -> switch Y = 4.85, facing +X!)
            allSwitches.Add(BuildSwitchZone(zonesRoot, switchesRoot, "Upper House",
                new Vector3(hWestUpperWall.x + 0.060f, 3.60f + 1.25f, 41.0f), Vector3.right,
                new Vector3(-22.2f, 6.70f, 41.0f), warmHome, 20.0f, 16.0f));
            // Switch #3: East Trace House Dining (floor Y = 0.08 -> switch Y = 1.33, facing -X!)
            allSwitches.Add(BuildSwitchZone(zonesRoot, switchesRoot, "East Dining",
                new Vector3(hEastWall.x - 0.060f, 1.33f, 41.0f), Vector3.left,
                new Vector3(22.2f, 3.35f, 41.0f), warmHome, 20.0f, 16.0f));

            // 7 Overhead warm-industrial warehouse Soft Spot lights (Patch #1!)
            float[] lzs = { 0f, 18f, 34f, 48f, 64f, 78f, 92f };
            for (int i = 0; i < lzs.Length; i++)
                AddSpot(lights, $"Spot_Warehouse_{i:00}", new Vector3(0f, CeilH - 0.35f, lzs[i]), Quaternion.Euler(90f, 0f, 0f), whLight, 82.0f, 42.0f, 162f, 108f);

            // Ambient indoor warehouse ventilation hum (CC0 Freesound #671456!)
            AddFloorAmbienceAudio(root.transform, "Act5_WarehouseVentAudio", "Assets/_Project/Audio/SFX/SFX_Act5_WarehouseVent_671456.mp3", 0.20f);

            fir.SetReferences(allSwitches, new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn);
            var prefab = SavePrefab(root, $"{PrefabDir}/Floor_21_Suburban.prefab");

            var cfg = SaveConfig($"{CfgDir}/FloorConfig_Act5_F21.asset", "Act5_F21 (Suburban Warehouse Maze 404)",
                "Elevated arrival terrace overlooking a hedge maze, glowing gazebo, 2-story walk-in house & neighborhood.",
                new Color(0.84f, 0.80f, 0.66f), new Color(0.66f, 0.64f, 0.52f), new Color(0.36f, 0.42f, 0.28f));

            return SaveFloorDef($"{DefDir}/FloorDef_22_Floor21.asset", "floor_21", "404", "Floor 21 · Green Basement",
                "Indoor warehouse suburbia with hedge maze, glowing gazebo & two-story house overlook (3 switches, Trace #2, real relocating Elevator).", cfg, prefab,
                useHaze: true, hazeCol: new Color(0.64f, 0.62f, 0.52f), hazeDens: 0.011f,
                spawnPos: new Vector3(0f, 3.25f, -3.6f), spawnYaw: 0f, isSafe: false,
                useRelocatingElev: true, hasEntryAnchor: true,
                entryPos: new Vector3(0f, 3.20f, -13.50f), entryYaw: -90f,
                exitPos: new Vector3(0f, 0.00f, 99.50f), exitYaw: 90f,
                filterPreset: FloorPostFilterPreset.SuburbanNostalgic);
        }

        // =====================================================================
        // FLOOR 23 (B-∞) — POOLROOMS (3-Zone Maze: Retro Natatorium -> Curved Sunlit Pool & Mezzanine -> Flooded Portal Labyrinth)
        // Inspired by Poolrooms References #1, #2 & #3!
        // =====================================================================
        private static FloorDefinitionSO BuildFloor23Poolrooms()
        {
            const float CeilH = 6.8f;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Zone 1 materials (ArtPalette — warm retro natatorium, fine 0.11m anti-moire ivory mosaic, soft light grout, gentle caustics)
            var matWarmTile = GetPoolMosaicMat($"{MatDir}/Mat_Pool_WarmTile.mat",
                tileCol: ArtPalette.PoolTileWarmNat,
                groutCol: ArtPalette.PoolGroutWarm,
                tileSize: 0.11f, smoothness: 0.50f, cylindrical: false, colRadius: 0.72f, causticsInt: 0.13f);
            var matTerracotta = GetMat($"{MatDir}/Mat_Pool_Terracotta.mat", lit, ArtPalette.PoolTerracotta,
                "Assets/_Project/Textures/PBR/Plaster003/Plaster003_Color.jpg",
                "Assets/_Project/Textures/PBR/Plaster003/Plaster003_NormalGL.jpg",
                new Vector2(1.5f, 3.0f), 0.30f, 0.35f, false, Color.black);
            var matStripeOrange = GetMat($"{MatDir}/Mat_Pool_StripeOrange.mat", lit, ArtPalette.PoolStripeAmber, null, null, Vector2.one, 0.30f, 0f, false, Color.black);
            var matWarmBulb = GetMat($"{MatDir}/Mat_Pool_WarmBulb.mat", lit, ArtPalette.PoolSkylightWarm, null, null, Vector2.one, 0.08f, 0f, true, ArtPalette.PoolSunKeyWarm * 2.1f);
            var matWaterOlive = GetPoolWaterMat($"{MatDir}/Mat_Pool_WaterOlive.mat",
                shallowCol: ArtPalette.PoolWaterOliveShal,
                deepCol: ArtPalette.PoolWaterOliveDeep,
                causticsCol: ArtPalette.PoolCausticsWater,
                causticsInt: 0.00f, reflectStr: 0.68f, specStr: 0.40f);

            // Zone 2 & 3 materials (Ref #1: fine 0.11m anti-moire ivory ceramic mosaic <= 0.88, thin light grout, gentle caustics, planar-reflective teal water!)
            var matTile = GetPoolMosaicMat($"{MatDir}/Mat_Pool_WhiteTile.mat",
                tileCol: ArtPalette.PoolTileIvory,
                groutCol: ArtPalette.PoolGroutGreenGrey,
                tileSize: 0.11f, smoothness: 0.54f, cylindrical: false, colRadius: 0.72f, causticsInt: 0.12f);
            var matTileCol = GetPoolMosaicMat($"{MatDir}/Mat_Pool_ColumnTile.mat",
                tileCol: ArtPalette.PoolTileIvory,
                groutCol: ArtPalette.PoolGroutGreenGrey,
                tileSize: 0.11f, smoothness: 0.58f, cylindrical: true, colRadius: 0.72f, causticsInt: 0.14f);
            var matTileFloor = GetPoolMosaicMat($"{MatDir}/Mat_Pool_FloorTile.mat",
                tileCol: ArtPalette.PoolTileFloorIvory,
                groutCol: ArtPalette.PoolGroutGreenGrey,
                tileSize: 0.11f, smoothness: 0.50f, cylindrical: false, colRadius: 0.72f, causticsInt: 0.0f);
            var matTunnelDark = GetMat($"{MatDir}/Mat_Pool_TunnelDark.mat", lit, ArtPalette.PoolTunnelWarmDark, null, null, Vector2.one, 0.14f, 0f, false, Color.black);
            var matSkylight = GetMat($"{MatDir}/Mat_Pool_Skylight.mat", lit, ArtPalette.PoolSkylightWarm, null, null, Vector2.one, 0.06f, 0f, true, ArtPalette.PoolSunKeyWarm * 2.0f);
            var matWater = GetPoolWaterMat($"{MatDir}/Mat_Pool_Water.mat",
                shallowCol: ArtPalette.PoolWaterShallow,
                deepCol: ArtPalette.PoolWaterDeep,
                causticsCol: ArtPalette.PoolCausticsWater,
                causticsInt: 0.00f, reflectStr: 0.72f, specStr: 0.42f);
            // Brushed stainless steel from ambientCG Metal011 (CC0)
            var matSteel = GetMat($"{MatDir}/Mat_Pool_LadderSteel.mat", lit, ArtPalette.PoolLadderSteel,
                "Assets/_Project/ThirdParty/Poolroom_CC0/Metal011/Metal011_1K-JPG_Color.jpg",
                "Assets/_Project/ThirdParty/Poolroom_CC0/Metal011/Metal011_1K-JPG_NormalGL.jpg",
                new Vector2(2f, 2f), 0.84f, 0.22f, false, Color.black, 0.92f);
            var dirCloudCookie = PoolroomsProceduralGeometry.EnsureCloudDirCookie();
            var shaftMat = GetLightShaftMat($"{MatDir}/Mat_Pool_LightShaft.mat");
            var matClerestoryGlass = GetMat($"{MatDir}/Mat_Pool_ClerestoryGlass.mat", lit, new Color(1.0f, 0.98f, 0.93f, 0.14f),
                null, null, Vector2.one, 0.08f, 0f, false, Color.black, 0f, transparent: true);
            const string PoolMeshDir = "Assets/_Project/Models/Poolrooms_Procedural";

            var root = new GameObject("Floor_23_Poolrooms");
            var fir = root.AddComponent<FloorInstanceRoot>();
            var floors = MakeChild(root.transform, "Geometry/Floors");
            var ceilings = MakeChild(root.transform, "Geometry/Ceilings");
            var walls = MakeChild(root.transform, "Geometry/Walls");
            var waterRoot = MakeChild(root.transform, "Water");
            var details = MakeChild(root.transform, "PoolDetails");
            var props = MakeChild(root.transform, "Props");
            var lights = MakeChild(root.transform, "Lights");
            var switchesRoot = MakeChild(root.transform, "LightSwitches");
            var zonesRoot = MakeChild(root.transform, "LightZones");

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.position = new Vector3(0f, 0.05f, -5.0f);
            spawn.rotation = Quaternion.Euler(0f, 0f, 0f);

            // Outer white-ceramic perimeter (X[-24..24], Z[-12..98]) + exact persistent Elevator wall pockets!
            // East wall splits around Z=24.6..57.4 to create an intentional clerestory glass bay letting ONLY our Directional sun into Zone 2!
            AddWall(walls, "Wall_Pool_W", -24f, -12f, -24f, 98f, CeilH, matTile, matTile, true);
            AddWall(walls, "Wall_Pool_E_S",  24f, -12f,  24f, 24.6f, CeilH, matTile, matTile, true);
            AddWall(walls, "Wall_Pool_E_N",  24f, 57.4f,  24f, 98f, CeilH, matTile, matTile, true);
            // Lower solid parapet (Y=0..1.25m, TwoSided) + Upper solid header (Y=6.05..6.8m, TwoSided)
            // Raised header bottom to 6.05m so low 5.8° sun clears all foreground columns, deck AND curved NW back wall!
            CreateBox("Wall_Pool_E_BayLow", walls, new Vector3(24f, 0.625f, 41.0f), new Vector3(0.28f, 1.25f, 32.84f), matTile, true);
            CreateBox("Header_Pool_E_BayTop", walls, new Vector3(24f, 6.425f, 41.0f), new Vector3(0.276f, 0.75f, 32.84f), matTile, true);
            // Translucent glass pane (ShadowCastingMode.Off so sunlight enters cleanly; collider present so player stays sealed!)
            var glassBay = CreateBox("Clerestory_Z2_Glass", walls, new Vector3(24f, 3.65f, 41.0f), new Vector3(0.06f, 4.80f, 32.8f), matClerestoryGlass, true);
            glassBay.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            // Subtle architectural vertical mullions casting realistic window-frame shadow accents
            foreach (float mz in new[] { 30.0f, 38.0f, 46.0f, 52.0f })
                CreateBox($"Wall_Mullion_E_{mz:F0}", walls, new Vector3(24f, 3.65f, mz), new Vector3(0.26f, 4.84f, 0.28f), matTile, true);
            AddElevatorPocketWall(walls, "Wall_Pool_S", -24f, 24f, -12f, 0f, CeilH, matWarmTile, matWarmTile, createEntryPlug: true);
            AddElevatorPocketWall(walls, "Wall_Pool_N", -24f, 24f,  98f, 0f, CeilH, matTile, matTile, createEntryPlug: false);

            // Entry & Exit dry platforms flush to +/-12.12 / 98.12 (zero Z-fighting with CabinFloor!)
            CreateBox("FloorSlab_Entry", floors, new Vector3(0f, -0.08f, -6.26f), new Vector3(48.4f, 0.20f, 11.72f), matWarmTile, true);
            CreateBox("FloorSlab_Exit", floors, new Vector3(0f, -0.08f, 93.16f), new Vector3(48.4f, 0.20f, 9.92f), matTileFloor, true);
            // Real persistent Elevator docks at South Entry (0, 0, -13.50, yaw=-90) -> vanishes & plugs Wall_Pool_S -> relocates to North Exit (0, 0, 99.50, yaw=+90)!

            // =================================================================
            // ZONE 1 — CURVED RETRO WARM NATATORIUM HALL (Z = -0.4 .. 24.0, Organic Lagoon + Vaulted Ceiling!)
            // =================================================================
            const float Z1H = 5.4f;
            // Subtle curved barrel-vault ceiling sweeping across Zone 1 (springY=4.45 -> crownY=5.75, sealed lunettes!)
            PoolroomsMeshUtil.CreateVaultedCeilingSpan("VaultCeil_Z1", ceilings, -24.2f, 24.2f, -12.2f, 24.2f, 4.55f, 5.85f, 24, true, matWarmTile, PoolMeshDir);
            // Flat perimeter backstop ceiling strictly hidden above vault so zero top sky cracks (TwoSided sealed!)
            CreateBox("CeilingSlab_Z1", ceilings, new Vector3(0f, 5.98f, 6.0f), new Vector3(48.4f, 0.30f, 36.4f), matWarmTile, true);

            // Organic kidney-shaped spline lagoon carved into the dry Zone 1 tiled deck!
            // Basin topY = -0.20m -> step up to deck (+0.02m) = 0.22m < Player CC stepOffset (0.25m)!
            var z1Lagoon = PoolroomsMeshUtil.EvalClosedCatmullRom(new[] {
                new Vector2(-13.5f,  3.2f), new Vector2( -5.0f,  1.6f), new Vector2(  6.5f,  2.4f),
                new Vector2( 14.8f,  5.6f), new Vector2( 15.6f, 13.8f), new Vector2( 11.8f, 20.6f),
                new Vector2(  1.5f, 21.8f), new Vector2( -9.5f, 20.8f), new Vector2(-16.2f, 15.2f),
                new Vector2(-16.6f,  8.2f)
            }, 8);
            CreateBox("FloorSlab_Z1Basin", floors, new Vector3(0f, -0.30f, 11.9f), new Vector3(48.4f, 0.20f, 25.0f), matWarmTile, true);
            PoolroomsMeshUtil.CreateOrganicPoolBasinCutout("DeckCutout_Z1", floors,
                new Vector2(-24.2f, -0.4f), new Vector2(24.2f, 24.2f), z1Lagoon, 0.02f, -0.20f, matWarmTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateSplineBullnoseCoping("Coping_Z1_Lagoon", floors,
                z1Lagoon, rimWidth: 0.48f, lipOverhang: 0.14f, topY: 0.032f, skirtBotY: -0.22f, fillIslandTop: false, matWarmTile, PoolMeshDir);

            // Terracotta dado accent bands along Zone 1 perimeter
            CreateBox("Accent_Z1_W", details, new Vector3(-23.82f, 1.35f, 6.0f), new Vector3(0.06f, 0.35f, 35.5f), matStripeOrange, false);
            CreateBox("Accent_Z1_E", details, new Vector3( 23.82f, 1.35f, 6.0f), new Vector3(0.06f, 0.35f, 35.5f), matStripeOrange, false);
            // Smooth 36-segment terracotta columns (Ø=1.24m) rising from rounded white-tiled plinth islands!
            foreach (float cz in new[] { 4.5f, 12.5f, 20.0f })
            {
                foreach (float cx in new[] { -10.5f, 0f, 10.5f })
                {
                    if (cx == 0f && cz == 4.5f) continue; // keep dramatic center sightline clear!
                    AddCylinder($"Pedestal_Z1_{cx:F0}_{cz:F0}", floors, new Vector3(cx, -0.06f, cz), 1.45f, 0.28f, matWarmTile, true);
                    PoolroomsMeshUtil.CreateSmoothColumn($"Wall_ColZ1_{cx:F0}_{cz:F0}", walls,
                        new Vector3(cx, 2.95f, cz), 0.62f, 6.10f, matTerracotta, PoolMeshDir, 36);
                }
            }
            // Recessed warm ceiling panels hugging the curved Zone 1 vault underside
            for (float x = -15f; x <= 15f; x += 7.5f)
                for (float z = 3.5f; z <= 20.5f; z += 5.2f)
                {
                    float u = (x + 24.2f) / 48.4f;
                    float yV = 4.55f + Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.72f) * (5.85f - 4.55f) - 0.04f;
                    CreateBox($"Bulb_Z1_{x:F0}_{z:F0}", ceilings, new Vector3(x, yV, z), new Vector3(0.95f, 0.04f, 0.95f), matWarmBulb, false);
                }

            var w1 = CreateBox("WaterPlane_Z1", waterRoot, new Vector3(0f, -0.05f, 12.0f), new Vector3(36.8f, 0.02f, 24.4f), matWaterOlive, false);
            w1.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            AddWaterSlowTrigger(waterRoot, "SlowZone_Z1", new Vector3(0f, 0.6f, 12.0f), new Vector3(36.4f, 1.8f, 23.6f));

            // Dividing Wall at Z = 24.2 with 3 dark tunnel portals (West Tunnel, Center Portal, East Tunnel) leading to Zone 2!
            AddPortalDivider(walls, "Wall_Z1Z2_Div", 24.2f, Z1H, CeilH, matWarmTile, new[] { -14.0f, 0.0f, 14.0f }, 3.4f, 3.0f);
            foreach (float px in new[] { -14.0f, 0.0f, 14.0f })
            {
                CreateBox($"TunnelTrim_L_{px:F0}", details, new Vector3(px - 1.72f, 1.50f, 23.75f), new Vector3(0.14f, 3.0f, 0.95f), matTunnelDark, false);
                CreateBox($"TunnelTrim_R_{px:F0}", details, new Vector3(px + 1.72f, 1.50f, 23.75f), new Vector3(0.14f, 3.0f, 0.95f), matTunnelDark, false);
                CreateBox($"TunnelTrim_T_{px:F0}", details, new Vector3(px, 3.02f, 23.75f), new Vector3(3.58f, 0.14f, 0.95f), matTunnelDark, false);
            }

            // =================================================================
            // ZONE 2 — HERO REF #1 CURVED ORGANIC SANCTUARY, BULLNOSE PENINSULAS, VAULTED COVES & MEZZANINE (Z = 24.2 .. 58.0!)
            // =================================================================
            // Solid Zone 2 West/Center ceiling (extends to X=12.22 so zero skylight edge peeks into Ref #1!) + airtight Z3 ceiling.
            CreateBox("CeilingSlab_Z2_MainW", ceilings, new Vector3(-5.99f, CeilH + 0.15f, 40.71f), new Vector3(36.42f, 0.30f, 33.42f), matTile, true);
            CreateBox("CeilingSlab_Z2_EastRim", ceilings, new Vector3(18.20f, CeilH + 0.15f, 24.31f), new Vector3(12.00f, 0.30f, 0.62f), matTile, true);
            CreateBox("CeilingSlab_Z3", ceilings, new Vector3(0f, CeilH + 0.15f, 77.79f), new Vector3(48.40f, 0.30f, 40.82f), matTile, true);
            var eastAtriumGlass = CreateBox("Skylight_Z2_EastAtrium_Glass", ceilings, new Vector3(18.11f, CeilH + 0.10f, 41.00f), new Vector3(11.78f, 0.08f, 32.76f), matClerestoryGlass, true);
            eastAtriumGlass.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var skyCanopy = CreateBox("Skylight_Z2_SkyCanopy", ceilings, new Vector3(18.11f, CeilH + 0.65f, 41.00f), new Vector3(15.0f, 0.06f, 35.0f), matSkylight, false);
            skyCanopy.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            skyCanopy.GetComponent<Renderer>().receiveShadows = false;

            // Basin topY = -0.20m -> step up to dry coping (+0.02m) = 0.22m < Player CC stepOffset (0.25m)!
            CreateBox("FloorSlab_Z2Basin", floors, new Vector3(0f, -0.30f, 41.1f), new Vector3(48.4f, 0.20f, 33.8f), matTileFloor, true);
            var w2 = CreateBox("WaterPlane_Z2", waterRoot, new Vector3(0f, -0.05f, 41.1f), new Vector3(47.6f, 0.02f, 33.6f), matWater, false);
            w2.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            AddWaterSlowTrigger(waterRoot, "SlowZone_Z2", new Vector3(0f, 0.6f, 41.1f), new Vector3(47.2f, 1.8f, 32.8f));

            // 1. HERO ORGANIC CURVED PENINSULA ISLAND (S-curved Catmull-Rom lagoon island matching Ref #1 foreground & mid-pool!)
            var heroPeninsula = PoolroomsMeshUtil.EvalClosedCatmullRom(new[] {
                new Vector2(-4.4f, 24.4f), new Vector2( 0.2f, 24.4f), new Vector2( 0.6f, 30.8f),
                new Vector2(-0.2f, 36.2f), new Vector2(-0.8f, 42.0f), new Vector2(-0.1f, 46.8f),
                new Vector2(-2.4f, 48.2f), new Vector2(-4.7f, 46.8f), new Vector2(-4.4f, 41.4f),
                new Vector2(-4.6f, 34.5f)
            }, 8);
            PoolroomsMeshUtil.CreateOrganicIsland("Island_Z2_HeroSpine", floors, heroPeninsula, 0.026f, -0.22f, matTileFloor, PoolMeshDir);

            // 2. Curved West Organic Bridge Island connecting hero peninsula cleanly to Switch #1 West Terrace!
            var westBridge = PoolroomsMeshUtil.EvalClosedCatmullRom(new[] {
                new Vector2(-17.8f, 38.4f), new Vector2(-11.5f, 38.2f), new Vector2(-4.0f, 38.7f),
                new Vector2(-4.0f, 42.5f), new Vector2(-11.5f, 42.8f), new Vector2(-17.8f, 42.6f)
            }, 7);
            PoolroomsMeshUtil.CreateOrganicIsland("Island_Z2_WestBridge", floors, westBridge, 0.018f, -0.22f, matTileFloor, PoolMeshDir);

            // 3. Curved East Promenade Sweeping gracefully from South portal (+14) toward Stair_Mezz_Up!
            var eastCurve = PoolroomsMeshUtil.EvalClosedCatmullRom(new[] {
                new Vector2(-1.2f, 26.2f), new Vector2( 6.2f, 25.4f), new Vector2(14.5f, 26.2f),
                new Vector2(15.2f, 30.8f), new Vector2( 6.2f, 30.2f), new Vector2(-1.2f, 30.8f)
            }, 7);
            PoolroomsMeshUtil.CreateOrganicIsland("Island_Z2_EastCurve", floors, eastCurve, 0.012f, -0.22f, matTileFloor, PoolMeshDir);

            // West Dry Terrace Deck (houses Switch #1 flush on Wall_Pool_W at X=-23.802, Z=41.0!)
            CreateBox("FloorSlab_WestDeck", floors, new Vector3(-20.4f, -0.092f, 41.0f), new Vector3(7.4f, 0.20f, 13.0f), matTileFloor, true);

            // 4. Sweeping Curved Amphitheater Wing Walls flanking open Zone 3 portals (X=-16, 0, +18.2 stay WIDE open!)
            var nwCurvePts = PoolroomsMeshUtil.EvalOpenCatmullRom(new[] {
                new Vector2(-23.8f, 47.0f), new Vector2(-22.2f, 52.8f), new Vector2(-18.6f, 57.4f)
            }, 10);
            PoolroomsMeshUtil.CreateCurvedWallShell("CurvedWall_Z2_NW_Wing", walls, nwCurvePts, -0.24f, CeilH + 0.05f, 0.45f, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateSplineCeilingCove("VaultCove_Z2_NW_Wing", ceilings, nwCurvePts, CeilH, 2.2f, false, matTile, PoolMeshDir);

            var backMidPts = PoolroomsMeshUtil.EvalOpenCatmullRom(new[] {
                new Vector2(-13.4f, 57.5f), new Vector2(-9.0f, 53.6f), new Vector2(-2.6f, 56.6f)
            }, 10);
            PoolroomsMeshUtil.CreateCurvedWallShell("CurvedWall_Z2_CenterArc", walls, backMidPts, -0.24f, CeilH + 0.05f, 0.45f, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateSplineCeilingCove("VaultCove_Z2_CenterArc", ceilings, backMidPts, CeilH, 2.2f, true, matTile, PoolMeshDir);

            var backEastPts = PoolroomsMeshUtil.EvalOpenCatmullRom(new[] {
                new Vector2( 2.8f, 57.4f), new Vector2( 8.8f, 52.8f), new Vector2(14.8f, 57.4f)
            }, 10);
            PoolroomsMeshUtil.CreateCurvedWallShell("CurvedWall_Z2_EastArc", walls, backEastPts, -0.24f, CeilH + 0.05f, 0.45f, matTile, PoolMeshDir);
            PoolroomsMeshUtil.CreateSplineCeilingCove("VaultCove_Z2_EastArc", ceilings, backEastPts, CeilH, 2.2f, true, matTile, PoolMeshDir);

            // Wide smooth vaulted ceiling cove along West perimeter wall (keeps East skylight unobstructed!)
            var westLinePts = PoolroomsMeshUtil.EvalOpenCatmullRom(new[] {
                new Vector2(-23.86f, 24.4f), new Vector2(-23.86f, 41.0f), new Vector2(-23.86f, 57.6f)
            }, 8);
            PoolroomsMeshUtil.CreateSplineCeilingCove("VaultCove_Z2_West", ceilings, westLinePts, CeilH, 2.35f, false, matTile, PoolMeshDir);

            // High-resolution 36-segment cylindrical mosaic columns (Ø=1.44m, radius=0.72m — matching Ref #1!)
            // Rising seamlessly out of organic rounded peninsulas straight into the vaulted ceiling!
            foreach (var p in new[] {
                new Vector2(-2.4f, 30.8f), new Vector2(-2.4f, 44.5f), new Vector2(-13.2f, 40.5f),
                new Vector2( 6.0f, 28.0f), new Vector2( 5.6f, 46.5f) })
                PoolroomsMeshUtil.CreateSmoothColumn($"Wall_ColZ2_{p.x:F0}_{p.y:F0}", walls,
                    new Vector3(p.x, CeilH * 0.5f, p.y), 0.72f, CeilH + 0.2f, matTileCol, PoolMeshDir, 36);

            // Iconic curved stainless-steel pool ladders (plaggy CC0 + ambientCG Metal011) mounted FLUSH onto curved coping lips!
            AddPoolLadder(details, "PoolLadder_A", new Vector3(-0.32f, 0f, 37.5f), yaw: 90f, matSteel);
            AddPoolLadder(details, "PoolLadder_B", new Vector3(-4.48f, 0f, 33.8f), yaw: -90f, matSteel);
            AddPoolLadder(details, "PoolLadder_C", new Vector3(-2.40f, 0f, 48.02f), yaw: 0f, matSteel);

            // UPPER DRY MEZZANINE GALLERY + CLEAN CLOSED UNDER-BASE + TWO STAIRCASES
            // (Seals dark under-mezzanine gap visible from Z=25.5 in Tahap B!)
            CreateBox("FloorSlab_Z2_MezzBase", floors, new Vector3(18.8f, -0.08f, 43.0f), new Vector3(10.6f, 0.20f, 32.0f), matTileFloor, true);
            AddStaircase(floors, "Stair_Mezz_Up", new Vector3(18.2f, 0.0f, 27.5f), new Vector3(18.2f, 3.00f, 34.5f), 3.4f, 16, matTileFloor, matTile);
            CreateBox("FloorSlab_Z2_Mezzanine", floors, new Vector3(18.8f, 2.90f, 43.25f), new Vector3(10.2f, 0.20f, 17.5f), matTileFloor, true);
            CreateBox("Wall_Mezz_UnderBase", walls, new Vector3(13.85f, 1.45f, 43.25f), new Vector3(0.28f, 2.90f, 17.5f), matTile, true);
            CreateBox("Wall_Mezz_Parapet", walls, new Vector3(13.85f, 3.55f, 43.25f), new Vector3(0.28f, 1.10f, 17.5f), matTile, true);
            AddStaircase(floors, "Stair_Mezz_Down", new Vector3(18.2f, 3.00f, 52.0f), new Vector3(18.2f, 0.0f, 59.0f), 3.4f, 16, matTileFloor, matTile);

            // Trace #3 (Idea #10) on Mezzanine balcony overlooking the sunlit curved column pool!
            SpawnTraceSet(props, "Trace3_PoolMezzanine", new Vector3(19.6f, 3.0f, 43.5f), 270f, includeDeadFlashlight: true, includeCoffeeMug: false);

            // Subtle flush ceiling diffuser panels in vaulted Zone 2
            foreach (float sx in new[] { -12f, 0f })
                CreateBox($"Skylight_Z2_{sx:F0}", ceilings, new Vector3(sx, CeilH - 0.02f, 41.0f), new Vector3(5.6f, 0.04f, 6.2f), matSkylight, false);

            // =================================================================
            // ZONE 3 — CURVED-VAULT FLOODED PORTAL LABYRINTH (Z = 58.0 .. 88.2!)
            // =================================================================
            CreateBox("FloorSlab_Z3Basin", floors, new Vector3(0f, -0.30f, 73.1f), new Vector3(48.4f, 0.20f, 30.6f), matTileFloor, true);
            var w3 = CreateBox("WaterPlane_Z3", waterRoot, new Vector3(0f, -0.05f, 73.1f), new Vector3(47.6f, 0.02f, 30.2f), matWater, false);
            w3.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            AddWaterSlowTrigger(waterRoot, "SlowZone_Z3", new Vector3(0f, 0.6f, 73.1f), new Vector3(47.2f, 1.8f, 29.6f));

            // Sweeping barrel-vault arches crowning Zone 3's central corridor & side chambers!
            PoolroomsMeshUtil.CreateVaultedCeilingSpan("VaultCeil_Z3_Center", ceilings, -8.2f, 8.2f, 57.6f, 88.4f, 5.45f, 6.90f, 18, true, matTile, PoolMeshDir);

            // Thick interlocking maze walls with tall recessed doorways (X dividers at -8, +8; Z dividers at 58, 68, 78, 88)
            AddThickPortalRowZ(walls, "Z3_Div_58", 58.0f, CeilH, matTile, new[] { -16.0f, 0.0f, 18.2f }, 3.4f, 4.4f);
            AddThickPortalRowZ(walls, "Z3_Div_68", 68.0f, CeilH, matTile, new[] { -16.0f, 0.0f, 16.0f }, 3.4f, 4.4f);
            AddThickPortalRowZ(walls, "Z3_Div_78", 78.0f, CeilH, matTile, new[] { 0.0f, 16.0f }, 3.4f, 4.4f);
            AddThickPortalRowZ(walls, "Z3_Div_88", 88.0f, CeilH, matTile, new[] { 0.0f }, 3.8f, 4.5f);
            AddThickPortalRowX(walls, "Z3_ColW", -8.0f, CeilH, matTile, 58.0f, 88.0f, new[] { 63.0f, 73.0f, 83.0f }, 3.4f, 4.4f);
            AddThickPortalRowX(walls, "Z3_ColE",  8.0f, CeilH, matTile, 58.0f, 88.0f, new[] { 63.0f, 73.0f }, 3.4f, 4.4f);
            // Smooth 36-seg rounded mosaic columns framing Zone 3's flooded central vista!
            foreach (var p in new[] { new Vector2(-5.4f, 63f), new Vector2(5.4f, 63f), new Vector2(-5.4f, 83f), new Vector2(5.4f, 83f) })
                PoolroomsMeshUtil.CreateSmoothColumn($"Wall_ColZ3_{p.x:F0}_{p.y:F0}", walls,
                    new Vector3(p.x, CeilH * 0.5f, p.y), 0.65f, CeilH + 0.1f, matTileCol, PoolMeshDir, 36);
            // Dark eerie end-wall blocking NE dead-end chamber (shadowed portal contrast & leak test wall!)
            CreateBox("Wall_Z3_ShadowBack", walls, new Vector3(16.0f, CeilH * 0.5f, 87.5f), new Vector3(15.6f, CeilH, 0.4f), matTunnelDark, true);
            CreateBox("Step_Z3_Exit", floors, new Vector3(0f, -0.15f, 87.8f), new Vector3(5.6f, 0.14f, 1.8f), matTileFloor, true);

            // Organic rounded dry island inside West-North maze chamber (houses Switch #2 flush on Wall_Pool_W!)
            var z3Island = PoolroomsMeshUtil.EvalClosedCatmullRom(new[] {
                new Vector2(-23.9f, 69.2f), new Vector2(-17.8f, 69.4f), new Vector2(-15.9f, 73.5f),
                new Vector2(-17.8f, 77.6f), new Vector2(-23.9f, 77.8f)
            }, 6);
            PoolroomsMeshUtil.CreateOrganicIsland("Island_Z3_Switch", floors, z3Island, 0.02f, -0.22f, matTileFloor, PoolMeshDir);

            // Coffered skylight shafts above Zone 3 chambers (matching Ref #3 bright-vs-dark portals!)
            foreach (var p in new[] { new Vector2(-16f, 63f), new Vector2(0f, 63f), new Vector2(0f, 73f), new Vector2(16f, 73f), new Vector2(0f, 83f) })
                CreateBox($"Skylight_Z3_{p.x:F0}_{p.y:F0}", ceilings, new Vector3(p.x, CeilH - 0.02f, p.y), new Vector3(4.6f, 0.04f, 4.6f), matSkylight, false);

            // 2 Switches (max 3!) strictly on solid perimeter Wall_Pool_W (X = -24, thick = 0.276 -> inner +X face = -23.862 -> mount = -23.802!)
            Color warmFill = ArtPalette.PoolFillCream;
            Color warmSunKey = ArtPalette.PoolSunKeyWarm;
            Color warmPool = ArtPalette.PoolSunKeyWarm;
            var allSwitches = new List<LightSwitch>();
            allSwitches.Add(BuildSwitchZone(zonesRoot, switchesRoot, "West Terrace",
                new Vector3(-23.802f, 1.25f, 41.0f), Vector3.right,
                new Vector3(-19.5f, CeilH - 0.30f, 41.0f), warmFill, 32.0f, 22.0f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh));
            allSwitches.Add(BuildSwitchZone(zonesRoot, switchesRoot, "Portal Chamber",
                new Vector3(-23.802f, 1.25f, 73.5f), Vector3.right,
                new Vector3(-19.5f, CeilH - 0.30f, 73.5f), warmFill, 32.0f, 22.0f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh));

            // OFFICIAL ACT 5 EXCEPTION (AGENTS.md Patch #1 & ACT5_RULES.md): EXACTLY 1 Directional Sun Light!
            // Shines low (11.5° elevation, -80° yaw) WNW through East clerestory + out-of-frame East Atrium Skylight (X=7.2..24.0)
            // clearing the Mezzanine parapet so ALL Zone 2 columns, foreground dry deck & curved NW wall wrap continuously in sunlight!
            var dirGo = new GameObject("Poolrooms_SunDir");
            dirGo.transform.SetParent(lights, false);
            dirGo.transform.rotation = Quaternion.Euler(11.5f, -80f, 0f);
            var sunDir = dirGo.AddComponent<Light>();
            sunDir.type = LightType.Directional;
            sunDir.color = warmSunKey;
            sunDir.intensity = 7.6f;
            sunDir.shadows = LightShadows.Soft;
            sunDir.shadowStrength = 0.82f;
            sunDir.shadowBias = 0.004f;
            sunDir.shadowNormalBias = 0.015f;
            sunDir.shadowNearPlane = 0.20f;
            if (dirCloudCookie != null) sunDir.cookie = dirCloudCookie;
            var sunData = dirGo.GetComponent<UniversalAdditionalLightData>() ?? dirGo.AddComponent<UniversalAdditionalLightData>();
            sunData.usePipelineSettings = false;
            sunData.lightCookieSize = new Vector2(24f, 14f);

            // Soft warm-ivory ambient & floor-to-ceiling bounce fill Spots following ACT5_RULES.md shadow budget:
            // High (1024px) = 6 total (2 switches + 3 key fills + 1 main bounce) <= 8 max!
            // Medium (512px) = 8 remaining wide fills. ZERO Low tier on wide >90° spots!
            AddSpot(lights, "Spot_Z1_W", new Vector3(-12f, Z1H - 0.25f, 11f), Quaternion.Euler(90f, 0f, 0f), warmPool, 72.0f, 28.0f, 162f, 102f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
            AddSpot(lights, "Spot_Z1_C", new Vector3(  0f, Z1H - 0.25f,  6f), Quaternion.Euler(90f, 0f, 0f), warmPool, 84.0f, 30.0f, 162f, 104f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
            AddSpot(lights, "Spot_Z1_E", new Vector3( 12f, Z1H - 0.25f, 11f), Quaternion.Euler(90f, 0f, 0f), warmPool, 72.0f, 28.0f, 162f, 102f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
            AddSpot(lights, "Bounce_Z1_Up", new Vector3(0f, 0.45f, 12f), Quaternion.Euler(-90f, 0f, 0f), ArtPalette.PoolBounceWarm, 58.0f, 26.0f, 154f, 96f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);

            AddSpot(lights, "Bounce_Z2_Up", new Vector3(-2.0f, 0.45f, 39.0f), Quaternion.Euler(-90f, 0f, 0f), ArtPalette.PoolBounceWarm, 46.0f, 28.0f, 156f, 98f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh);
            AddSpot(lights, "Spot_Z2_W", new Vector3(-10f, CeilH - 0.28f, 38f), Quaternion.Euler(90f, 0f, 0f), warmFill, 3.0f, 32.0f, 162f, 102f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh);
            AddSpot(lights, "Spot_Z2_C", new Vector3(  1f, CeilH - 0.28f, 40f), Quaternion.Euler(90f, 0f, 0f), warmFill, 4.0f, 34.0f, 162f, 104f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh);
            AddSpot(lights, "Spot_Z2_M", new Vector3( 18f, CeilH - 0.28f, 42f), Quaternion.Euler(90f, 0f, 0f), warmFill, 26.0f, 28.0f, 162f, 102f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);

            AddSpot(lights, "Spot_Z3_A", new Vector3(  0f, CeilH - 0.28f, 63f), Quaternion.Euler(90f, 0f, 0f), warmFill, 62.0f, 30.0f, 162f, 102f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
            AddSpot(lights, "Spot_Z3_B", new Vector3(  0f, CeilH - 0.28f, 75f), Quaternion.Euler(90f, 0f, 0f), warmFill, 62.0f, 30.0f, 162f, 102f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh);
            AddSpot(lights, "Spot_Z3_N", new Vector3(  0f, CeilH - 0.28f, 92f), Quaternion.Euler(90f, 0f, 0f), warmFill, 58.0f, 28.0f, 162f, 102f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
            AddSpot(lights, "Bounce_Z3_Up", new Vector3(0f, 0.45f, 73f), Quaternion.Euler(-90f, 0f, 0f), ArtPalette.PoolBounceWarm, 64.0f, 28.0f, 154f, 96f,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);

            // Soft volumetric warm dust light shafts streaming from the East clerestory + atrium skylight (matched to 11.5° sun ray!)
            AddLightShaftQuad(details, "SunShaft_Z2_A", new Vector3(11.0f, 2.8f, 33.0f), new Vector3(11.5f, -80f, 0f), new Vector2(10.0f, 22.0f), shaftMat);
            AddLightShaftQuad(details, "SunShaft_Z2_B", new Vector3(11.0f, 2.8f, 44.0f), new Vector3(11.5f, -80f, 0f), new Vector2(10.0f, 22.0f), shaftMat);

            // Real Planar Reflection camera covering ALL pool water at Y = -0.05m (crisp mirrored columns/walls/ladders!)
            var planar = waterRoot.gameObject.AddComponent<PoolroomsPlanarReflection>();
            planar.SetWaterRenderers(new[] { w1.GetComponent<Renderer>(), w2.GetComponent<Renderer>(), w3.GetComponent<Renderer>() });

            // Box-projected ReflectionProbe >= 512px inside cream-tiled room
            var rpGo = new GameObject("Poolrooms_ReflectionProbe");
            rpGo.transform.SetParent(root.transform, false);
            rpGo.transform.localPosition = new Vector3(-2.0f, 2.8f, 40.0f);
            var rp = rpGo.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            rp.resolution = 512;
            rp.boxProjection = true;
            rp.size = new Vector3(52f, 12f, 114f);
            rp.backgroundColor = ArtPalette.PoolAmbientSky;
            rp.clearFlags = ReflectionProbeClearFlags.SolidColor;
            rp.hdr = true;

            // Ambient echoing indoor pool water lapping (CC0 Freesound #817173!)
            AddFloorAmbienceAudio(root.transform, "Act5_PoolWaterLapAudio", "Assets/_Project/Audio/SFX/SFX_Act5_PoolWaterLap_817173.mp3", 0.26f);

            fir.SetReferences(allSwitches, new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn);
            var prefab = SavePrefab(root, $"{PrefabDir}/Floor_23_Poolrooms.prefab");

            var cfg = SaveConfig($"{CfgDir}/FloorConfig_Act5_F23.asset", "Act5_F23 (Poolrooms 3-Zone Maze B-∞)",
                "Warm cream ivory ceramic mosaic, low-angle warm side sunlight & planar-reflective teal water (Ref #1).",
                ArtPalette.PoolAmbientSky, ArtPalette.PoolAmbientEquator, ArtPalette.PoolAmbientGround);

            return SaveFloorDef($"{DefDir}/FloorDef_23_Floor23.asset", "floor_23", "B-∞", "Floor 23 · Poolrooms",
                "Three-zone pool labyrinth: retro natatorium, curved pillar pool with upper mezzanine stairs & flooded portal maze (2 switches, Trace #3, real relocating Elevator).", cfg, prefab,
                useHaze: true, hazeCol: ArtPalette.PoolHazeCream, hazeDens: 0.0022f,
                spawnPos: new Vector3(0f, 0.05f, -5.0f), spawnYaw: 0f, isSafe: false,
                useRelocatingElev: true, hasEntryAnchor: true,
                entryPos: new Vector3(0f, 0f, -13.50f), entryYaw: -90f,
                exitPos: new Vector3(0f, 0f, 99.50f), exitYaw: 90f,
                filterPreset: FloorPostFilterPreset.PoolroomsShinyBlue);
        }

        // =====================================================================
        // HELPERS
        // =====================================================================
        private static Vector3 BuildSuburbanHouse(Transform parent, string name, Vector3 pos, bool facingEast, bool walkIn, bool twoStory,
            Material siding, Material roof, Material trim, Material shutter, Material winMat, Material porchMat, Material woodMat)
        {
            var h = new GameObject(name).transform;
            h.SetParent(parent, false);
            h.localPosition = pos;
            h.localRotation = Quaternion.Euler(0f, facingEast ? 0f : 180f, 0f);
            // Local +X faces the street/maze! Footprint: 7.8m deep (X), 9.0m wide (Z)
            float wallH = twoStory ? 6.9f : 3.6f;

            if (walkIn)
            {
                // Hollow walk-in house with open front doorway facing +X!
                CreateBox("Floor", h, new Vector3(0f, 0.04f, 0f), new Vector3(7.8f, 0.08f, 9.0f), woodMat, true);
                CreateBox("Ceiling", h, new Vector3(0f, wallH + 0.08f, 0f), new Vector3(8.0f, 0.16f, 9.2f), trim, true);
                // Back wall (local X = -3.9, thick = 0.28 -> inner +X face = -3.76!)
                CreateBox("Wall_Back", h, new Vector3(-3.9f, wallH * 0.5f, 0f), new Vector3(0.28f, wallH, 9.0f), siding, true);
                CreateBox("Wall_S", h, new Vector3(0f, wallH * 0.5f, -4.5f), new Vector3(7.8f, wallH, 0.28f), siding, true);
                CreateBox("Wall_N", h, new Vector3(0f, wallH * 0.5f,  4.5f), new Vector3(7.8f, wallH, 0.28f), siding, true);

                // Front wall with open doorway (Z=-1.2..1.2, Y=0..2.5)
                CreateBox("Wall_FL", h, new Vector3(3.9f, wallH * 0.5f, -2.85f), new Vector3(0.28f, wallH, 3.3f), siding, true);
                CreateBox("Wall_FR", h, new Vector3(3.9f, wallH * 0.5f,  2.85f), new Vector3(0.28f, wallH, 3.3f), siding, true);
                if (!twoStory)
                {
                    CreateBox("Wall_FHeader", h, new Vector3(3.9f, 3.05f, 0f), new Vector3(0.28f, 1.1f, 2.46f), siding, true);
                }
                else
                {
                    // Header above ground door + upper balcony window opening looking straight at the Hedge Maze!
                    CreateBox("Wall_FHeader", h, new Vector3(3.9f, 3.45f, 0f), new Vector3(0.28f, 1.9f, 2.46f), siding, true);
                    CreateBox("Wall_FTop", h, new Vector3(3.9f, 6.50f, 0f), new Vector3(0.28f, 0.85f, 2.46f), siding, true);
                    // Upper mezzanine floor leaving open stairwell cutout along X ∈ [-2.7..-0.5], Z ∈ [-3.6..+2.8]!
                    CreateBox("FloorSlab_UpperRear", h, new Vector3(-3.3f, 3.52f, 0f), new Vector3(1.1f, 0.16f, 8.8f), woodMat, true);
                    CreateBox("FloorSlab_UpperFront", h, new Vector3(1.65f, 3.52f, 0f), new Vector3(4.3f, 0.16f, 8.8f), woodMat, true);
                    CreateBox("FloorSlab_UpperLandN", h, new Vector3(-1.6f, 3.52f, 3.6f), new Vector3(2.4f, 0.16f, 1.6f), woodMat, true);
                    // Smooth wooden interior stairs climbing Z=-3.5 -> Z=+2.8 (Y=0.08 -> 3.60)
                    AddStaircase(h, "Stair_Interior", new Vector3(-1.6f, 0.08f, -3.5f), new Vector3(-1.6f, 3.60f, 2.8f), 1.9f, 18, woodMat, trim);
                    // Interior upper railing guarding the stairwell
                    AddBalustrade(h, "UpperRail", new Vector3(-0.48f, 3.60f, -0.4f), 6.2f, alongZ: true, matTrim: trim);
                }

                // Porch deck, columns & pitched porch canopy
                CreateBox("Porch", h, new Vector3(4.7f, 0.04f, 0f), new Vector3(1.6f, 0.08f, 4.8f), porchMat, true);
                CreateBox("PorchPost_L", h, new Vector3(5.35f, 1.35f, -2.1f), new Vector3(0.18f, 2.7f, 0.18f), trim, true);
                CreateBox("PorchPost_R", h, new Vector3(5.35f, 1.35f,  2.1f), new Vector3(0.18f, 2.7f, 0.18f), trim, true);
                CreateBox("PorchRoof", h, new Vector3(4.7f, 2.78f, 0f), new Vector3(1.9f, 0.18f, 5.2f), roof, true);
            }
            else
            {
                // Solid exterior colonial house setpiece
                CreateBox("Body", h, new Vector3(0f, wallH * 0.5f, 0f), new Vector3(7.8f, wallH, 9.0f), siding, true);
                CreateBox("DoorDummy", h, new Vector3(3.94f, 1.15f, 0f), new Vector3(0.10f, 2.3f, 1.25f), shutter, false);
                CreateBox("DoorTrim", h, new Vector3(3.92f, 1.20f, 0f), new Vector3(0.08f, 2.45f, 1.48f), trim, false);
                CreateBox("Porch", h, new Vector3(4.7f, 0.04f, 0f), new Vector3(1.6f, 0.08f, 4.4f), porchMat, true);
                CreateBox("PorchRoof", h, new Vector3(4.7f, 2.78f, 0f), new Vector3(1.8f, 0.18f, 4.8f), roof, true);
                if (twoStory)
                {
                    AddWindowWithShutters(h, "Win2_L", new Vector3(3.98f, 5.05f, -2.65f), 1.15f, 1.45f, winMat, trim, shutter);
                    AddWindowWithShutters(h, "Win2_C", new Vector3(3.98f, 5.05f,  0.00f), 1.15f, 1.45f, winMat, trim, shutter);
                    AddWindowWithShutters(h, "Win2_R", new Vector3(3.98f, 5.05f,  2.65f), 1.15f, 1.45f, winMat, trim, shutter);
                }
            }

            // Ground-floor warm windows + crisp dark shutters facing the alley/maze
            AddWindowWithShutters(h, "Win1_L", new Vector3(3.98f, 1.85f, -2.65f), 1.15f, 1.35f, winMat, trim, shutter);
            AddWindowWithShutters(h, "Win1_R", new Vector3(3.98f, 1.85f,  2.65f), 1.15f, 1.35f, winMat, trim, shutter);
            // Classic pitched A-frame gable roof (lifted clear above ceiling slab so zero dark interior corner seam!)
            CreateBox("Roof_L", h, new Vector3(0f, wallH + 1.38f, -2.25f), new Vector3(8.5f, 0.24f, 5.4f), roof, true).transform.localRotation = Quaternion.Euler(-26f, 0f, 0f);
            CreateBox("Roof_R", h, new Vector3(0f, wallH + 1.38f,  2.25f), new Vector3(8.5f, 0.24f, 5.4f), roof, true).transform.localRotation = Quaternion.Euler( 26f, 0f, 0f);
            CreateBox("Chimney", h, new Vector3(-2.0f, wallH + 1.85f, -1.5f), new Vector3(0.95f, 2.6f, 0.95f), shutter, false);

            // Return world inner back-wall surface position for strict Patch #6 switch mounting!
            return h.TransformPoint(new Vector3(-3.76f, 0f, 0f));
        }

        private static void AddWindowWithShutters(Transform parent, string name, Vector3 pos, float w, float h, Material winMat, Material trim, Material shutter)
        {
            CreateBox($"{name}_Glass", parent, pos, new Vector3(0.06f, h, w), winMat, false);
            var sill = CreateBox($"{name}_Sill", parent, pos + new Vector3(0.03f, -h * 0.5f - 0.05f, 0f), new Vector3(0.14f, 0.09f, w + 0.16f), trim, false);
            sill.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            CreateBox($"{name}_ShutterL", parent, pos + new Vector3(0.02f, 0f, -w * 0.5f - 0.20f), new Vector3(0.05f, h, 0.34f), shutter, false);
            CreateBox($"{name}_ShutterR", parent, pos + new Vector3(0.02f, 0f,  w * 0.5f + 0.20f), new Vector3(0.05f, h, 0.34f), shutter, false);
        }

        private static void AddHedge(Transform parent, string name, float x1, float z1, float x2, float z2, float height, Material sideMat, Material topMat, bool isAlongZ)
        {
            float len = Mathf.Max(0.4f, isAlongZ ? Mathf.Abs(z2 - z1) : Mathf.Abs(x2 - x1));
            float thick = isAlongZ ? 0.72f : 0.74f;
            float cx = (x1 + x2) * 0.5f;
            float cz = (z1 + z2) * 0.5f;
            Vector3 sz = isAlongZ ? new Vector3(thick, height, len + 0.06f) : new Vector3(len + 0.06f, height, thick);
            CreateBox(name, parent, new Vector3(cx, height * 0.5f, cz), sz, sideMat, true);
            Vector3 topSz = isAlongZ ? new Vector3(thick + 0.06f, 0.14f, len + 0.08f) : new Vector3(len + 0.08f, 0.14f, thick + 0.06f);
            CreateBox($"{name}_Cap", parent, new Vector3(cx, height + 0.04f, cz), topSz, topMat, false);
        }

        private static void AddWalkSegment(Transform parent, string name, Vector3 pos, Vector3 size, float yaw, Material mat, Material curbMat)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            g.localRotation = Quaternion.Euler(0f, yaw, 0f);
            CreateBox("Deck", g, Vector3.zero, size, mat, true);
            if (curbMat != null)
            {
                CreateBox("Curb_L", g, new Vector3(-size.x * 0.5f - 0.10f, 0.02f, 0f), new Vector3(0.20f, size.y + 0.04f, size.z), curbMat, false);
                CreateBox("Curb_R", g, new Vector3( size.x * 0.5f + 0.10f, 0.02f, 0f), new Vector3(0.20f, size.y + 0.04f, size.z), curbMat, false);
            }
        }

        private static void AddLampPost(Transform parent, string name, Vector3 basePos, float height, Material poleMat, Material globeMat)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = basePos;
            AddCylinder("Pole", g, new Vector3(0f, height * 0.5f, 0f), 0.06f, height, poleMat, false);
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Globe";
            orb.transform.SetParent(g, false);
            orb.transform.localPosition = new Vector3(0f, height + 0.18f, 0f);
            orb.transform.localScale = Vector3.one * 0.36f;
            orb.GetComponent<Renderer>().sharedMaterial = globeMat;
            orb.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(orb.GetComponent<Collider>());
        }

        private static void AddBalustrade(Transform parent, string name, Vector3 midPos, float length, bool alongZ, Material matTrim, float slopedStartY = -1f, float slopedEndY = -1f)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            if (slopedStartY >= 0f && slopedEndY >= 0f)
            {
                float rise = slopedEndY - slopedStartY;
                float slopeLen = Mathf.Sqrt(length * length + rise * rise);
                float angle = Mathf.Atan2(-rise, length) * Mathf.Rad2Deg;
                g.localPosition = new Vector3(midPos.x, (slopedStartY + slopedEndY) * 0.5f + 0.95f, midPos.z);
                g.localRotation = Quaternion.Euler(angle, 0f, 0f);
                CreateBox("RailTop", g, Vector3.zero, new Vector3(0.14f, 0.10f, slopeLen), matTrim, true);
                CreateBox("RailBot", g, new Vector3(0f, -0.55f, 0f), new Vector3(0.10f, 0.08f, slopeLen), matTrim, false);
            }
            else
            {
                g.localPosition = midPos;
                Vector3 railSz = alongZ ? new Vector3(0.14f, 0.10f, length) : new Vector3(length, 0.10f, 0.14f);
                CreateBox("RailTop", g, new Vector3(0f, 0.95f, 0f), railSz, matTrim, true);
                int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.4f));
                for (int i = 0; i <= posts; i++)
                {
                    float d = Mathf.Lerp(-length * 0.48f, length * 0.48f, i / (float)posts);
                    Vector3 p = alongZ ? new Vector3(0f, 0.48f, d) : new Vector3(d, 0.48f, 0f);
                    CreateBox($"Post_{i}", g, p, new Vector3(0.10f, 0.96f, 0.10f), matTrim, false);
                }
            }
        }

        private static void AddStaircase(Transform parent, string name, Vector3 startBottomOrTop, Vector3 end, float width, int steps, Material treadMat, Material sideMat)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            Vector3 flat = new Vector3(end.x - startBottomOrTop.x, 0f, end.z - startBottomOrTop.z);
            float run = flat.magnitude;
            float rise = end.y - startBottomOrTop.y;
            float yLow = Mathf.Min(startBottomOrTop.y, end.y);
            float yHigh = Mathf.Max(startBottomOrTop.y, end.y);
            Vector3 dir = flat.normalized;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

            // Visual crisp steps (no jitter!)
            float stepRun = run / steps;
            float stepRise = (yHigh - yLow) / steps;
            for (int i = 0; i < steps; i++)
            {
                float t = (i + 0.5f) / steps;
                Vector3 wp = Vector3.Lerp(startBottomOrTop, end, t);
                float topY = startBottomOrTop.y + rise * ((i + 1) / (float)steps);
                float stepH = Mathf.Max(0.14f, topY - yLow);
                var s = CreateBox($"StairStep_{i:00}", g, new Vector3(wp.x, yLow + stepH * 0.5f, wp.z), new Vector3(width, stepH, stepRun + 0.04f), treadMat, false);
                s.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                s.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            }
            // Single invisible sloped collider so CharacterController walks smoothly up & down without bobbing!
            float diag = Mathf.Sqrt(run * run + rise * rise);
            float pitch = -Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            var ramp = new GameObject($"{name}_SmoothRamp");
            ramp.transform.SetParent(g, false);
            ramp.transform.localPosition = (startBottomOrTop + end) * 0.5f - new Vector3(0f, 0.06f, 0f);
            ramp.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            var col = ramp.AddComponent<BoxCollider>();
            col.size = new Vector3(width, 0.14f, diag + 0.35f);
        }

        private static GameObject AddCylinder(string name, Transform parent, Vector3 pos, float radius, float height, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = collider ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        private static void AddPoolLadder(Transform parent, string name, Vector3 edgePos, float yaw, Material steelMat)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = edgePos;
            g.localRotation = Quaternion.Euler(0f, yaw, 0f);

            // Use plaggy CC0 PoolLadder.obj (OpenGameArt #49893) with brushed stainless steel (ambientCG Metal011 CC0)
            var ladderSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/ThirdParty/Poolroom_CC0/Ladder/Pool Ladder/PoolLadder.obj");
            if (ladderSrc != null)
            {
                var inst = Object.Instantiate(ladderSrc, g);
                inst.name = "PoolLadder_CC0";
                // Measured exact PoolLadder.obj rear leg coordinates (P1 x=+2.15, P2 x=-6.08, rear bottom y=41.52, z=-32.51)!
                // Scaled so handrail rises +0.60m waist-high above coping (topY=+0.02m), front rungs dip cleanly into water!
                float s = 1.48f / 23.86f;
                inst.transform.localScale = Vector3.one * s;
                inst.transform.localPosition = new Vector3(1.965f * s, -41.52f * s + 0.02f, 29.30f * s);
                inst.transform.localRotation = Quaternion.identity;
                foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>())
                {
                    mr.sharedMaterial = steelMat;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;
                }
                foreach (var col in inst.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(col);
                // Brushed-steel escutcheon deck collars dead-center around BOTH stainless rear legs flush on coping topY (+0.02m)!
                AddCylinder("Collar_L", g, new Vector3(-0.255f, 0.026f, -0.199f), 0.052f, 0.024f, steelMat, false);
                AddCylinder("Collar_R", g, new Vector3( 0.255f, 0.026f, -0.199f), 0.052f, 0.024f, steelMat, false);
                return;
            }
            // Fallback simple tubular stainless steel handrails
            foreach (float rx in new[] { -0.34f, 0.34f })
            {
                AddCylinder($"PostIn_{rx:F1}", g, new Vector3(rx, 0.38f, -0.30f), 0.032f, 0.80f, steelMat, false);
                AddCylinder($"PostOut_{rx:F1}", g, new Vector3(rx, 0.25f,  0.34f), 0.032f, 1.05f, steelMat, false);
                var arch = AddCylinder($"Arch_{rx:F1}", g, new Vector3(rx, 0.78f, 0.02f), 0.032f, 0.68f, steelMat, false);
                arch.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        private static void AddWaterSlowTrigger(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var wadeGo = new GameObject(name);
            wadeGo.transform.SetParent(parent, false);
            wadeGo.transform.localPosition = pos;
            var wc = wadeGo.AddComponent<BoxCollider>();
            wc.isTrigger = true;
            wc.size = size;
            wadeGo.AddComponent<PoolWaterSlowZone>();
        }

        private static void AddPortalDivider(Transform parent, string name, float z, float doorH, float ceilH, Material mat, float[] openingsX, float openW, float openH)
        {
            float cursor = -24.0f;
            const float thick = 0.65f;
            int idx = 0;
            foreach (float ox in openingsX)
            {
                float leftEdge = ox - openW * 0.5f;
                if (leftEdge > cursor + 0.05f)
                {
                    float segW = leftEdge - cursor;
                    CreateBox($"{name}_S{idx++}", parent, new Vector3(cursor + segW * 0.5f, ceilH * 0.5f, z), new Vector3(segW + 0.04f, ceilH, thick), mat, true);
                }
                // Thick header above opening (+0.04m collinear overlap prevents hairline cracks!)
                float headH = ceilH - openH;
                CreateBox($"Header_{name}_{idx++}", parent, new Vector3(ox, openH + headH * 0.5f, z), new Vector3(openW + 0.04f, headH, thick - 0.004f), mat, true);
                cursor = ox + openW * 0.5f;
            }
            if (cursor < 23.95f)
            {
                float segW = 24.0f - cursor;
                CreateBox($"{name}_End", parent, new Vector3(cursor + segW * 0.5f, ceilH * 0.5f, z), new Vector3(segW + 0.04f, ceilH, thick), mat, true);
            }
        }

        private static void AddThickPortalRowZ(Transform parent, string name, float z, float ceilH, Material mat, float[] openingsX, float openW, float openH)
            => AddPortalDivider(parent, name, z, openH, ceilH, mat, openingsX, openW, openH);

        private static void AddThickPortalRowX(Transform parent, string name, float x, float ceilH, Material mat, float zStart, float zEnd, float[] openingsZ, float openW, float openH)
        {
            float cursor = zStart;
            const float thick = 0.646f;
            int idx = 0;
            foreach (float oz in openingsZ)
            {
                float sEdge = oz - openW * 0.5f;
                if (sEdge > cursor + 0.05f)
                {
                    float segL = sEdge - cursor;
                    CreateBox($"{name}_S{idx++}", parent, new Vector3(x, ceilH * 0.5f, cursor + segL * 0.5f), new Vector3(thick, ceilH, segL + 0.04f), mat, true);
                }
                float headH = ceilH - openH;
                CreateBox($"Header_{name}_{idx++}", parent, new Vector3(x, openH + headH * 0.5f, oz), new Vector3(thick - 0.004f, headH, openW + 0.04f), mat, true);
                cursor = oz + openW * 0.5f;
            }
            if (cursor < zEnd - 0.05f)
            {
                float segL = zEnd - cursor;
                CreateBox($"{name}_End", parent, new Vector3(x, ceilH * 0.5f, cursor + segL * 0.5f), new Vector3(thick, ceilH, segL + 0.04f), mat, true);
            }
        }

        /// <summary>
        /// Cuts an exact recessed doorway opening (X=-1.04..+1.04, Y=floorY..floorY+2.400m) for the
        /// REAL persistent Elevator (0 model changes!).
        /// Note (AGENTS.md Patch #2): Facade_L/R inner faces sit at +/-0.990m and outer edges at +/-1.130m.
        /// Flanking walls with AddWall's +0.010m overshoot (baseboard +0.012m) end at +/-1.030m / +/-1.028m,
        /// giving >= 38mm clearance from inner jambs (ZERO Z-fighting!) while overlapping 100mm behind
        /// Facade_L/R (ZERO vertical light cracks!) and hiding +/-1.77m open sliding doors completely!
        /// </summary>
        private static void AddElevatorPocketWall(Transform parent, string name, float xMin, float xMax, float z,
            float doorFloorY, float ceilH, Material wallMat, Material skirtMat, bool createEntryPlug)
        {
            const float doorHalfW = 1.04f;
            const float doorH = 2.400f;
            // Solid left/right wall segments covering full span past open door pockets (+/-1.77m)!
            AddWall(parent, $"{name}_L", xMin, z, -doorHalfW, z, ceilH, wallMat, skirtMat, false);
            AddWall(parent, $"{name}_R", doorHalfW, z, xMax, z, ceilH, wallMat, skirtMat, false);
            // Collinear header above doorway (+0.04m wider, -0.004m thinner -> zero cracks, zero Z-fighting!)
            float headBot = doorFloorY + doorH;
            float headH = Mathf.Max(0.20f, ceilH - headBot);
            CreateBox($"Header_Elevator_{name}", parent, new Vector3(0f, headBot + headH * 0.5f, z),
                new Vector3(doorHalfW * 2f + 0.04f, headH, 0.276f), wallMat, true);
            // Solid lower apron beneath elevated terrace doorway (e.g. Floor 21 Y=3.20m!)
            if (doorFloorY > 0.05f)
            {
                CreateBox($"Apron_Elevator_{name}", parent, new Vector3(0f, doorFloorY * 0.5f, z),
                    new Vector3(doorHalfW * 2f + 0.04f, doorFloorY, 0.276f), wallMat, true);
            }
            // Optional removable plug sealing South entry wall cleanly the instant the Elevator vanishes!
            if (createEntryPlug)
            {
                var plug = CreateBox("Wall_EntryPlug", parent, new Vector3(0f, doorFloorY + doorH * 0.5f, z),
                    new Vector3(doorHalfW * 2f + 0.04f, doorH, 0.276f), wallMat, true);
                plug.SetActive(true); // solid default until Elevator explicitly docks at EntryAnchor!
            }
        }

        private static LightSwitch BuildSwitchZone(Transform zonesRoot, Transform switchesRoot, string zoneName,
            Vector3 switchPos, Vector3 outwardNormal, Vector3 lightPos, Color lightCol, float intensity, float range,
            int shadowTier = -1)
        {
            if (shadowTier < 0) shadowTier = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            var zoneGo = new GameObject($"Zone_{zoneName}");
            zoneGo.transform.SetParent(zonesRoot, false);
            var lz = zoneGo.AddComponent<LightZone>();

            var l = AddSpot(zoneGo.transform, "ZoneSpot", lightPos, Quaternion.Euler(90f, 0f, 0f), lightCol, intensity, range, 160f, 96f, shadowTier);
            lz.Configure(zoneName, new List<Light> { l }, new List<Renderer>());

            // Exact Industrial Toggle Switch geometry (Patch #5 & #6 compliant!)
            var meshes = SwitchMeshGenerator.GenerateAll();
            var swGo = new GameObject($"Switch_{zoneName}");
            swGo.transform.SetParent(switchesRoot, false);
            swGo.transform.position = switchPos;
            swGo.transform.rotation = Quaternion.LookRotation(outwardNormal, Vector3.up);

            var col = swGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0f, -0.02f);
            col.size = new Vector3(0.32f, 0.42f, 0.22f);

            var vis = new GameObject("SwitchVisual").transform;
            vis.SetParent(swGo.transform, false);
            vis.localPosition = new Vector3(0f, 0f, -0.052f);
            vis.localScale = Vector3.one * 1.9f;
            AddMesh("Switch_Faceplate", vis, meshes.faceplate, _matSwPoly, Vector3.zero);
            AddMesh("Switch_RecessPocket", vis, meshes.recessPocket, _matSwRecess, Vector3.zero);
            AddMesh("Switch_Screw_Top", vis, meshes.screwHead, _matSwScrew, Vector3.zero);
            AddMesh("Switch_Screw_Slot", vis, meshes.screwSlot, _matSwRecess, Vector3.zero);
            var lever = AddMesh("Switch_Lever", vis, meshes.lever, _matSwPoly, new Vector3(0f, -0.008f, 0.0055f));
            var lens = AddMesh("Switch_IndicatorLens", lever.transform, meshes.indicatorLens, _matSwLens, Vector3.zero);

            var indGo = new GameObject("IndicatorSpot");
            indGo.transform.SetParent(swGo.transform, false);
            indGo.transform.localPosition = new Vector3(0f, 0f, 0.03f);
            indGo.transform.localRotation = Quaternion.identity;
            var ind = indGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(ind, ArtPalette.SwitchLedGreen, 1.35f, 1.6f, 120f, 55f,
                LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow, 0.005f, 0.015f, 0.12f);

            var sw = swGo.AddComponent<LightSwitch>();
            sw.Configure(lz, lever.transform, lens.GetComponent<Renderer>(), ind, _swAudio);
            return sw;
        }

        private static void SpawnTraceSet(Transform parent, string name, Vector3 pos, float yaw, bool includeDeadFlashlight, bool includeCoffeeMug)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            g.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var deskPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Props/Prop_OfficeDesk_OakWhite.prefab");
            var chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Props/Prop_OfficeChair.prefab");
            if (deskPrefab != null)
            {
                var d = (GameObject)PrefabUtility.InstantiatePrefab(deskPrefab, g);
                d.transform.localPosition = Vector3.zero;
            }
            if (chairPrefab != null)
            {
                var c = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab, g);
                c.transform.localPosition = new Vector3(0f, 0f, 0.72f);
                c.transform.localRotation = Quaternion.Euler(0f, 162f, 0f); // slightly pushed back as if someone just stood up!
            }
            // Folded previous-guard note (clean placeholder card)
            CreateBox("FoldedNote", g, new Vector3(-0.18f, 0.765f, 0.05f), new Vector3(0.24f, 0.012f, 0.30f), _matNotePaper, false).transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
            CreateBox("NoteInkLine", g, new Vector3(-0.18f, 0.772f, 0.05f), new Vector3(0.15f, 0.004f, 0.14f), _matNoteInk, false).transform.localRotation = Quaternion.Euler(0f, 14f, 0f);

            if (includeDeadFlashlight)
            {
                var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cyl.name = "DeadFlashlight";
                cyl.transform.SetParent(g, false);
                cyl.transform.localPosition = new Vector3(0.22f, 0.79f, 0.08f);
                cyl.transform.localRotation = Quaternion.Euler(90f, 28f, 0f);
                cyl.transform.localScale = new Vector3(0.065f, 0.14f, 0.065f);
                cyl.GetComponent<Renderer>().sharedMaterial = _matDeadFlash;
                Object.DestroyImmediate(cyl.GetComponent<Collider>());
            }
            if (includeCoffeeMug)
            {
                var mugFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Props_Tier3/Prop_CoffeeMug_V2.fbx");
                if (mugFbx != null)
                {
                    var m = (GameObject)PrefabUtility.InstantiatePrefab(mugFbx, g);
                    m.transform.localPosition = new Vector3(0.26f, 0.76f, -0.06f);
                }
            }
        }

        private static Light AddSpot(Transform parent, string name, Vector3 pos, Quaternion rot, Color col, float intensity, float range, float angle, float inner,
            int shadowTier = -1)
        {
            if (shadowTier < 0) shadowTier = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            var l = go.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(l, col, intensity, range, angle, inner,
                LightShadows.Soft, shadowTier, 0.005f, 0.015f, 0.12f);
            return l;
        }

        private static GameObject AddMesh(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static void AddWall(Transform parent, string name, float x1, float z1, float x2, float z2, float height, Material wallMat, Material skirtMat, bool isAlongZ)
        {
            float len = Mathf.Max(0.2f, isAlongZ ? Mathf.Abs(z2 - z1) : Mathf.Abs(x2 - x1));
            float thick = isAlongZ ? 0.276f : 0.28f;
            int segs = Mathf.Max(1, Mathf.CeilToInt(len / 5.5f));
            for (int s = 0; s < segs; s++)
            {
                float t0 = s / (float)segs;
                float t1 = (s + 1) / (float)segs;
                float segLen = len / segs;
                float scx = Mathf.Lerp(x1, x2, (t0 + t1) * 0.5f);
                float scz = Mathf.Lerp(z1, z2, (t0 + t1) * 0.5f);
                Vector3 segSize = isAlongZ ? new Vector3(thick, height, segLen + 0.02f) : new Vector3(segLen + 0.02f, height, thick);
                string sName = segs == 1 ? name : $"{name}_{s}";
                CreateBox(sName, parent, new Vector3(scx, height * 0.5f, scz), segSize, wallMat, true);
                Vector3 skirtSize = isAlongZ ? new Vector3(thick + 0.024f, 0.075f, segLen + 0.024f) : new Vector3(segLen + 0.024f, 0.075f, thick + 0.024f);
                CreateBox($"{sName}_Baseboard", parent, new Vector3(scx, 0.0375f, scz), skirtSize, skirtMat, false);
            }
        }

        private static void AddPillar(Transform parent, string name, float cx, float cz, float size, float height, Material wallMat, Material skirtMat)
        {
            CreateBox($"Wall_{name}", parent, new Vector3(cx, height * 0.5f, cz), new Vector3(size, height, size), wallMat, true);
            CreateBox($"Wall_{name}_Baseboard", parent, new Vector3(cx, 0.0375f, cz), new Vector3(size + 0.024f, 0.075f, size + 0.024f), skirtMat, false);
        }

        private static GameObject AddFluoroPanel(Transform parent, string name, Vector3 pos, Vector3 size, Material trimMat, Material fluoroMat)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            CreateBox("Frame", g, new Vector3(0f, 0.008f, 0f), new Vector3(size.x + 0.08f, 0.022f, size.z + 0.08f), trimMat, false);
            var lens = CreateBox("Lens", g, new Vector3(0f, -0.005f, 0f), size, fluoroMat, false);
            lens.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return lens;
        }

        private static Transform MakeChild(Transform parent, string path)
        {
            var cur = parent;
            foreach (string part in path.Split('/'))
            {
                var found = cur.Find(part);
                if (found == null)
                {
                    var go = new GameObject(part);
                    go.transform.SetParent(cur, false);
                    found = go.transform;
                }
                cur = found;
            }
            return cur;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = collider ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static FloorConfigSO SaveConfig(string path, string presetName, string desc, Color sky, Color eq, Color gnd)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(path);
            if (cfg == null) { cfg = ScriptableObject.CreateInstance<FloorConfigSO>(); AssetDatabase.CreateAsset(cfg, path); }
            cfg.presetName = presetName;
            cfg.description = desc;
            cfg.walkSpeed = 3.5f; cfg.sprintSpeed = 6.0f; cfg.crouchSpeed = 1.9f;
            cfg.standHeight = 1.8f; cfg.standCameraY = 1.62f;
            cfg.ambientLitSky = sky; cfg.ambientLitEquator = eq; cfg.ambientLitGround = gnd;
            cfg.ambientDarkSky = sky; cfg.ambientDarkEquator = eq; cfg.ambientDarkGround = gnd;
            cfg.moonlightIntensity = 0f; cfg.flashlightIntensity = 36f; cfg.flashlightRange = 22f; cfg.flashlightSpotAngle = 60f;
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static FloorDefinitionSO SaveFloorDef(string path, string id, string code, string title, string desc,
            FloorConfigSO cfg, GameObject prefab, bool useHaze, Color hazeCol, float hazeDens,
            Vector3 spawnPos, float spawnYaw, bool isSafe,
            bool useRelocatingElev, bool hasEntryAnchor, Vector3 entryPos, float entryYaw, Vector3 exitPos, float exitYaw,
            FloorPostFilterPreset filterPreset = FloorPostFilterPreset.None)
        {
            var def = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(path);
            if (def == null) { def = ScriptableObject.CreateInstance<FloorDefinitionSO>(); AssetDatabase.CreateAsset(def, path); }
            def.floorId = id; def.floorDisplayCode = code; def.floorTitle = title; def.description = desc;
            def.isSafeLobby = isSafe; def.enableFog = false; def.preserveDaylightOnEscape = true; def.useFloorFogMode = false;
            def.outdoorFogMood = OutdoorFogMood.None;
            def.useIndoorDistanceFog = useHaze; def.indoorFogColor = hazeCol; def.indoorFogDensity = hazeDens;
            def.postFilterPreset = filterPreset;
            def.hidePersistentElevator = false;
            def.useRelocatingElevator = useRelocatingElev;
            def.elevatorHasEntryAnchor = hasEntryAnchor;
            def.elevatorEntryWorldPos = entryPos;
            def.elevatorEntryWorldYaw = entryYaw;
            def.elevatorExitWorldPos = exitPos;
            def.elevatorExitWorldYaw = exitYaw;
            def.useWildcardQuestionPanel = true;
            def.floorConfig = cfg; def.layoutPrefab = prefab;
            def.panelButtonLabel = code; def.hiddenUntilUnlocked = true;
            def.overrideSpawnPoint = true; def.spawnWorldPosition = spawnPos; def.spawnYaw = spawnYaw;
            def.watcherMode = WatcherMode.None;
            EditorUtility.SetDirty(def);
            return def;
        }

        private static void WireIntoScene(params FloorDefinitionSO[] defs)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var glm = Object.FindFirstObjectByType<GameLoopManager>();
            if (glm == null) return;
            var so = new SerializedObject(glm);
            var seq = so.FindProperty("floorSequence");
            // Remove any stray null entries first
            for (int i = seq.arraySize - 1; i >= 0; i--)
                if (seq.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    seq.DeleteArrayElementAtIndex(i);
            foreach (var d in defs)
            {
                if (d == null) continue;
                bool found = false;
                for (int i = 0; i < seq.arraySize; i++)
                    if (seq.GetArrayElementAtIndex(i).objectReferenceValue == d) { found = true; break; }
                if (!found)
                {
                    int idx = seq.arraySize;
                    seq.InsertArrayElementAtIndex(idx);
                    seq.GetArrayElementAtIndex(idx).objectReferenceValue = d;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void AddFloorAmbienceAudio(Transform parent, string name, string clipAssetPath, float volume)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false; src.loop = true; src.spatialBlend = 0f; src.volume = volume;
            var binder = go.AddComponent<Act5FluorescentAudio>();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipAssetPath);
            var so = new SerializedObject(binder);
            so.FindProperty("volume").floatValue = volume;
            if (clip != null) so.FindProperty("customHumClip").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material GetLightShaftMat(string path)
        {
            Shader sh = Shader.Find("AllOfTheLights/PoolroomsLightShaft") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = sh;
            if (sh != null && sh.name == "AllOfTheLights/PoolroomsLightShaft")
            {
                mat.SetColor("_ShaftColor", ArtPalette.PoolSunKeyWarm);
                mat.SetFloat("_Intensity", 0.036f);
                mat.SetFloat("_FadePower", 2.1f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void AddLightShaftQuad(Transform parent, string name, Vector3 pos, Vector3 euler, Vector2 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler.x, euler.y, euler.z);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }

        private static Material GetPoolMosaicMat(string path, Color tileCol, Color groutCol, float tileSize, float smoothness,
            bool cylindrical, float colRadius, float causticsInt)
        {
            Shader sh = Shader.Find("AllOfTheLights/PoolroomsMosaicTile") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = sh;
            if (sh != null && sh.name == "AllOfTheLights/PoolroomsMosaicTile")
            {
                mat.SetColor("_TileColor", tileCol);
                mat.SetColor("_GroutColor", groutCol);
                mat.SetFloat("_TileSize", tileSize);
                mat.SetFloat("_GroutWidth", 0.048f);
                mat.SetFloat("_BevelWidth", 0.14f);
                mat.SetFloat("_TileVariation", 0.026f);
                mat.SetFloat("_GlossVariation", 0.095f);
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_ClearcoatStrength", 0.28f);
                mat.SetFloat("_BumpStrength", 0.95f);
                mat.SetFloat("_MicroBump", 0.06f);
                mat.SetFloat("_UseCylindrical", cylindrical ? 1.0f : 0.0f);
                mat.SetFloat("_ColumnRadius", colRadius);
                var caustTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/ThirdParty/Poolroom_CC0/Caustics/caust00.png");
                if (caustTex != null) mat.SetTexture("_CausticsTex", caustTex);
                mat.SetFloat("_CausticsIntensity", causticsInt);
                mat.SetColor("_CausticsColor", ArtPalette.PoolCausticsWarm);
                mat.SetFloat("_CausticsScale", 0.24f);
                mat.SetFloat("_CausticsSpeed", 0.055f);
                mat.SetFloat("_WaterLineY", -0.05f);
                mat.SetFloat("_CausticsBandHeight", 2.6f);
                mat.SetFloat("_UnderwaterCausticsInt", 0.24f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetPoolWaterMat(string path, Color shallowCol, Color deepCol, Color causticsCol,
            float causticsInt, float reflectStr, float specStr)
        {
            Shader sh = Shader.Find("AllOfTheLights/PoolroomsWater") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = sh;
            if (sh != null && sh.name == "AllOfTheLights/PoolroomsWater")
            {
                mat.SetColor("_ShallowColor", shallowCol);
                mat.SetColor("_DeepColor", deepCol);
                mat.SetFloat("_DepthFade", 0.58f);
                mat.SetFloat("_EdgeSoftness", 0.05f);
                mat.SetFloat("_RefractionStrength", 0.010f);
                var caustTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/ThirdParty/Poolroom_CC0/Caustics/caust00.png");
                if (caustTex != null) mat.SetTexture("_CausticsTex", caustTex);
                mat.SetColor("_CausticsColor", causticsCol);
                mat.SetFloat("_CausticsScale", 0.34f);
                mat.SetFloat("_CausticsIntensity", causticsInt);
                mat.SetFloat("_RippleScale", 3.4f);
                mat.SetFloat("_RippleSpeed", 0.06f);
                mat.SetFloat("_RippleStrength", 0.004f);
                mat.SetFloat("_PlanarDistort", 0.006f);
                mat.SetFloat("_FresnelPower", 2.7f);
                mat.SetFloat("_ReflectStrength", reflectStr);
                mat.SetColor("_SpecularColor", ArtPalette.PoolCausticsWarm);
                mat.SetFloat("_Shininess", 128f);
                mat.SetFloat("_SpecularStrength", specStr);
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetMat(string path, Shader shader, Color baseCol, string baseTex, string normTex, Vector2 tiling,
            float smoothness, float bumpScale, bool emission, Color emitCol, float metallic = 0f, bool transparent = false)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetColor("_BaseColor", baseCol);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.SetTexture("_BaseMap", !string.IsNullOrEmpty(baseTex) ? AssetDatabase.LoadAssetAtPath<Texture2D>(baseTex) : null);
            if (!string.IsNullOrEmpty(normTex))
            {
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normTex));
                mat.SetFloat("_BumpScale", bumpScale);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }
            if (emission) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", emitCol); }
            else { mat.DisableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", Color.black); }
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_AlphaClip", 0f);
                mat.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_SrcBlendAlpha", (int)BlendMode.One);
                mat.SetFloat("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.SetShaderPassEnabled("DepthOnly", false);
                mat.SetShaderPassEnabled("ShadowCaster", false);
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.One);
                mat.SetInt("_DstBlend", (int)BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = (int)RenderQueue.Geometry;
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.SetShaderPassEnabled("DepthOnly", true);
                mat.SetShaderPassEnabled("ShadowCaster", true);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}

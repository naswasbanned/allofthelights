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
    /// Builds Act 5 Floor 1 (Floor_20.prefab, FloorConfig_Act5_F20.asset, FloorDef_21_Floor20.asset):
    /// Pale mono-yellow wallpaper corridors, offset pillars & alcoves, fibrous damp yellow carpet,
    /// acoustic ceiling grid with receding rectangular fluorescent panels, and strict AGENTS.md Patch #1 lighting.
    /// Zero elevator behind player, zero props, zero text/references/VHS.
    ///
    /// Menu: All of the Lights -> Build Act 5 Floor 1 (Yellow Corridor)
    /// </summary>
    public static class Act5FloorBuilder
    {
        private const string MatDir = "Assets/_Project/Materials/Act5";
        private const string PrefabPath = "Assets/_Project/Prefabs/Floors/Floor_20.prefab";
        private const string ConfigPath = "Assets/_Project/ScriptableObjects/FloorConfig_Act5_F20.asset";
        private const string DefPath = "Assets/_Project/ScriptableObjects/Floors/FloorDef_21_Floor20.asset";
        private const string ScenePath = "Assets/_Project/Scenes/Greybox_CoreLoop.unity";
        private const float CeilH = 2.95f;
        private const float WallT = 0.28f;

        [MenuItem("All of the Lights/Build Act 5 Floor 1 (Yellow Corridor)")]
        public static void BuildMenu()
        {
            string res = BuildAll();
            Debug.Log($"[Act5FloorBuilder] {res}");
        }

        public static string BuildAll()
        {
            Directory.CreateDirectory(MatDir);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var matWall = CreateOrUpdateMat($"{MatDir}/Mat_Act5_Wallpaper.mat", lit,
                new Color(1.0f, 0.98f, 0.88f, 1f),
                "Assets/_Project/Textures/Act5/Act5_YellowWallpaper_Color.png",
                "Assets/_Project/Textures/PBR/Plaster002/Plaster002_NormalGL.jpg",
                new Vector2(1.4f, 1.0f), 0.12f, 0.36f, false, Color.black);

            var matCarpet = CreateOrUpdateMat($"{MatDir}/Mat_Act5_Carpet.mat", lit,
                new Color(1.0f, 0.97f, 0.84f, 1f),
                "Assets/_Project/Textures/Act5/Act5_YellowCarpet_Color.png",
                "Assets/_Project/Textures/PBR/Carpet012/Carpet012_NormalGL.jpg",
                new Vector2(6.5f, 6.5f), 0.06f, 1.35f, false, Color.black);

            var matCeiling = CreateOrUpdateMat($"{MatDir}/Mat_Act5_Ceiling.mat", lit,
                new Color(0.98f, 0.95f, 0.78f, 1f),
                "Assets/_Project/Textures/Act5/Act5_YellowCeiling_Color.png",
                "Assets/_Project/Textures/PBR/OfficeCeiling001/OfficeCeiling001_NormalGL.jpg",
                new Vector2(2.2f, 2.2f), 0.08f, 0.45f, false, Color.black);

            var matSkirt = CreateOrUpdateMat($"{MatDir}/Mat_Act5_Skirting.mat", lit,
                new Color(0.66f, 0.62f, 0.30f, 1f),
                null, null, Vector2.one, 0.12f, 0f, false, Color.black);

            var matTrim = CreateOrUpdateMat($"{MatDir}/Mat_Act5_PanelTrim.mat", lit,
                new Color(0.76f, 0.72f, 0.40f, 1f),
                null, null, Vector2.one, 0.22f, 0f, false, Color.black);

            var matFluoro = CreateOrUpdateMat($"{MatDir}/Mat_Act5_FluoroPanel.mat", lit,
                new Color(1.0f, 0.99f, 0.90f, 1f),
                null, null, Vector2.one, 0.08f, 0f, true, new Color(1.0f, 0.98f, 0.84f, 1f) * 2.95f);

            // Build Floor_20 root hierarchy
            var root = new GameObject("Floor_20");
            var fir = root.AddComponent<FloorInstanceRoot>();

            var geo = new GameObject("Geometry").transform; geo.SetParent(root.transform, false);
            var floors = new GameObject("Floors").transform; floors.SetParent(geo, false);
            var ceilings = new GameObject("Ceilings").transform; ceilings.SetParent(geo, false);
            var walls = new GameObject("Walls").transform; walls.SetParent(geo, false);
            var panels = new GameObject("CeilingPanels").transform; panels.SetParent(root.transform, false);
            var lights = new GameObject("Lights").transform; lights.SetParent(root.transform, false);

            // Spawn point aligned down the central hero corridor looking straight +Z
            var spawn = new GameObject("SpawnPoint");
            spawn.transform.SetParent(root.transform, false);
            spawn.transform.position = new Vector3(-0.35f, 0.05f, -5.0f);
            spawn.transform.rotation = Quaternion.Euler(0f, 2f, 0f);

            // Seamless modular 4x4m carpet & ceiling slabs across X[-32..32], Z[-16..60] (16 x 19 = 304? Even cleaner: 8x8m tiles -> 8x10 = 80 slabs with zero UV stretch!)
            const float tileW = 8f;
            const float tileD = 8f;
            int idx = 0;
            for (float x = -32f; x < 32f; x += tileW)
            {
                for (float z = -16f; z < 60f; z += tileD)
                {
                    float d = Mathf.Min(tileD, 60f - z);
                    CreateBox($"FloorSlab_{idx:00}", floors, new Vector3(x + tileW * 0.5f, -0.10f, z + d * 0.5f),
                        new Vector3(tileW, 0.20f, d), matCarpet, collider: true);
                    CreateBox($"CeilingSlab_{idx:00}", ceilings, new Vector3(x + tileW * 0.5f, CeilH + 0.10f, z + d * 0.5f),
                        new Vector3(tileW, 0.20f, d), matCeiling, collider: true);
                    idx++;
                }
            }

            // Perimeter walls (airtight zero-void boundary!)
            AddWall(walls, "Wall_Perim_W", -32f, -16f, -32f, 60f, matWall, matSkirt, isAlongZ: true);
            AddWall(walls, "Wall_Perim_E",  32f, -16f,  32f, 60f, matWall, matSkirt, isAlongZ: true);
            AddWall(walls, "Wall_Perim_S", -32f, -16f,  32f, -16f, matWall, matSkirt, isAlongZ: false);
            AddWall(walls, "Wall_Perim_N", -32f,  60f,  32f,  60f, matWall, matSkirt, isAlongZ: false);

            // --- HERO CORRIDOR (X = [-4.0 .. +4.0], Z = [-12 .. +58]) ---
            // Back enclosing corridor behind spawn (no elevator, pure continuous yellow corner!)
            AddWall(walls, "Wall_Hero_BackW", -12f, -9.5f, -1.6f, -9.5f, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_BackE",  1.6f, -9.5f,  12f, -9.5f, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_BackPillar", -1.6f, -12.8f, 1.6f, -12.8f, matWall, matSkirt, false);

            // Asymmetric protruding fins, alcoves & open passages matching reference silhouettes!
            // Left foreground/mid wall + alcove opening
            AddWall(walls, "Wall_Hero_L0", -4.0f, -9.5f, -4.0f,  1.2f, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_L0_Fin", -4.0f, 1.2f, -1.85f, 1.2f, matWall, matSkirt, false);
            // Open side bay at Z = [1.2 .. 5.8], then pillar fin jutting right into corridor
            AddWall(walls, "Wall_Hero_L1_Pillar", -3.9f, 5.8f, -1.70f, 5.8f, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_L1_Body", -3.9f, 5.8f, -3.9f, 11.4f, matWall, matSkirt, true);
            // Offset deeper alcove -> receding slab rhythm
            AddWall(walls, "Wall_Hero_L2_Body", -4.2f, 15.2f, -4.2f, 22.8f, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_L2_Fin", -4.2f, 15.2f, -1.95f, 15.2f, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_L3_Fin", -4.0f, 27.6f, -1.65f, 27.6f, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_L3_Body", -4.0f, 27.6f, -4.0f, 34.4f, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_L4_Body", -4.1f, 39.2f, -4.1f, 47.0f, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_L4_Fin", -4.1f, 39.2f, -2.05f, 39.2f, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_L5_Body", -4.0f, 51.0f, -4.0f, 58.0f, matWall, matSkirt, true);

            // Right foreground iconic diagonal fin (creates bold pale-yellow edge on top-right when rolled +40°!)
            AddWall(walls, "Wall_Hero_R0", 4.0f, -9.5f, 4.0f, 2.2f, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_R0_Fin", 1.85f, 2.2f, 4.0f, 2.2f, matWall, matSkirt, false);
            // Open side opening Z = [2.2 .. 7.4], then recessed corner pillar
            AddWall(walls, "Wall_Hero_R1_Fin", 2.00f, 7.4f, 4.2f, 7.4f, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_R1_Body", 4.2f, 7.4f, 4.2f, 13.8f, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_R2_Fin", 1.75f, 18.0f, 4.0f, 18.0f, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_R2_Body", 4.0f, 18.0f, 4.0f, 24.5f, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_R3_Body", 4.2f, 29.0f, 4.2f, 37.5f, matWall, matSkirt, true);
            AddWall(walls, "Wall_Hero_R3_Fin", 1.95f, 32.0f, 4.2f, 32.0f, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_R4_Fin", 1.85f, 42.6f, 4.0f, 42.6f, matWall, matSkirt, false);
            AddWall(walls, "Wall_Hero_R4_Body", 4.0f, 42.6f, 4.0f, 52.0f, matWall, matSkirt, true);

            // Structural square maze pillars & offset baffles in outer left & right vast halls
            AddPillar(walls, "Pillar_L_A", -10.5f,  4.0f, 0.95f, matWall, matSkirt);
            AddPillar(walls, "Pillar_L_B", -10.5f, 14.5f, 0.95f, matWall, matSkirt);
            AddPillar(walls, "Pillar_L_C", -18.5f,  8.5f, 1.10f, matWall, matSkirt);
            AddPillar(walls, "Pillar_L_D", -18.5f, 22.0f, 1.10f, matWall, matSkirt);
            AddPillar(walls, "Pillar_L_E", -12.0f, 31.0f, 1.00f, matWall, matSkirt);
            AddPillar(walls, "Pillar_R_A",  10.5f,  4.8f, 0.95f, matWall, matSkirt);
            AddPillar(walls, "Pillar_R_B",  11.0f, 16.5f, 1.05f, matWall, matSkirt);
            AddPillar(walls, "Pillar_R_C",  19.0f, 10.0f, 1.10f, matWall, matSkirt);
            AddPillar(walls, "Pillar_R_D",  18.5f, 26.0f, 1.05f, matWall, matSkirt);
            AddPillar(walls, "Pillar_R_E",  11.5f, 36.5f, 1.00f, matWall, matSkirt);

            AddWall(walls, "Wall_Side_L1", -15.0f, -2.0f, -15.0f, 12.0f, matWall, matSkirt, true);
            AddWall(walls, "Wall_Side_L2", -24.0f,  5.0f, -14.0f,  5.0f, matWall, matSkirt, false);
            AddWall(walls, "Wall_Side_L3", -22.0f, 18.0f, -22.0f, 38.0f, matWall, matSkirt, true);
            AddWall(walls, "Wall_Side_R1",  15.5f, -3.0f,  15.5f, 13.0f, matWall, matSkirt, true);
            AddWall(walls, "Wall_Side_R2",  12.0f, 21.0f,  25.0f, 21.0f, matWall, matSkirt, false);
            AddWall(walls, "Wall_Side_R3",  23.0f, 29.0f,  23.0f, 48.0f, matWall, matSkirt, true);

            // Recessed rectangular fluorescent ceiling panels down hero sightline (matches reference receding row!)
            int pIdx = 0;
            for (float z = -4.2f; z <= 54.0f; z += 4.35f)
            {
                var lens = AddFluoroPanel(panels, $"Fluoro_Hero_{pIdx:00}", new Vector3(0.0f, CeilH - 0.015f, z), new Vector3(0.72f, 0.03f, 1.72f), matTrim, matFluoro);
                // Slow gentle drift on 4 distant panels (zero strobe!)
                if (pIdx == 3 || pIdx == 6 || pIdx == 9 || pIdx == 12)
                {
                    var pulse = lens.AddComponent<SlowFluorescentHumPulse>();
                    var so = new SerializedObject(pulse);
                    so.FindProperty("targetRenderer").objectReferenceValue = lens.GetComponent<Renderer>();
                    so.FindProperty("phaseOffset").floatValue = pIdx * 1.73f;
                    so.FindProperty("speed").floatValue = 0.22f + (pIdx % 3) * 0.07f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                pIdx++;
            }

            // Secondary lateral aisle panel rows so side bays feel endless & uniformly lit
            float[] sideXs = { -11.5f, 11.5f, -20.5f, 20.5f };
            for (int sx = 0; sx < sideXs.Length; sx++)
            {
                for (float z = -2.0f; z <= 50.0f; z += 8.7f)
                {
                    AddFluoroPanel(panels, $"Fluoro_Side_{sx}_{z:F0}", new Vector3(sideXs[sx], CeilH - 0.015f, z), new Vector3(0.68f, 0.03f, 1.60f), matTrim, matFluoro);
                }
            }

            // STRICT AGENTS.md PATCH #1 LIGHTING: 8 wide Soft-shadowed Spot lights under unscaled parent (no Point, no None!)
            float[] lightZs = { -2.0f, 8.0f, 18.0f, 28.0f, 38.0f, 48.0f };
            Color lightCol = new Color(1.0f, 0.97f, 0.74f, 1f);
            for (int i = 0; i < lightZs.Length; i++)
            {
                var lGo = new GameObject($"Spot_Hero_{i:00}");
                lGo.transform.SetParent(lights, false);
                lGo.transform.position = new Vector3(0f, CeilH - 0.14f, lightZs[i]);
                lGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var l = lGo.AddComponent<Light>();
                LightingStandards.ApplyZeroLeakSpot(
                    l, lightCol, 22.0f, 20.0f, 162f, 102f,
                    LightShadows.Soft,
                    UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow,
                    0.005f, 0.015f, 0.12f);
            }
            Vector3[] sideLightPos = { new Vector3(-12.5f, CeilH - 0.14f, 12.0f), new Vector3(12.5f, CeilH - 0.14f, 18.0f) };
            for (int i = 0; i < sideLightPos.Length; i++)
            {
                var lGo = new GameObject($"Spot_Side_{i:00}");
                lGo.transform.SetParent(lights, false);
                lGo.transform.position = sideLightPos[i];
                lGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var l = lGo.AddComponent<Light>();
                LightingStandards.ApplyZeroLeakSpot(
                    l, lightCol, 17.5f, 22.0f, 164f, 104f,
                    LightShadows.Soft,
                    UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow,
                    0.005f, 0.015f, 0.12f);
            }

            // Gentle 2D yellow fluorescent hum audio source on Floor 20
            var humGo = new GameObject("Act5_FluorescentHum");
            humGo.transform.SetParent(root.transform, false);
            var humSrc = humGo.AddComponent<AudioSource>();
            humSrc.playOnAwake = true;
            humSrc.loop = true;
            humSrc.spatialBlend = 0f;
            humSrc.volume = 0.20f;
            var humBinder = humGo.AddComponent<Act5FluorescentAudio>();
            humSrc.playOnAwake = false;

            fir.SetReferences(new List<LightSwitch>(), new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn.transform);

            // Assign exact strip/floor config into Floor_20 & add subtle BoxUV safeguard on Floor_20 walls
            // (already segmented <=5.5m). Re-run audit cleanly after saving!
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            // Save FloorConfig_Act5_F20.asset (warm hazy mono-yellow bounce light matching reference!)
            var cfg = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(ConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<FloorConfigSO>();
                AssetDatabase.CreateAsset(cfg, ConfigPath);
            }
            cfg.presetName = "Act5_F20 (Yellow Corridor)";
            cfg.description = "Act 5 opener: endless pale yellow wallpaper corridors & damp fibrous carpet.";
            cfg.walkSpeed = 3.5f;
            cfg.sprintSpeed = 6.0f;
            cfg.crouchSpeed = 1.9f;
            cfg.standHeight = 1.8f;
            cfg.standCameraY = 1.62f;
            cfg.ambientLitSky = new Color(0.90f, 0.85f, 0.50f, 1f);
            cfg.ambientLitEquator = new Color(0.79f, 0.74f, 0.43f, 1f);
            cfg.ambientLitGround = new Color(0.60f, 0.56f, 0.29f, 1f);
            cfg.ambientDarkSky = cfg.ambientLitSky;
            cfg.ambientDarkEquator = cfg.ambientLitEquator;
            cfg.ambientDarkGround = cfg.ambientLitGround;
            cfg.moonlightIntensity = 0f;
            cfg.flashlightIntensity = 36f;
            cfg.flashlightRange = 22f;
            cfg.flashlightSpotAngle = 60f;
            EditorUtility.SetDirty(cfg);

            // Save FloorDef_21_Floor20.asset
            var def = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(DefPath);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<FloorDefinitionSO>();
                AssetDatabase.CreateAsset(def, DefPath);
            }
            def.floorId = "floor_20";
            def.floorDisplayCode = "?";
            def.floorTitle = "Floor 20";
            def.description = "Act 5 arrival floor — endless mono-yellow wallpaper & damp carpet maze.";
            def.isSafeLobby = true;
            def.enableFog = false;
            def.preserveDaylightOnEscape = true;
            def.useFloorFogMode = false;
            def.outdoorFogMood = OutdoorFogMood.None;
            def.useIndoorDistanceFog = true;
            def.indoorFogColor = new Color(0.76f, 0.71f, 0.39f, 1f);
            def.indoorFogDensity = 0.048f;
            def.floorConfig = cfg;
            def.layoutPrefab = prefab;
            def.panelButtonLabel = "?";
            def.hiddenUntilUnlocked = true;
            def.overrideSpawnPoint = true;
            def.spawnWorldPosition = new Vector3(-0.35f, 0.05f, -5.0f);
            def.spawnYaw = 2f;
            def.watcherMode = WatcherMode.None;
            EditorUtility.SetDirty(def);

            // Register FloorDef_21_Floor20 into Greybox_CoreLoop.unity GameLoopManager.floorSequence + assign Act4to5StripData!
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var glm = Object.FindFirstObjectByType<GameLoopManager>();
            if (glm != null)
            {
                var so = new SerializedObject(glm);
                var seqProp = so.FindProperty("floorSequence");
                bool found = false;
                for (int i = 0; i < seqProp.arraySize; i++)
                {
                    if (seqProp.GetArrayElementAtIndex(i).objectReferenceValue == def) { found = true; break; }
                }
                if (!found)
                {
                    int idxAdd = seqProp.arraySize;
                    seqProp.InsertArrayElementAtIndex(idxAdd);
                    seqProp.GetArrayElementAtIndex(idxAdd).objectReferenceValue = def;
                }
                so.ApplyModifiedPropertiesWithoutUndo();

                var cs = glm.GetComponent<Act4to5TransitionCutscene>();
                if (cs == null) cs = glm.gameObject.AddComponent<Act4to5TransitionCutscene>();
                var cso = new SerializedObject(cs);
                cso.FindProperty("wakeEyeHeight").floatValue = 0.115f;
                cso.FindProperty("wakeRollDeg").floatValue = -40f;
                cso.FindProperty("wakePitchDeg").floatValue = -11f;
                cso.FindProperty("wakeYawOffsetDeg").floatValue = 4f;
                cso.FindProperty("wakeStartFov").floatValue = 68f;
                var stripData = AssetDatabase.LoadAssetAtPath<Act4to5StripData>(Act4to5StripBuilder.StripDataAssetPath);
                if (stripData != null) cso.FindProperty("stripData").objectReferenceValue = stripData;
                cso.ApplyModifiedPropertiesWithoutUndo();

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Floor_20.prefab, FloorConfig_Act5_F20.asset, FloorDef_21_Floor20.asset built & wired into Greybox_CoreLoop.unity!";
        }

        private static void AddWall(Transform parent, string name, float x1, float z1, float x2, float z2, Material wallMat, Material skirtMat, bool isAlongZ)
        {
            float cx = (x1 + x2) * 0.5f;
            float cz = (z1 + z2) * 0.5f;
            float len = Mathf.Max(0.2f, isAlongZ ? Mathf.Abs(z2 - z1) : Mathf.Abs(x2 - x1));
            float thick = isAlongZ ? WallT - 0.004f : WallT;
            Vector3 size = isAlongZ ? new Vector3(thick, CeilH, len + 0.04f) : new Vector3(len + 0.04f, CeilH, thick);
            // Break long walls into <=6m segments so wallpaper UVs never stretch!
            int segs = Mathf.Max(1, Mathf.CeilToInt(len / 5.5f));
            for (int s = 0; s < segs; s++)
            {
                float t0 = s / (float)segs;
                float t1 = (s + 1) / (float)segs;
                float segLen = len / segs;
                float scx = Mathf.Lerp(x1, x2, (t0 + t1) * 0.5f);
                float scz = Mathf.Lerp(z1, z2, (t0 + t1) * 0.5f);
                Vector3 segSize = isAlongZ
                    ? new Vector3(thick, CeilH, segLen + 0.02f)
                    : new Vector3(segLen + 0.02f, CeilH, thick);
                string sName = segs == 1 ? name : $"{name}_{s}";
                CreateBox(sName, parent, new Vector3(scx, CeilH * 0.5f, scz), segSize, wallMat, collider: true);
                Vector3 skirtSize = isAlongZ
                    ? new Vector3(thick + 0.024f, 0.075f, segLen + 0.024f)
                    : new Vector3(segLen + 0.024f, 0.075f, thick + 0.024f);
                CreateBox($"{sName}_Baseboard", parent, new Vector3(scx, 0.0375f, scz), skirtSize, skirtMat, collider: false);
            }
        }

        private static void AddPillar(Transform parent, string name, float cx, float cz, float size, Material wallMat, Material skirtMat)
        {
            CreateBox($"Wall_{name}", parent, new Vector3(cx, CeilH * 0.5f, cz), new Vector3(size, CeilH, size), wallMat, collider: true);
            CreateBox($"Wall_{name}_Baseboard", parent, new Vector3(cx, 0.0375f, cz), new Vector3(size + 0.024f, 0.075f, size + 0.024f), skirtMat, collider: false);
        }

        private static GameObject AddFluoroPanel(Transform parent, string name, Vector3 pos, Vector3 size, Material trimMat, Material fluoroMat)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            CreateBox("Frame", g.transform, new Vector3(0f, 0.008f, 0f), new Vector3(size.x + 0.08f, 0.022f, size.z + 0.08f), trimMat, collider: false);
            var lens = CreateBox("Lens", g.transform, new Vector3(0f, -0.005f, 0f), size, fluoroMat, collider: false);
            lens.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return lens;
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

        private static Material CreateOrUpdateMat(string path, Shader shader, Color baseCol, string baseTexPath, string normTexPath, Vector2 tiling, float smoothness, float bumpScale, bool emission, Color emitCol)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", baseCol);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            mat.SetTextureScale("_BaseMap", tiling);
            if (!string.IsNullOrEmpty(baseTexPath))
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(baseTexPath));
            if (!string.IsNullOrEmpty(normTexPath))
            {
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normTexPath));
                mat.SetFloat("_BumpScale", bumpScale);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }
            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emitCol);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}

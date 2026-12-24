using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using U = AllOfTheLights.Editor.Act5RealmGeometryUtil;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Builds Act 5 Realms Part A:
    ///   - Floor 22 (1000) : The False 1,000-Switch Gallery (Option C + Idea #1 & #10)
    ///   - Floor 24 (???)  : Cave Playground · Memory Tunnel (Option C + Idea #10)
    /// Strictly obeys AGENTS.md Patches #1-#7 & Docs/ACT5_RULES.md.
    /// </summary>
    public static class Act5RealmsPartABuilder
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/Floors";
        private const string CfgDir = "Assets/_Project/ScriptableObjects";
        private const string DefDir = "Assets/_Project/ScriptableObjects/Floors";

        // =====================================================================
        // FLOOR 22 (1000) — THE FALSE 1,000-SWITCH GALLERY (Option C)
        // Linear 108m brutalist concrete switch canyon, 1,008 physical 3D wall switches,
        // giant 4.2m tilted toggle-switch monolith, ceiling-bolted upside-down chairs,
        // chalk trace near #17 ("ONLY 3 ARE REAL"), 3 warm-lit master switch alcoves,
        // and HUD counter displaying 1/1000 -> 2/1000 -> 3/3!
        // =====================================================================
        public static FloorDefinitionSO BuildFloor22SwitchCanyon()
        {
            U.EnsureSharedSwitchAssets();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var matConcrete = U.MakeMat($"{U.MatDir}/Mat_F22_Concrete.mat", lit, new Color(0.56f, 0.58f, 0.60f), 0.14f, 0f,
                "Assets/_Project/Textures/PBR/Concrete033/Concrete033_Color.jpg",
                "Assets/_Project/Textures/PBR/Concrete033/Concrete033_NormalGL.jpg", new Vector2(4f, 2f), 0.85f);
            var matFloor = U.MakeMat($"{U.MatDir}/Mat_F22_Floor.mat", lit, new Color(0.42f, 0.44f, 0.46f), 0.22f, 0.05f,
                "Assets/_Project/Textures/PBR/Concrete033/Concrete033_Color.jpg",
                "Assets/_Project/Textures/PBR/Concrete033/Concrete033_NormalGL.jpg", new Vector2(8f, 18f), 0.70f);
            var matSteel = U.MakeMat($"{U.MatDir}/Mat_F22_DarkSteel.mat", lit, new Color(0.22f, 0.25f, 0.28f), 0.48f, 0.78f);
            var matSwBank = U.MakeMat($"{U.MatDir}/Mat_F22_SwitchBankPolymer.mat", lit, ArtPalette.SwitchBodyWhite * 0.90f, 0.26f, 0f);
            var matAmberWarn = U.MakeEmissiveMat($"{U.MatDir}/Mat_F22_AmberHum.mat", lit, ArtPalette.ElevatorButtonAmber, ArtPalette.ElevatorButtonAmber * 1.9f);
            var matGreenGlow = U.MakeEmissiveMat($"{U.MatDir}/Mat_F22_GreenLedBar.mat", lit, ArtPalette.SwitchLedGreen, ArtPalette.SwitchLedGreen * 1.8f);
            var matDeadLed = U.MakeMat($"{U.MatDir}/Mat_F22_DeadLed.mat", lit, new Color(0.08f, 0.10f, 0.09f), 0.25f, 0f);
            var matNote = U.MakeMat($"{U.MatDir}/Mat_F22_Note.mat", lit, new Color(0.92f, 0.89f, 0.78f), 0.10f, 0f);
            var matDeadFlash = U.MakeMat($"{U.MatDir}/Mat_F22_DeadFlash.mat", lit, new Color(0.22f, 0.24f, 0.26f), 0.35f, 0.35f);

            // Procedural Chalk Note Mural near Switch #17 ("#0017 / ONLY 3 ARE REAL / FOLLOW THE WARM HUM")
            var texChalk = U.EnsureProceduralSignTexture("Tex_F22_ChalkNote.png", 512, 256, t =>
            {
                U.FillRect(t, 0, 0, 512, 256, new Color(0.14f, 0.15f, 0.16f, 1f));
                Color ch = new Color(0.94f, 0.92f, 0.84f, 1f);
                Color am = new Color(1.00f, 0.74f, 0.25f, 1f);
                U.DrawPixelText(t, "#0017 - STOP COUNTING", 26, 198, 3, am);
                U.DrawPixelText(t, "ONLY 3 ARE REAL", 54, 134, 4, ch);
                U.DrawPixelText(t, "FOLLOW THE WARM HUM", 34, 72, 3, ch);
                U.DrawLine(t, 360, 36, 465, 36, 5, am);
                U.DrawLine(t, 445, 50, 465, 36, 5, am);
                U.DrawLine(t, 445, 22, 465, 36, 5, am);
            });
            var matChalkMural = U.MakeEmissiveMat($"{U.MatDir}/Mat_F22_ChalkMural.mat", lit, Color.white, new Color(0.22f, 0.21f, 0.19f), texChalk);

            var root = new GameObject("Floor_22_SwitchCanyon");
            var fir = root.AddComponent<FloorInstanceRoot>();
            var floors = U.MakeChild(root.transform, "Geometry/Floors");
            var walls = U.MakeChild(root.transform, "Geometry/Walls");
            var ceilings = U.MakeChild(root.transform, "Geometry/Ceilings");
            var props = U.MakeChild(root.transform, "Props");
            var lights = U.MakeChild(root.transform, "Lights");
            var switchesRoot = U.MakeChild(root.transform, "LightSwitches");
            var zonesRoot = U.MakeChild(root.transform, "LightZones");

            // Entry Elevator at (0, 0, -1.50), yaw=-90 (opens +Z North at Z=0.0); Spawn at (0, 0.05, 2.5)
            // Exit Elevator at (0, 0, 109.50), yaw=+90 (opens -Z South at Z=108.0)
            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.position = new Vector3(0f, 0.05f, 2.5f);
            spawn.rotation = Quaternion.identity;

            const float CanyonH = 8.8f;
            const float HalfW = 5.4f; // 10.8m wide oppressive tall canyon!

            // Continuous watertight floor slab (Z=-0.5..108.5) & high ceiling slab (Y=8.8)
            U.CreateBox("FloorSlab_Canyon", floors, new Vector3(0f, -0.25f, 54f), new Vector3(HalfW * 2f + 1.0f, 0.50f, 110f), matFloor, true, true);
            U.CreateBox("CeilingSlab_Canyon", ceilings, new Vector3(0f, CanyonH + 0.25f, 54f), new Vector3(HalfW * 2f + 1.0f, 0.50f, 110f), matConcrete, true, true);

            // Outer East & West canyon walls (X = ±5.4, Z = 0..108)
            U.AddWallZ(walls, "Wall_Canyon_W", -HalfW, 0f, 108f, 0f, CanyonH, matConcrete);
            U.AddWallZ(walls, "Wall_Canyon_E",  HalfW, 0f, 108f, 0f, CanyonH, matConcrete);

            // Entry South pocket wall (Z=0.0, Wall_EntryPlug created!) & Exit North pocket wall (Z=108.0)
            U.AddElevatorPocketAlongZ(walls, "EntryS", -HalfW, HalfW, 0f, 0.0f, 0f, CanyonH, matConcrete, matSteel, props, createEntryPlug: true);
            U.AddElevatorPocketAlongZ(walls, "ExitN",  -HalfW, HalfW, 0f, 108.0f, 0f, CanyonH, matConcrete, matSteel, props, createEntryPlug: false);

            // Brutalist concrete overhead girder ribs every 9m + dark cable conduit trays along high walls
            for (int z = 9; z <= 99; z += 9)
            {
                U.CreateBox($"Beam_Ceil_{z}", ceilings, new Vector3(0f, CanyonH - 0.55f, z), new Vector3(HalfW * 2f, 1.10f, 0.65f), matConcrete, true, true);
                U.CreateBox($"Conduit_W_{z}", props, new Vector3(-HalfW + 0.28f, 6.2f, z), new Vector3(0.24f, 0.24f, 9.0f), matSteel, false, true);
                U.CreateBox($"Conduit_E_{z}", props, new Vector3( HalfW - 0.28f, 6.2f, z), new Vector3(0.24f, 0.24f, 9.0f), matSteel, false, true);
            }

            // 1,008 PHYSICAL 3D WALL SWITCHES lining BOTH walls floor-to-ceiling (21 bays x 48 switches = 1,008!)
            // Placed cleanly away from the 3 real Master Switch alcoves so ZERO overlap!
            Mesh bankMesh = U.GetOrCreateSwitchBankPanelMesh();
            int bankIdx = 0;
            void AddBank(Vector3 pos, float yaw, bool litGreen)
            {
                var go = new GameObject($"SwitchBank48_{bankIdx++:00}");
                go.transform.SetParent(props, false);
                go.transform.localPosition = pos;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = bankMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = matSwBank;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                // Subtle horizontal LED indicator bar strip across the bank (emissive only, 0 lights!)
                for (int row = 0; row < 3; row++)
                    U.CreateBox($"LedBar_{row}", go.transform, new Vector3(0f, 1.2f + row * 1.44f, 0.055f),
                        new Vector3(3.8f, 0.025f, 0.015f), litGreen ? matGreenGlow : matDeadLed, false, false);
            }
            for (int bz = 10; bz <= 98; bz += 8)
            {
                // Skip exact master switch wall spots (West at Z=22, East at Z=56, West at Z=90)
                if (Mathf.Abs(bz - 22) > 4) AddBank(new Vector3(-HalfW + 0.145f, 0f, bz),  90f, (bz % 16) == 2);
                if (Mathf.Abs(bz - 56) > 4) AddBank(new Vector3( HalfW - 0.145f, 0f, bz), -90f, (bz % 16) == 10);
                // Upper unreachable tier (Y=4.4m — switches climbing impossibly to the ceiling!)
                if (bz % 16 == 10)
                {
                    AddBank(new Vector3(-HalfW + 0.145f, 4.1f, bz),  90f, false);
                    AddBank(new Vector3( HalfW - 0.145f, 4.1f, bz), -90f, true);
                }
            }

            // UNCANNY SETPIECE #1 (Z=36): THE SWITCH PILLAR MONOLITH + CEILING-BOLTED UPSIDE-DOWN CHAIRS!
            U.CreateBox("Wall_SwitchMonolith_Center", walls, new Vector3(0f, 3.6f, 36f), new Vector3(2.2f, 7.2f, 2.2f), matConcrete, true, true);
            U.CreateBox("Monolith_AmberHalo", props, new Vector3(0f, 7.15f, 36f), new Vector3(2.34f, 0.14f, 2.34f), matAmberWarn, false, false);
            // 4 upside-down office chairs bolted to the 8.8m ceiling directly above the monolith staring down!
            foreach (var cp in new[] { new Vector2(-2.2f, 33f), new Vector2(2.2f, 33f), new Vector2(-2.2f, 39f), new Vector2(2.2f, 39f) })
                U.SpawnProp(props, "Prop_OfficeChair", $"UpsideDownChair_{cp.x:F0}_{cp.y:F0}", new Vector3(cp.x, CanyonH - 0.04f, cp.y), 0f, new Vector3(180f, cp.x * 22f, 0f));

            // UNCANNY SETPIECE #2 (Z=72): COLOSSAL 4.2m IMPOSSIBLE GIANT TOGGLE SWITCH HALF-SUNK INTO FLOOR!
            var giantSw = new GameObject("GiantImpossibleSwitch").transform;
            giantSw.SetParent(props, false);
            giantSw.localPosition = new Vector3(-0.6f, 1.35f, 72f);
            giantSw.localRotation = Quaternion.Euler(24f, -22f, 16f);
            U.CreateBox("GiantFaceplate", giantSw, Vector3.zero, new Vector3(2.4f, 3.8f, 0.42f), matSwBank, true, true);
            U.CreateBox("GiantRecess", giantSw, new Vector3(0f, 0f, -0.22f), new Vector3(0.76f, 1.45f, 0.14f), matSteel, false, true);
            var gLever = U.CreateBox("GiantLever", giantSw, new Vector3(0f, 0.12f, -0.58f), new Vector3(0.46f, 0.88f, 0.72f), matSwBank, true, true);
            gLever.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            U.CreateBox("GiantLedSlit", giantSw, new Vector3(0f, 0.65f, -0.25f), new Vector3(0.55f, 0.10f, 0.06f), matGreenGlow, false, false);
            U.CreateCylinder("GiantTopScrew", giantSw, new Vector3(0f, 1.35f, -0.22f), 0.14f, 0.08f, matSteel, false, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Tangled black conduit cables radiating out of the giant switch into the walls
            U.CreateCylinder("GiantCable_L", props, new Vector3(-3.0f, 0.35f, 71.5f), 0.12f, 5.2f, matSteel, false, true).transform.localRotation = Quaternion.Euler(0f, 0f, 78f);
            U.CreateCylinder("GiantCable_R", props, new Vector3( 2.4f, 0.55f, 73.0f), 0.10f, 6.0f, matSteel, false, true).transform.localRotation = Quaternion.Euler(14f, 0f, -82f);

            // GUARD'S CHALK TRACE NEAR SWITCH #17 (Z=18, East side — desk + mug + upright Quad chalk mural!)
            U.SpawnGuardTraceDesk(props, "Trace_F22_ChalkDesk", new Vector3(3.6f, 0f, 18.0f), -110f, matNote, matDeadFlash);
            var chalkBoard = GameObject.CreatePrimitive(PrimitiveType.Quad);
            chalkBoard.name = "ChalkMural_F22";
            chalkBoard.transform.SetParent(props, false);
            chalkBoard.transform.localPosition = new Vector3(HalfW - 0.16f, 2.05f, 18.0f);
            chalkBoard.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); // front (-Z) faces West (-X) into canyon!
            chalkBoard.transform.localScale = new Vector3(3.10f, 1.55f, 1f);
            chalkBoard.GetComponent<Renderer>().sharedMaterial = matChalkMural;
            chalkBoard.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(chalkBoard.GetComponent<Collider>());
            // Subtle amber chalk arrows on floor leading toward the 3 real warm-hum master alcoves
            U.CreateBox("FloorArrow_1", props, new Vector3(-2.6f, 0.008f, 22f), new Vector3(2.8f, 0.012f, 0.12f), matAmberWarn, false, false);
            U.CreateBox("FloorArrow_2", props, new Vector3( 2.6f, 0.008f, 56f), new Vector3(2.8f, 0.012f, 0.12f), matAmberWarn, false, false);
            U.CreateBox("FloorArrow_3", props, new Vector3(-2.6f, 0.008f, 90f), new Vector3(2.8f, 0.012f, 0.12f), matAmberWarn, false, false);

            // 3 REAL MASTER SWITCHES (Patch #6 EXACT: wallSurface = ±(HalfW - 0.138m) = ±5.262m!)
            int hi = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
            int md = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            var allSwitches = new List<LightSwitch>();
            var swSpec = new (string name, Vector3 wallSurf, Vector3 norm, Vector3 lightPos)[] {
                ("Master Bank #0017", new Vector3(-HalfW + 0.138f, 1.25f, 22f), Vector3.right, new Vector3(-3.2f, 5.8f, 22f)),
                ("Master Bank #0412", new Vector3( HalfW - 0.138f, 1.25f, 56f), Vector3.left,  new Vector3( 3.2f, 5.8f, 56f)),
                ("Master Bank #0889", new Vector3(-HalfW + 0.138f, 1.25f, 90f), Vector3.right, new Vector3(-3.2f, 5.8f, 90f)),
            };
            foreach (var s in swSpec)
            {
                // Distinct warm amber-framed concrete relay panel behind each true master switch!
                var frame = U.CreateBox($"RelayFrame_{s.name}", props, s.wallSurf + s.norm * 0.005f + new Vector3(0f, 0.25f, 0f),
                    new Vector3(0.02f, 1.45f, 1.15f), matAmberWarn, false, false);
                var fxList = new List<Renderer> { frame.GetComponent<Renderer>() };
                allSwitches.Add(U.BuildWallSwitchZone(zonesRoot, switchesRoot, s.name, s.wallSurf, s.norm, null, fxList,
                    s.lightPos, ArtPalette.Act4SunbeamWarm, 180f, 26f, hi, 128f, 64f));
            }

            // Atmospheric canyon key Spots (URP 1/d² calibrated for 8m ceiling -> rich concrete readability + deep shadows!)
            U.AddSpot(lights, "Canyon_EntrySpot",    new Vector3(0f, 7.6f,  10f), Quaternion.Euler(90f, 0f, 0f), ArtPalette.Act4LightColdSky, 175f, 30f, 150f, 84f, md);
            U.AddSpot(lights, "Canyon_MonolithSpot", new Vector3(0f, 8.1f,  36f), Quaternion.Euler(90f, 0f, 0f), ArtPalette.Act4SunbeamWarm,  230f, 32f, 144f, 80f, hi);
            U.AddSpot(lights, "Canyon_GiantSwSpot",  new Vector3(0f, 8.1f,  72f), Quaternion.Euler(90f, 0f, 0f), ArtPalette.Act4LightColdSky, 220f, 32f, 144f, 80f, hi);
            U.AddSpot(lights, "Canyon_ExitSpot",     new Vector3(0f, 7.2f, 102f), Quaternion.Euler(90f, 0f, 0f), ArtPalette.LightElevatorCabin, 165f, 26f, 146f, 80f, md);

            U.AddFloorAmbienceAudio(root.transform, "F22_SwitchHumAudio", "Assets/_Project/Audio/SFX/SFX_Act5_WarehouseVent_671456.mp3", 0.30f);

            fir.SetReferences(allSwitches, new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Floor_22_SwitchCanyon.prefab");
            Object.DestroyImmediate(root);

            var cfgPath = $"{CfgDir}/FloorConfig_Act5_F22.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(cfgPath) ?? ScriptableObject.CreateInstance<FloorConfigSO>();
            cfg.presetName = "Act5_F22 (The False 1,000-Switch Gallery)";
            cfg.description = "108m brutalist concrete switch canyon; HUD shows X/1000 until the 3 warm-hum master banks unlock the lift.";
            cfg.walkSpeed = 3.5f; cfg.sprintSpeed = 6.0f; cfg.crouchSpeed = 1.9f;
            cfg.standHeight = 1.8f; cfg.standCameraY = 1.62f;
            cfg.ambientLitSky = new Color(0.20f, 0.22f, 0.25f); cfg.ambientLitEquator = new Color(0.14f, 0.16f, 0.18f); cfg.ambientLitGround = new Color(0.08f, 0.09f, 0.10f);
            cfg.ambientDarkSky = new Color(0.07f, 0.08f, 0.10f); cfg.ambientDarkEquator = new Color(0.05f, 0.06f, 0.07f); cfg.ambientDarkGround = new Color(0.03f, 0.03f, 0.04f);
            cfg.moonlightIntensity = 0f; cfg.flashlightIntensity = 38f; cfg.flashlightRange = 24f; cfg.flashlightSpotAngle = 60f;
            if (!AssetDatabase.Contains(cfg)) AssetDatabase.CreateAsset(cfg, cfgPath);
            EditorUtility.SetDirty(cfg);

            var defPath = $"{DefDir}/FloorDef_23_Floor22.asset";
            var def = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(defPath) ?? ScriptableObject.CreateInstance<FloorDefinitionSO>();
            def.floorId = "floor_22"; def.floorDisplayCode = "1000"; def.floorTitle = "Floor 1000 · Switch Gallery";
            def.description = "1,000 switches line the canyon walls — only 3 real master banks unlock the lift.";
            def.isSafeLobby = false; def.enableFog = false; def.preserveDaylightOnEscape = true; def.useFloorFogMode = false;
            def.outdoorFogMood = OutdoorFogMood.None;
            def.useIndoorDistanceFog = true; def.indoorFogColor = new Color(0.12f, 0.14f, 0.16f, 1f); def.indoorFogDensity = 0.011f;
            def.postFilterPreset = FloorPostFilterPreset.BrutalistSwitchCanyon;
            def.hidePersistentElevator = false; def.useRelocatingElevator = true; def.elevatorHasEntryAnchor = true;
            def.elevatorEntryWorldPos = new Vector3(0f, 0f, -1.50f); def.elevatorEntryWorldYaw = -90f;
            def.elevatorExitWorldPos = new Vector3(0f, 0f, 109.50f); def.elevatorExitWorldYaw = 90f;
            def.useWildcardQuestionPanel = true; def.floorConfig = cfg; def.layoutPrefab = prefab;
            def.panelButtonLabel = "1000"; def.hiddenUntilUnlocked = true;
            def.overrideSpawnPoint = true; def.spawnWorldPosition = new Vector3(0f, 0.05f, 2.5f); def.spawnYaw = 0f;
            def.watcherMode = WatcherMode.None;
            def.fakeSwitchTotalOverride = 1000;
            if (!AssetDatabase.Contains(def)) AssetDatabase.CreateAsset(def, defPath);
            EditorUtility.SetDirty(def);
            return def;
        }

        // =====================================================================
        // FLOOR 24 (???) — CAVE PLAYGROUND · MEMORY TUNNEL (POLISHED)
        // Keeps the tight subterranean tunnels & crouch tubes untouched while transforming
        // the buried playground grotto into a rich, worn, rusted, lived-in uncanny space:
        // swings, slide, seesaw, sandbox, rubber tires, scattered balls & toys, chalk drawings,
        // deflated balloons, abandoned child shoes, weathered benches & bins, stalactites,
        // moss, wet reflective puddles, water seepage & dim work-lamp chiaroscuro.
        // =====================================================================
        public static FloorDefinitionSO BuildFloor24CavePlayground()
        {
            U.EnsureSharedSwitchAssets();
            U.ConfigurePolishTextureImporters();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            string rockDir = $"{U.PolishTexDir}/Rock030";
            string gndDir  = $"{U.PolishTexDir}/Ground054";
            string woodDir = $"{U.PolishTexDir}/Wood066";
            string rustDir = "Assets/_Project/Textures/PBR/Rust004";
            string mossDir = "Assets/_Project/ThirdParty/Tier2_Surfaces/AmbientCG/Moss001";

            // CC0 PBR materials with uniform texel density & GPU instancing
            var matBasalt = U.MakeMat($"{U.MatDir}/Mat_F24_BasaltRock.mat", lit, new Color(0.42f, 0.44f, 0.48f), 0.28f, 0.04f,
                $"{rockDir}/Rock030_1K-JPG_Color.jpg", $"{rockDir}/Rock030_1K-JPG_NormalGL.jpg", new Vector2(2.6f, 2.6f), 1.25f, $"{rockDir}/Rock030_1K-JPG_AmbientOcclusion.jpg");
            var matCaveFloor = U.MakeMat($"{U.MatDir}/Mat_F24_DampStone.mat", lit, new Color(0.36f, 0.38f, 0.42f), 0.42f, 0.05f,
                $"{rockDir}/Rock030_1K-JPG_Color.jpg", $"{rockDir}/Rock030_1K-JPG_NormalGL.jpg", Vector2.one, 0.95f, $"{rockDir}/Rock030_1K-JPG_AmbientOcclusion.jpg");
            var matRubberMulch = U.MakeMat($"{U.MatDir}/Mat_F24_RubberMulch.mat", lit, new Color(0.46f, 0.34f, 0.30f), 0.14f, 0f,
                $"{gndDir}/Ground054_1K-JPG_Color.jpg", $"{gndDir}/Ground054_1K-JPG_NormalGL.jpg", Vector2.one, 0.95f, $"{gndDir}/Ground054_1K-JPG_AmbientOcclusion.jpg");
            var matSandboxSand = U.MakeMat($"{U.MatDir}/Mat_F24_SandboxSand.mat", lit, new Color(0.76f, 0.68f, 0.54f), 0.10f, 0f,
                $"{gndDir}/Ground054_1K-JPG_Color.jpg", $"{gndDir}/Ground054_1K-JPG_NormalGL.jpg", Vector2.one, 0.75f, $"{gndDir}/Ground054_1K-JPG_AmbientOcclusion.jpg");
            var matAgedTimber = U.MakeMat($"{U.MatDir}/Mat_F24_AgedTimber.mat", lit, new Color(0.48f, 0.38f, 0.30f), 0.18f, 0f,
                $"{woodDir}/Wood066_1K-JPG_Color.jpg", $"{woodDir}/Wood066_1K-JPG_NormalGL.jpg", Vector2.one, 0.85f);
            var matRustedMetal = U.MakeMat($"{U.MatDir}/Mat_F24_RustedMetal.mat", lit, new Color(0.62f, 0.42f, 0.32f), 0.28f, 0.48f,
                $"{rustDir}/Rust004_Color.jpg", $"{rustDir}/Rust004_NormalGL.jpg", Vector2.one, 1.05f);
            var matCaveMoss = U.MakeMat($"{U.MatDir}/Mat_F24_CaveMoss.mat", lit, new Color(0.38f, 0.50f, 0.32f), 0.14f, 0f,
                $"{mossDir}/Moss001_1K-JPG_Color.jpg", $"{mossDir}/Moss001_1K-JPG_NormalGL.jpg", Vector2.one, 0.90f);

            // Faded, worn, sun-bleached playground plastics & weathered rubber
            var matPlasticRed    = U.MakeMat($"{U.MatDir}/Mat_F24_PlasticRed.mat", lit, new Color(0.64f, 0.21f, 0.19f), 0.34f, 0f);
            var matPlasticBlue   = U.MakeMat($"{U.MatDir}/Mat_F24_PlasticBlue.mat", lit, new Color(0.20f, 0.36f, 0.56f), 0.34f, 0f);
            var matPlasticYellow = U.MakeMat($"{U.MatDir}/Mat_F24_PlasticYellow.mat", lit, new Color(0.72f, 0.58f, 0.20f), 0.36f, 0f);
            var matPlasticGreen  = U.MakeMat($"{U.MatDir}/Mat_F24_PlasticGreen.mat", lit, new Color(0.28f, 0.48f, 0.34f), 0.32f, 0f);
            var matPlasticRing   = U.MakeMat($"{U.MatDir}/Mat_F24_PlasticTrim.mat", lit, new Color(0.76f, 0.74f, 0.66f), 0.30f, 0f);
            var matBleachedBall  = U.MakeMat($"{U.MatDir}/Mat_F24_BleachedBall.mat", lit, new Color(0.74f, 0.75f, 0.72f), 0.32f, 0f);
            var matRubberTire    = U.MakeMat($"{U.MatDir}/Mat_F24_RubberTire.mat", lit, new Color(0.14f, 0.15f, 0.16f), 0.22f, 0.04f,
                $"{rockDir}/Rock030_1K-JPG_Color.jpg", $"{rockDir}/Rock030_1K-JPG_NormalGL.jpg", new Vector2(3f, 2f), 0.65f);
            var matShoeLeather   = U.MakeMat($"{U.MatDir}/Mat_F24_ChildShoe.mat", lit, new Color(0.56f, 0.22f, 0.20f), 0.20f, 0f);
            var matShoeSole      = U.MakeMat($"{U.MatDir}/Mat_F24_ShoeSole.mat", lit, new Color(0.76f, 0.74f, 0.68f), 0.15f, 0f);
            var matBalloonRed    = U.MakeMat($"{U.MatDir}/Mat_F24_BalloonRed.mat", lit, new Color(0.68f, 0.18f, 0.20f), 0.42f, 0f);
            var matBalloonYel    = U.MakeMat($"{U.MatDir}/Mat_F24_BalloonYel.mat", lit, new Color(0.76f, 0.66f, 0.26f), 0.40f, 0f);
            var matSteelChain    = U.MakeMat($"{U.MatDir}/Mat_F24_SteelChain.mat", lit, new Color(0.42f, 0.36f, 0.32f), 0.42f, 0.68f,
                $"{rustDir}/Rust004_Color.jpg", $"{rustDir}/Rust004_NormalGL.jpg", new Vector2(1f, 4f), 0.80f);
            var matWorkLamp      = U.MakeEmissiveMat($"{U.MatDir}/Mat_F24_WorkLampGlow.mat", lit, new Color(1.0f, 0.92f, 0.68f), new Color(1.0f, 0.86f, 0.50f) * 2.4f);
            var matNote          = U.MakeMat($"{U.MatDir}/Mat_F24_Note.mat", lit, new Color(0.92f, 0.88f, 0.78f), 0.08f, 0f);
            var matDeadFlash     = U.MakeMat($"{U.MatDir}/Mat_F24_DeadFlash.mat", lit, new Color(0.22f, 0.24f, 0.26f), 0.35f, 0.35f);

            // Procedural Wet Puddle Material (applied onto organic curved puddle mesh — ZERO square borders!)
            var texPuddle = U.EnsureProceduralSignTexture("Tex_F24_WetPuddle.png", 256, 256, t =>
            {
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        float nx = (x - 128f) / 118f;
                        float ny = (y - 128f) / 118f;
                        float d = Mathf.Sqrt(nx * nx + ny * ny);
                        float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.55f, 1.0f, d)) * 0.72f;
                        t.SetPixel(x, y, new Color(0.05f, 0.07f, 0.09f, a));
                    }
            }, alphaTransparent: true);
            var matPuddle = U.MakeTransparentDecalMat($"{U.MatDir}/Mat_F24_WetPuddle.mat", lit, Color.white, texPuddle, 0.86f, 0.14f);

            // Procedural Water-Seepage / Damp Streak Decal for cavern walls (alpha-safe, zero square frame!)
            var texSeep = U.EnsureProceduralSignTexture("Tex_F24_WaterSeepage.png", 128, 256, t =>
            {
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 128; x++)
                    {
                        float fx = x / 128f;
                        float fy = y / 256f;
                        float s1 = Mathf.Exp(-Mathf.Pow((fx - 0.30f) * 9f, 2f));
                        float s2 = Mathf.Exp(-Mathf.Pow((fx - 0.54f) * 6.5f, 2f)) * 1.15f;
                        float s3 = Mathf.Exp(-Mathf.Pow((fx - 0.76f) * 10f, 2f)) * 0.8f;
                        float edgeY = Mathf.SmoothStep(0f, 0.18f, fy) * Mathf.SmoothStep(1f, 0.80f, fy);
                        float a = Mathf.Clamp01((s1 + s2 + s3) * edgeY * 0.48f);
                        t.SetPixel(x, y, new Color(0.05f, 0.07f, 0.09f, a));
                    }
            }, alphaTransparent: true);
            var matSeepage = U.MakeTransparentDecalMat($"{U.MatDir}/Mat_F24_WaterSeepage.mat", lit, Color.white, texSeep, 0.0f, 0.0f);

            // Procedural Chalk Hopscotch Decal (crooked faded pastel chalk on ground — true alpha transparency!)
            var texHopscotch = U.EnsureProceduralSignTexture("Tex_F24_ChalkHopscotch.png", 256, 512, t =>
            {
                U.FillRect(t, 0, 0, 256, 512, new Color(0f, 0f, 0f, 0f));
                Color chW = new Color(0.88f, 0.86f, 0.80f, 0.78f);
                Color chP = new Color(0.88f, 0.62f, 0.64f, 0.72f);
                Color chB = new Color(0.62f, 0.78f, 0.88f, 0.72f);
                void ChalkBox(int x0, int y0, int w, int h, string num, Color col)
                {
                    U.DrawLine(t, x0, y0, x0 + w, y0, 5, col);
                    U.DrawLine(t, x0, y0 + h, x0 + w, y0 + h, 5, col);
                    U.DrawLine(t, x0, y0, x0, y0 + h, 5, col);
                    U.DrawLine(t, x0 + w, y0, x0 + w, y0 + h, 5, col);
                    U.DrawPixelText(t, num, x0 + w / 2 - 8, y0 + h / 2 - 12, 3, col);
                }
                ChalkBox(92, 24, 72, 68, "1", chW);
                ChalkBox(92, 96, 72, 68, "2", chB);
                ChalkBox(52, 168, 72, 68, "3", chP);
                ChalkBox(132, 168, 72, 68, "4", chW);
                ChalkBox(92, 240, 72, 68, "5", chB);
                ChalkBox(52, 312, 72, 68, "6", chW);
                ChalkBox(132, 312, 72, 68, "7", chP);
                U.DrawCircle(t, 128, 434, 48, chW, false, 6);
                U.DrawPixelText(t, "8", 118, 420, 4, chP);
            }, alphaTransparent: true);
            var matHopscotch = U.MakeTransparentDecalMat($"{U.MatDir}/Mat_F24_ChalkHopscotch.mat", lit, Color.white, texHopscotch, 0.0f, 0f);

            // Procedural Creepy Child Chalk Drawing on Floor ("STILL HERE" + crooked eyes & stick figure)
            var texChalkFloor = U.EnsureProceduralSignTexture("Tex_F24_ChalkDrawing2.png", 512, 512, t =>
            {
                U.FillRect(t, 0, 0, 512, 512, new Color(0f, 0f, 0f, 0f));
                Color chW = new Color(0.86f, 0.84f, 0.78f, 0.78f);
                Color chY = new Color(0.88f, 0.80f, 0.50f, 0.74f);
                Color chR = new Color(0.82f, 0.44f, 0.42f, 0.76f);
                U.DrawCircle(t, 140, 320, 26, chW, false, 5);
                U.DrawLine(t, 140, 294, 140, 195, 5, chW);
                U.DrawLine(t, 140, 268, 92, 232, 5, chW);
                U.DrawLine(t, 140, 268, 224, 275, 5, chW);
                U.DrawLine(t, 140, 195, 108, 128, 5, chW);
                U.DrawLine(t, 140, 195, 172, 128, 5, chW);
                U.DrawLine(t, 280, 120, 420, 120, 6, chY);
                U.DrawLine(t, 280, 380, 420, 380, 6, chY);
                U.DrawLine(t, 280, 120, 280, 380, 6, chY);
                U.DrawLine(t, 420, 120, 420, 380, 6, chY);
                U.DrawCircle(t, 325, 290, 18, chR, false, 4);
                U.DrawCircle(t, 375, 286, 18, chR, false, 4);
                U.DrawPixelText(t, "STILL HERE", 110, 430, 4, chR);
            }, alphaTransparent: true);
            var matChalkFloor = U.MakeTransparentDecalMat($"{U.MatDir}/Mat_F24_ChalkDrawing2.mat", lit, Color.white, texChalkFloor, 0.0f, 0f);

            // Procedural Crayon Drawing of THE ELEVATOR WITH 6 STARING EYES (Trace #4!)
            var texCrayon = U.EnsureProceduralSignTexture("Tex_F24_CrayonElevatorEyes.png", 512, 512, t =>
            {
                U.FillRect(t, 0, 0, 512, 512, new Color(0.90f, 0.86f, 0.74f, 1f));
                Color dark = new Color(0.12f, 0.11f, 0.14f, 1f);
                Color red = new Color(0.76f, 0.15f, 0.13f, 1f);
                U.FillRect(t, 120, 90, 272, 340, new Color(0.66f, 0.68f, 0.70f, 1f));
                U.DrawLine(t, 120, 90, 392, 90, 8, dark);
                U.DrawLine(t, 120, 430, 392, 430, 8, dark);
                U.DrawLine(t, 120, 90, 120, 430, 8, dark);
                U.DrawLine(t, 392, 90, 392, 430, 8, dark);
                U.DrawLine(t, 256, 90, 256, 430, 6, dark);
                int[,] eyes = { {182,340},{326,332},{190,256},{320,248},{188,168},{324,174} };
                for (int i = 0; i < 6; i++)
                {
                    int ex = eyes[i, 0], ey = eyes[i, 1];
                    U.DrawCircle(t, ex, ey, 28, Color.white, true);
                    U.DrawCircle(t, ex, ey, 28, dark, false, 5);
                    U.DrawCircle(t, ex, ey, 11, dark, true);
                    U.DrawCircle(t, ex + 4, ey + 4, 3, red, true);
                }
                U.DrawPixelText(t, "IT NEVER LEFT", 96, 452, 4, red);
                U.DrawPixelText(t, "THE LOBBY", 148, 30, 4, dark);
            });
            var matCrayon = U.MakeEmissiveMat($"{U.MatDir}/Mat_F24_CrayonMural.mat", lit, Color.white, new Color(0.18f, 0.17f, 0.14f), texCrayon);

            var root = new GameObject("Floor_24_CavePlayground");
            var fir = root.AddComponent<FloorInstanceRoot>();
            var floors = U.MakeChild(root.transform, "Geometry/Floors");
            var walls = U.MakeChild(root.transform, "Geometry/Walls");
            var ceilings = U.MakeChild(root.transform, "Geometry/Ceilings");
            var props = U.MakeChild(root.transform, "Props");
            var lights = U.MakeChild(root.transform, "Lights");
            var switchesRoot = U.MakeChild(root.transform, "LightSwitches");
            var zonesRoot = U.MakeChild(root.transform, "LightZones");

            // Entry Elevator at (0, 0, -1.50), yaw=-90; Exit Elevator at (0, 0, 105.50), yaw=+90
            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.position = new Vector3(0f, 0.05f, 2.5f);
            spawn.rotation = Quaternion.identity;

            // Uniform-texel tiled cave floor slab + airtight outer shell
            U.CreateTiledBox("FloorSlab_CaveBase", floors, new Vector3(0f, -0.25f, 52f), new Vector3(28f, 0.50f, 106f), matCaveFloor, 0.30f, true, true);
            U.CreateTiledBox("CeilingSlab_CaveSeal", ceilings, new Vector3(0f, 10.6f, 52f), new Vector3(28f, 0.50f, 106f), matBasalt, 0.25f, true, true);
            U.AddTiledWallZ(walls, "Wall_CaveOuter_W", -13.8f, 0f, 104f, 0f, 10.6f, matBasalt, 0.25f);
            U.AddTiledWallZ(walls, "Wall_CaveOuter_E",  13.8f, 0f, 104f, 0f, 10.6f, matBasalt, 0.25f);

            // Entry & Exit Elevator pockets (Patch #2!)
            U.AddTiledElevatorPocketAlongZ(walls, "EntryS", -13.8f, 13.8f, 0f, 0.0f, 0f, 10.6f, matBasalt, matSteelChain, props, createEntryPlug: true, 0.28f);
            U.AddTiledElevatorPocketAlongZ(walls, "ExitN",  -13.8f, 13.8f, 0f, 104.0f, 0f, 10.6f, matBasalt, matSteelChain, props, createEntryPlug: false, 0.28f);

            // ZONE 1 (Z=0..22): Tight Entry Cavern — UNCHANGED layout, upgraded damp basalt + moss + puddles!
            U.CreateSculptedCavernTunnel("Cave_EntryHall", walls, new Vector3(0f, 0f, 0f), 0f, 22f, 5.2f, 5.8f, 8, matBasalt, seed: 11);
            U.AddTiledWallX(walls, "Wall_Bulkhead1_L", -13.8f, -1.25f, 22f, 0f, 10.6f, matBasalt, 0.28f);
            U.AddTiledWallX(walls, "Wall_Bulkhead1_R",  1.25f, 13.8f, 22f, 0f, 10.6f, matBasalt, 0.28f);
            U.CreateTiledBox("Header_Bulkhead1", walls, new Vector3(0f, 2.35f + 4.15f, 22f), new Vector3(2.8f, 8.3f, 0.45f), matBasalt, 0.28f, true, true);

            // ZONE 2 (Z=22..40): Tight Giant Red Ribbed Plastic Crawl Tube — UNCHANGED!
            U.CreateRibbedPlaygroundTube("RedMemoryTube", floors, new Vector3(0f, 0f, 21.8f), 0f, 18.4f, 1.22f, 7, matPlasticRed, matPlasticRing);
            U.AddTiledWallX(walls, "Wall_Bulkhead2_L", -13.8f, -1.25f, 40f, 0f, 10.6f, matBasalt, 0.28f);
            U.AddTiledWallX(walls, "Wall_Bulkhead2_R",  1.25f, 13.8f, 40f, 0f, 10.6f, matBasalt, 0.28f);
            U.CreateTiledBox("Header_Bulkhead2", walls, new Vector3(0f, 2.35f + 4.15f, 40f), new Vector3(2.8f, 8.3f, 0.45f), matBasalt, 0.28f, true, true);

            // ZONE 3 (Z=40..76): BURIED CAVERN PLAYGROUND — RICHLY DRESSED & LIVED-IN!
            U.CreateSculptedCavernTunnel("Cave_PlaygroundGrotto", walls, new Vector3(0f, 0f, 40f), 0f, 36f, 12.2f, 9.8f, 12, matBasalt, seed: 42);
            // Textured rubber mulch play pad (uniform texel density via CreateTiledBox!)
            U.CreateTiledBox("Pad_RubberMulch", props, new Vector3(0f, 0.015f, 58f), new Vector3(17.2f, 0.03f, 26.5f), matRubberMulch, 0.55f, false, false);
            // Worn timber curbing edging the rubber pad (slightly crooked/broken gaps for realism!)
            U.CreateTiledBox("PadCurb_S_L", props, new Vector3(-5.4f, 0.07f, 44.75f), new Vector3(6.2f, 0.14f, 0.22f), matAgedTimber, 0.7f, false, true);
            U.CreateTiledBox("PadCurb_S_R", props, new Vector3( 5.4f, 0.07f, 44.75f), new Vector3(6.2f, 0.14f, 0.22f), matAgedTimber, 0.7f, false, true);
            U.CreateTiledBox("PadCurb_N_L", props, new Vector3(-5.4f, 0.07f, 71.25f), new Vector3(6.2f, 0.14f, 0.22f), matAgedTimber, 0.7f, false, true);
            U.CreateTiledBox("PadCurb_N_R", props, new Vector3( 5.4f, 0.07f, 71.25f), new Vector3(6.2f, 0.14f, 0.22f), matAgedTimber, 0.7f, false, true);

            // --- CAVE GEOLOGY: 26 CRAGGY STALACTITES, 14 STALAGMITES, 18 MOSS PATCHES, 9 PUDDLES & SEEPAGE ---
            Mesh stalactiteMesh = U.GetOrCreateTaperedConeMesh("Mesh_F24_Stalactite", 0.05f, 0.42f, 2.8f, 10, true, 13);
            Mesh stalagmiteMesh = U.GetOrCreateTaperedConeMesh("Mesh_F24_Stalagmite", 0.52f, 0.07f, 2.1f, 10, true, 29);
            Mesh tireMesh       = U.GetOrCreateTorusMesh("Mesh_F24_RubberTire", 0.34f, 0.12f, 20, 10);

            void SpawnRockSpike(string n, Transform p, Mesh mesh, Vector3 pos, Vector3 scl, float yaw, Material mat, bool cast = true)
            {
                var g = new GameObject(n);
                g.transform.SetParent(p, false);
                g.transform.localPosition = pos;
                g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                g.transform.localScale = scl;
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = g.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = cast ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }

            // Hanging stalactite clusters across Entry & Playground vaulted ceiling
            var stalSpecs = new (Vector3 pos, Vector3 scl, float yaw)[] {
                // Entry cave ceiling
                (new Vector3(-2.6f, 4.7f,  7f), new Vector3(0.6f, 0.7f, 0.6f), 15f),
                (new Vector3( 2.9f, 4.6f, 12f), new Vector3(0.7f, 0.8f, 0.7f), 60f),
                (new Vector3(-2.1f, 4.9f, 17f), new Vector3(0.5f, 0.6f, 0.5f), 110f),
                // Playground grotto vaulted ceiling (clusters, varying lengths)
                (new Vector3(-7.8f, 8.1f, 44f), new Vector3(1.1f, 1.15f, 1.0f), 10f),
                (new Vector3(-6.4f, 8.6f, 45f), new Vector3(0.6f, 0.85f, 0.6f), 45f),
                (new Vector3(-3.2f, 9.0f, 47f), new Vector3(0.8f, 0.95f, 0.8f), 90f),
                (new Vector3( 3.4f, 8.9f, 45f), new Vector3(0.9f, 1.05f, 0.9f), 140f),
                (new Vector3( 6.9f, 8.2f, 48f), new Vector3(1.2f, 1.25f, 1.1f), 200f),
                (new Vector3( 8.2f, 7.6f, 51f), new Vector3(0.9f, 1.00f, 0.8f), 255f),
                (new Vector3(-8.6f, 7.4f, 52f), new Vector3(1.0f, 1.10f, 1.0f), 310f),
                (new Vector3(-4.2f, 8.9f, 54f), new Vector3(0.7f, 0.90f, 0.7f), 22f),
                (new Vector3( 0.8f, 9.2f, 52f), new Vector3(0.6f, 0.80f, 0.6f), 78f),
                (new Vector3( 2.2f, 9.1f, 56f), new Vector3(0.8f, 0.95f, 0.7f), 130f),
                (new Vector3(-5.8f, 8.4f, 60f), new Vector3(1.1f, 1.20f, 1.0f), 175f),
                (new Vector3(-7.4f, 7.9f, 62f), new Vector3(0.7f, 0.85f, 0.7f), 225f),
                (new Vector3( 7.6f, 7.8f, 62f), new Vector3(1.1f, 1.15f, 1.0f), 280f),
                (new Vector3( 4.4f, 8.8f, 65f), new Vector3(0.8f, 1.00f, 0.8f), 335f),
                (new Vector3(-2.6f, 9.0f, 66f), new Vector3(0.7f, 0.85f, 0.7f), 40f),
                (new Vector3(-8.2f, 7.7f, 69f), new Vector3(1.1f, 1.20f, 1.1f), 95f),
                (new Vector3( 6.2f, 8.2f, 72f), new Vector3(0.9f, 1.00f, 0.9f), 150f),
                (new Vector3(-3.8f, 8.6f, 73f), new Vector3(0.8f, 0.90f, 0.7f), 205f),
                (new Vector3( 1.2f, 9.0f, 69f), new Vector3(0.6f, 0.75f, 0.6f), 260f),
                // Exit sanctum ceiling
                (new Vector3(-3.2f, 5.2f, 93f), new Vector3(0.7f, 0.85f, 0.7f), 30f),
                (new Vector3( 3.4f, 5.1f, 96f), new Vector3(0.8f, 0.90f, 0.8f), 120f),
                (new Vector3(-2.4f, 5.4f, 100f), new Vector3(0.6f, 0.70f, 0.6f), 210f),
                (new Vector3( 2.8f, 5.3f, 91f), new Vector3(0.5f, 0.65f, 0.5f), 300f),
            };
            for (int i = 0; i < stalSpecs.Length; i++)
                SpawnRockSpike($"Stalactite_{i:00}", ceilings, stalactiteMesh, stalSpecs[i].pos, stalSpecs[i].scl, stalSpecs[i].yaw, matBasalt, true);

            // Floor stalagmites & mossy perimeter rock clusters (outside walking paths!)
            var stagSpecs = new (Vector3 pos, Vector3 scl, float yaw)[] {
                (new Vector3(-3.8f, 0.7f, 10f), new Vector3(0.9f, 0.7f, 0.9f), 25f),
                (new Vector3( 4.0f, 0.8f, 16f), new Vector3(1.0f, 0.8f, 0.9f), 140f),
                (new Vector3(-10.2f, 1.1f, 44f), new Vector3(1.5f, 1.2f, 1.4f), 40f),
                (new Vector3(-10.6f, 0.9f, 51f), new Vector3(1.3f, 0.9f, 1.2f), 110f),
                (new Vector3(-10.4f, 1.2f, 64f), new Vector3(1.4f, 1.3f, 1.3f), 195f),
                (new Vector3(-9.8f, 0.9f, 72f), new Vector3(1.2f, 0.9f, 1.1f), 270f),
                (new Vector3( 10.2f, 1.1f, 43f), new Vector3(1.4f, 1.1f, 1.3f), 15f),
                (new Vector3( 10.5f, 1.0f, 56f), new Vector3(1.3f, 1.0f, 1.2f), 85f),
                (new Vector3( 10.4f, 1.2f, 66f), new Vector3(1.5f, 1.2f, 1.4f), 175f),
                (new Vector3(  9.4f, 0.8f, 73f), new Vector3(1.2f, 0.8f, 1.1f), 245f),
                (new Vector3( -4.8f, 0.7f, 92f), new Vector3(1.0f, 0.7f, 0.9f), 60f),
                (new Vector3(  4.8f, 0.8f, 94f), new Vector3(1.0f, 0.8f, 1.0f), 190f),
                (new Vector3( -5.0f, 0.6f, 99f), new Vector3(0.9f, 0.6f, 0.9f), 310f),
                (new Vector3(  5.2f, 0.7f, 101f), new Vector3(0.9f, 0.7f, 0.9f), 120f),
            };
            for (int i = 0; i < stagSpecs.Length; i++)
                SpawnRockSpike($"Stalagmite_{i:00}", props, stalagmiteMesh, stagSpecs[i].pos, stagSpecs[i].scl, stagSpecs[i].yaw, matBasalt, true);

            // Damp Cave Moss Patches (flattened rock-hugging organic pads using Moss001)
            var mossSpots = new (Vector3 pos, Vector3 scl, float yaw)[] {
                (new Vector3(-3.4f, 0.04f,  9f), new Vector3(1.8f, 0.14f, 1.3f), 22f),
                (new Vector3( 3.6f, 0.04f, 15f), new Vector3(1.6f, 0.12f, 1.4f), 85f),
                (new Vector3(-9.2f, 0.05f, 43f), new Vector3(2.8f, 0.16f, 2.2f), 14f),
                (new Vector3( 8.8f, 0.05f, 43f), new Vector3(2.6f, 0.15f, 2.0f), 64f),
                (new Vector3(-9.4f, 0.05f, 54f), new Vector3(2.4f, 0.14f, 2.8f), 112f),
                (new Vector3( 9.2f, 0.05f, 52f), new Vector3(2.5f, 0.16f, 2.2f), 178f),
                (new Vector3(-8.8f, 0.05f, 65f), new Vector3(2.6f, 0.15f, 2.4f), 224f),
                (new Vector3( 9.0f, 0.05f, 64f), new Vector3(2.4f, 0.14f, 2.2f), 295f),
                (new Vector3(-6.8f, 0.05f, 73f), new Vector3(2.4f, 0.14f, 1.8f), 38f),
                (new Vector3( 6.8f, 0.05f, 73f), new Vector3(2.2f, 0.14f, 1.8f), 142f),
                (new Vector3(-2.6f, 0.05f, 41.6f), new Vector3(1.5f, 0.10f, 1.2f), 15f),
                (new Vector3( 2.8f, 0.05f, 41.8f), new Vector3(1.6f, 0.10f, 1.1f), 70f),
                (new Vector3(-3.8f, 0.05f, 92f), new Vector3(1.9f, 0.14f, 1.5f), 30f),
                (new Vector3( 4.2f, 0.05f, 95f), new Vector3(2.0f, 0.14f, 1.4f), 115f),
            };
            for (int i = 0; i < mossSpots.Length; i++)
            {
                var m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                m.name = $"CaveMoss_{i:00}";
                m.transform.SetParent(props, false);
                m.transform.localPosition = mossSpots[i].pos;
                m.transform.localRotation = Quaternion.Euler(0f, mossSpots[i].yaw, 0f);
                m.transform.localScale = mossSpots[i].scl;
                m.GetComponent<Renderer>().sharedMaterial = matCaveMoss;
                m.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Object.DestroyImmediate(m.GetComponent<Collider>());
            }

            // Glossy Reflective Water Puddles (organic curved disk meshes — ZERO square borders!)
            Mesh puddleMesh = U.GetOrCreateOrganicPuddleMesh("Mesh_F24_OrganicPuddle", 0.5f, 28, 7);
            var puddles = new (Vector3 pos, Vector2 sz, float yaw)[] {
                (new Vector3(-1.2f, 0.012f, 11.5f), new Vector2(2.6f, 1.9f), 25f),
                (new Vector3( 0.8f, 0.012f, 18.5f), new Vector2(2.2f, 1.6f), 110f),
                (new Vector3(-1.8f, 0.036f, 43.2f), new Vector2(2.6f, 2.0f), 42f),
                (new Vector3( 2.4f, 0.036f, 50.8f), new Vector2(2.9f, 2.1f), 155f),
                (new Vector3(-2.6f, 0.036f, 60.2f), new Vector2(2.7f, 1.9f), 78f),
                (new Vector3( 1.6f, 0.036f, 66.8f), new Vector2(2.3f, 1.8f), 215f),
                (new Vector3(-0.9f, 0.012f, 73.8f), new Vector2(2.6f, 1.9f), 12f),
                (new Vector3( 1.5f, 0.012f, 92.5f), new Vector2(2.4f, 1.7f), 64f),
                (new Vector3(-1.8f, 0.012f, 98.0f), new Vector2(2.2f, 1.6f), 135f),
            };
            for (int i = 0; i < puddles.Length; i++)
            {
                var p = new GameObject($"WaterPuddle_{i:00}");
                p.transform.SetParent(props, false);
                p.transform.localPosition = puddles[i].pos;
                p.transform.localRotation = Quaternion.Euler(0f, puddles[i].yaw, 0f);
                p.transform.localScale = new Vector3(puddles[i].sz.x, 1f, puddles[i].sz.y);
                p.AddComponent<MeshFilter>().sharedMesh = puddleMesh;
                var pmr = p.AddComponent<MeshRenderer>();
                pmr.sharedMaterial = matPuddle;
                pmr.shadowCastingMode = ShadowCastingMode.Off;
                pmr.receiveShadows = true;
            }

            // Vertical Water-Seepage Streaks down bulkheads & rock faces
            U.CreateDecalQuad("Seepage_Bulk2_L", props, new Vector3(-3.4f, 2.6f, 40.28f), Quaternion.Euler(0f, 180f, 0f), new Vector2(2.2f, 4.8f), matSeepage);
            U.CreateDecalQuad("Seepage_Bulk2_R", props, new Vector3( 3.8f, 2.8f, 40.28f), Quaternion.Euler(0f, 180f, 0f), new Vector2(2.4f, 5.2f), matSeepage);
            U.CreateDecalQuad("Seepage_Bulk3_L", props, new Vector3(-4.2f, 2.5f, 75.72f), Quaternion.identity, new Vector2(2.6f, 4.8f), matSeepage);
            U.CreateDecalQuad("Seepage_Bulk3_R", props, new Vector3( 4.6f, 2.6f, 75.72f), Quaternion.identity, new Vector2(2.2f, 5.0f), matSeepage);
            U.CreateDecalQuad("Seepage_Exit_L",  props, new Vector3(-3.2f, 2.4f, 103.72f), Quaternion.identity, new Vector2(2.2f, 4.6f), matSeepage);

            // --- CHALK DRAWINGS ON RUBBER PLAYGROUND PAD ---
            U.CreateDecalQuad("Chalk_Hopscotch", props, new Vector3(-0.35f, 0.036f, 48.6f), Quaternion.Euler(90f, -9f, 0f), new Vector2(1.45f, 3.10f), matHopscotch);
            U.CreateDecalQuad("Chalk_ChildMural", props, new Vector3( 0.90f, 0.036f, 62.4f), Quaternion.Euler(90f, 17f, 0f), new Vector2(2.35f, 2.35f), matChalkFloor);

            // --- SETPIECE A (West Z=52..59): UPGRADED WEATHERED SLIDE + BLEACHED BALL PIT + SPILLED BALLS ---
            var slideRoot = new GameObject("WeatheredRockSlide").transform;
            slideRoot.SetParent(props, false);
            slideRoot.localPosition = new Vector3(-6.8f, 3.55f, 52.0f);
            slideRoot.localRotation = Quaternion.Euler(36f, 32f, 0f);
            U.CreateTiledBox("SlideBed", slideRoot, Vector3.zero, new Vector3(1.52f, 0.16f, 9.2f), matPlasticYellow, 0.6f, true, true);
            U.CreateTiledBox("SlideWall_L", slideRoot, new Vector3(-0.74f, 0.24f, 0f), new Vector3(0.10f, 0.44f, 9.2f), matPlasticYellow, 0.6f, false, true);
            U.CreateTiledBox("SlideWall_R", slideRoot, new Vector3( 0.74f, 0.24f, 0f), new Vector3(0.10f, 0.44f, 9.2f), matPlasticYellow, 0.6f, false, true);
            U.CreateBox("SlideRail_L", slideRoot, new Vector3(-0.76f, 0.50f, 0f), new Vector3(0.06f, 0.06f, 9.2f), matRustedMetal, false, true);
            U.CreateBox("SlideRail_R", slideRoot, new Vector3( 0.76f, 0.50f, 0f), new Vector3(0.06f, 0.06f, 9.2f), matRustedMetal, false, true);
            // Rusted steel support legs anchoring the slide solidly to the ground (zero floating!)
            U.CreateCylinder("SlideLeg_1", props, new Vector3(-7.4f, 1.55f, 52.8f), 0.06f, 3.1f, matRustedMetal, false, true);
            U.CreateCylinder("SlideLeg_2", props, new Vector3(-6.0f, 1.55f, 51.9f), 0.06f, 3.1f, matRustedMetal, false, true);

            // Bleached Ball Pit with worn blue foam walls + 48 muted/bleached balls + 9 spilled balls outside
            U.CreateTiledBox("BallPitRim_N", props, new Vector3(-5.2f, 0.38f, 59.0f), new Vector3(4.4f, 0.76f, 0.28f), matPlasticBlue, 0.8f, true, true);
            U.CreateTiledBox("BallPitRim_S", props, new Vector3(-5.2f, 0.38f, 54.6f), new Vector3(4.4f, 0.76f, 0.28f), matPlasticBlue, 0.8f, true, true);
            U.CreateTiledBox("BallPitRim_W", props, new Vector3(-7.3f, 0.38f, 56.8f), new Vector3(0.28f, 0.76f, 4.4f), matPlasticBlue, 0.8f, true, true);
            U.CreateTiledBox("BallPitRim_E", props, new Vector3(-3.1f, 0.38f, 56.8f), new Vector3(0.28f, 0.76f, 4.4f), matPlasticBlue, 0.8f, true, true);
            Material[] ballMats = { matBleachedBall, matBleachedBall, matBleachedBall, matPlasticYellow, matPlasticRed, matPlasticBlue };
            for (int bx = 0; bx < 6; bx++)
                for (int bz = 0; bz < 6; bz++)
                {
                    var sph = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    sph.name = $"DeadBall_{bx}_{bz}";
                    sph.transform.SetParent(props, false);
                    sph.transform.localPosition = new Vector3(-6.8f + bx * 0.64f, 0.26f + ((bx + bz) % 2) * 0.14f, 55.1f + bz * 0.64f);
                    sph.transform.localScale = Vector3.one * 0.42f;
                    sph.GetComponent<Renderer>().sharedMaterial = ballMats[(bx * 5 + bz * 3) % ballMats.Length];
                    sph.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    Object.DestroyImmediate(sph.GetComponent<Collider>());
                }

            // --- SETPIECE B (East Z=52..57): RUSTED A-FRAME SWING SET FROZEN MID-SWING ---
            U.CreateCylinder("SwingBar_Top", props, new Vector3(6.6f, 6.2f, 54.5f), 0.09f, 5.8f, matRustedMetal, false, true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Grounded rusted A-frame support legs (anchored cleanly into ground at Y=0!)
            foreach (float lz in new[] { 51.8f, 57.2f })
            {
                var legA = U.CreateCylinder($"SwingLegA_{lz:F0}", props, new Vector3(5.6f, 3.1f, lz), 0.07f, 6.5f, matRustedMetal, true, true);
                legA.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
                var legB = U.CreateCylinder($"SwingLegB_{lz:F0}", props, new Vector3(7.6f, 3.1f, lz), 0.07f, 6.5f, matRustedMetal, true, true);
                legB.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            }
            for (int swi = 0; swi < 2; swi++)
            {
                float sz = 53.1f + swi * 2.8f;
                float tilt = (swi == 0) ? 18f : -13f;
                var swRoot = new GameObject($"FrozenSwing_{swi}").transform;
                swRoot.SetParent(props, false);
                swRoot.localPosition = new Vector3(6.6f, 6.2f, sz);
                swRoot.localRotation = Quaternion.Euler(0f, 0f, tilt);
                U.CreateCylinder("Chain_L", swRoot, new Vector3(0f, -2.65f, -0.40f), 0.028f, 5.3f, matSteelChain, false, true);
                U.CreateCylinder("Chain_R", swRoot, new Vector3(0f, -2.65f,  0.40f), 0.028f, 5.3f, matSteelChain, false, true);
                U.CreateBox("Seat", swRoot, new Vector3(0f, -5.30f, 0f), new Vector3(0.42f, 0.07f, 0.92f), swi == 0 ? matPlasticRed : matPlasticYellow, false, true);
            }

            // --- SETPIECE C (West-South Z=46.0): WEIRDLY TILTED RUSTED WOODEN SEESAW ---
            var seesaw = new GameObject("WeatheredSeesaw").transform;
            seesaw.SetParent(props, false);
            seesaw.localPosition = new Vector3(-4.6f, 0.03f, 46.2f);
            seesaw.localRotation = Quaternion.Euler(0f, 26f, 0f);
            U.CreateTiledBox("FulcrumBase", seesaw, new Vector3(0f, 0.32f, 0f), new Vector3(0.42f, 0.64f, 0.56f), matRustedMetal, 1.0f, true, true);
            U.CreateCylinder("PivotAxle", seesaw, new Vector3(0f, 0.60f, 0f), 0.06f, 0.72f, matRustedMetal, false, true).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var plank = new GameObject("SeesawPlank").transform;
            plank.SetParent(seesaw, false);
            plank.localPosition = new Vector3(0f, 0.64f, 0f);
            plank.localRotation = Quaternion.Euler(0f, 0f, -15f);
            U.CreateTiledBox("TimberBoard", plank, Vector3.zero, new Vector3(3.80f, 0.10f, 0.34f), matAgedTimber, 0.8f, true, true);
            U.CreateBox("SeatPad_L", plank, new Vector3(-1.55f, 0.07f, 0f), new Vector3(0.44f, 0.06f, 0.36f), matPlasticRed, false, true);
            U.CreateBox("SeatPad_R", plank, new Vector3( 1.55f, 0.07f, 0f), new Vector3(0.44f, 0.06f, 0.36f), matPlasticBlue, false, true);
            U.CreateCylinder("Handle_L", plank, new Vector3(-1.12f, 0.22f, 0f), 0.025f, 0.36f, matRustedMetal, false, true);
            U.CreateCylinder("Handle_R", plank, new Vector3( 1.12f, 0.22f, 0f), 0.025f, 0.36f, matRustedMetal, false, true);

            // --- SETPIECE D (East-South Z=46.5): TIMBER SANDBOX WITH HALF-BURIED TIRE, BUCKET & BLOCKS ---
            var sandbox = new GameObject("AbandonedSandbox").transform;
            sandbox.SetParent(props, false);
            sandbox.localPosition = new Vector3(4.9f, 0.03f, 46.6f);
            sandbox.localRotation = Quaternion.Euler(0f, -11f, 0f);
            U.CreateTiledBox("SandBed", sandbox, new Vector3(0f, 0.10f, 0f), new Vector3(3.5f, 0.20f, 3.1f), matSandboxSand, 0.9f, true, false);
            U.CreateTiledBox("Log_N", sandbox, new Vector3(0f, 0.18f,  1.60f), new Vector3(3.8f, 0.36f, 0.24f), matAgedTimber, 0.8f, true, true);
            U.CreateTiledBox("Log_S", sandbox, new Vector3(0f, 0.18f, -1.60f), new Vector3(3.8f, 0.36f, 0.24f), matAgedTimber, 0.8f, true, true);
            U.CreateTiledBox("Log_W", sandbox, new Vector3(-1.78f, 0.18f, 0f), new Vector3(0.24f, 0.36f, 3.1f), matAgedTimber, 0.8f, true, true);
            U.CreateTiledBox("Log_E", sandbox, new Vector3( 1.78f, 0.18f, 0f), new Vector3(0.24f, 0.36f, 3.1f), matAgedTimber, 0.8f, true, true);
            // Half-buried rubber tire tilted out of the sand
            var burTire = new GameObject("HalfBuriedTire");
            burTire.transform.SetParent(sandbox, false);
            burTire.transform.localPosition = new Vector3(0.65f, 0.22f, 0.35f);
            burTire.transform.localRotation = Quaternion.Euler(58f, 35f, 12f);
            burTire.AddComponent<MeshFilter>().sharedMesh = tireMesh;
            burTire.AddComponent<MeshRenderer>().sharedMaterial = matRubberTire;
            // Overturned plastic sand bucket + scattered toy blocks inside sandbox
            var bucket = U.CreateCylinder("SandBucket", sandbox, new Vector3(-0.75f, 0.30f, -0.45f), 0.14f, 0.28f, matPlasticRed, false, true);
            bucket.transform.localRotation = Quaternion.Euler(78f, 40f, 15f);
            U.CreateBox("ToySpade", sandbox, new Vector3(-0.35f, 0.23f, -0.78f), new Vector3(0.09f, 0.03f, 0.34f), matPlasticYellow, false, false).transform.localRotation = Quaternion.Euler(0f, 52f, 0f);
            U.CreateBox("SandBlock_1", sandbox, new Vector3(-0.20f, 0.26f, 0.55f), Vector3.one * 0.15f, matPlasticBlue, false, true).transform.localRotation = Quaternion.Euler(8f, 24f, 0f);
            U.CreateBox("SandBlock_2", sandbox, new Vector3(-0.02f, 0.26f, 0.42f), Vector3.one * 0.15f, matPlasticYellow, false, true).transform.localRotation = Quaternion.Euler(0f, -35f, 10f);
            U.CreateBox("SandBlock_3", sandbox, new Vector3(-0.14f, 0.40f, 0.48f), Vector3.one * 0.14f, matPlasticGreen, false, true).transform.localRotation = Quaternion.Euler(0f, 14f, 0f);

            // --- ORGANIC CLUSTERS OF TIRES, BALLS, TOYS, DEFLATED BALLOONS & CHILD SHOES (NO GRID!) ---
            void SpawnTire(string n, Vector3 pos, Vector3 euler, float scale = 1f)
            {
                var t = new GameObject(n);
                t.transform.SetParent(props, false);
                t.transform.localPosition = pos;
                t.transform.localRotation = Quaternion.Euler(euler);
                t.transform.localScale = Vector3.one * scale;
                t.AddComponent<MeshFilter>().sharedMesh = tireMesh;
                var mr = t.AddComponent<MeshRenderer>();
                mr.sharedMaterial = matRubberTire;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }
            // Stacked & leaning tire clusters (west & east off main path)
            SpawnTire("TireStack_W1", new Vector3(-5.8f, 0.15f, 62.6f), new Vector3(0f, 18f, 0f), 1.05f);
            SpawnTire("TireStack_W2", new Vector3(-5.7f, 0.39f, 62.5f), new Vector3(4f, 75f, -3f), 1.00f);
            SpawnTire("TireLean_W3",  new Vector3(-5.0f, 0.38f, 63.1f), new Vector3(68f, -38f, 0f), 1.02f);
            SpawnTire("TireFlat_E1",  new Vector3( 3.6f, 0.15f, 60.4f), new Vector3(0f, 44f, 0f), 0.96f);
            SpawnTire("TireFlat_S1",  new Vector3(-3.4f, 0.15f, 43.2f), new Vector3(0f, 12f, 0f), 0.92f);

            // Scattered weathered playground kickballs (organic non-grid spots, zero path obstruction!)
            var kickBalls = new (Vector3 pos, float dia, Material mat)[] {
                (new Vector3(-2.4f, 0.18f, 54.4f), 0.30f, matPlasticRed),
                (new Vector3(-2.6f, 0.17f, 58.6f), 0.28f, matBleachedBall),
                (new Vector3( 2.8f, 0.19f, 55.2f), 0.32f, matPlasticYellow),
                (new Vector3( 4.1f, 0.16f, 58.9f), 0.26f, matPlasticBlue),
                (new Vector3(-4.2f, 0.17f, 65.8f), 0.28f, matPlasticGreen),
                (new Vector3( 2.2f, 0.15f, 44.2f), 0.24f, matPlasticRed),
                (new Vector3(-1.9f, 0.16f, 69.2f), 0.26f, matPlasticYellow),
                (new Vector3( 3.2f, 0.17f, 64.5f), 0.28f, matBleachedBall),
            };
            for (int i = 0; i < kickBalls.Length; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                b.name = $"KickBall_{i:00}";
                b.transform.SetParent(props, false);
                b.transform.localPosition = kickBalls[i].pos;
                b.transform.localScale = Vector3.one * kickBalls[i].dia;
                b.GetComponent<Renderer>().sharedMaterial = kickBalls[i].mat;
                b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
                Object.DestroyImmediate(b.GetComponent<Collider>());
            }

            // Deflated Rubber Balloons lying flat on the pad/stone with curled string
            void SpawnDeflatedBalloon(string n, Vector3 pos, float yaw, Material mat)
            {
                var bg = new GameObject(n).transform;
                bg.SetParent(props, false);
                bg.localPosition = pos;
                bg.localRotation = Quaternion.Euler(0f, yaw, 0f);
                var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                body.name = "LatexBody";
                body.transform.SetParent(bg, false);
                body.transform.localPosition = new Vector3(0f, 0.018f, 0f);
                body.transform.localScale = new Vector3(0.24f, 0.035f, 0.32f);
                body.GetComponent<Renderer>().sharedMaterial = mat;
                body.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Object.DestroyImmediate(body.GetComponent<Collider>());
                U.CreateBox("String", bg, new Vector3(0.06f, 0.008f, 0.26f), new Vector3(0.012f, 0.008f, 0.36f), matBleachedBall, false, false).transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
            }
            SpawnDeflatedBalloon("DeflatedBalloon_1", new Vector3(-2.9f, 0.032f, 47.4f),  35f, matBalloonRed);
            SpawnDeflatedBalloon("DeflatedBalloon_2", new Vector3( 2.3f, 0.032f, 49.2f), 148f, matBalloonYel);
            SpawnDeflatedBalloon("DeflatedBalloon_3", new Vector3(-3.8f, 0.032f, 52.8f), -62f, matPlasticBlue);
            SpawnDeflatedBalloon("DeflatedBalloon_4", new Vector3( 4.4f, 0.032f, 56.4f),  82f, matBalloonRed);
            SpawnDeflatedBalloon("DeflatedBalloon_5", new Vector3(-1.7f, 0.032f, 64.2f), 210f, matBalloonYel);
            SpawnDeflatedBalloon("DeflatedBalloon_6", new Vector3( 2.9f, 0.032f, 70.6f), -25f, matBalloonRed);
            SpawnDeflatedBalloon("DeflatedBalloon_7", new Vector3(-1.4f, 0.010f, 94.2f),  55f, matBalloonYel);

            // Abandoned Child Shoes (tiny mismatched weathered sneakers facing awkward directions!)
            void SpawnChildShoe(string n, Vector3 pos, float yaw, Material upperMat)
            {
                var sh = new GameObject(n).transform;
                sh.SetParent(props, false);
                sh.localPosition = pos;
                sh.localRotation = Quaternion.Euler(0f, yaw, 0f);
                U.CreateBox("Sole", sh, new Vector3(0f, 0.018f, 0f), new Vector3(0.095f, 0.032f, 0.21f), matShoeSole, false, false);
                U.CreateBox("Upper", sh, new Vector3(0f, 0.062f, -0.02f), new Vector3(0.088f, 0.072f, 0.16f), upperMat, false, true);
                U.CreateBox("ToeCap", sh, new Vector3(0f, 0.046f, 0.078f), new Vector3(0.084f, 0.044f, 0.065f), matShoeSole, false, false);
            }
            // Pair left facing straight into the dark West rock wall (uncanny!)
            SpawnChildShoe("ChildShoe_PairL", new Vector3(-7.6f, 0.03f, 48.2f), -88f, matShoeLeather);
            SpawnChildShoe("ChildShoe_PairR", new Vector3(-7.6f, 0.03f, 48.46f), -94f, matShoeLeather);
            // Lone shoe near sandbox & lone shoe near Blue Crouch Tube entrance!
            SpawnChildShoe("ChildShoe_Single1", new Vector3( 3.1f, 0.03f, 48.8f), 142f, matPlasticBlue);
            SpawnChildShoe("ChildShoe_Single2", new Vector3(-1.35f, 0.01f, 74.4f), 18f, matShoeLeather);

            // Scattered Toy Blocks & Plastic Stacking Rings in small organic clusters
            var toyBlocks = new (Vector3 pos, float yaw, Material mat)[] {
                (new Vector3(-2.3f, 0.11f, 51.0f), 18f, matPlasticRed),
                (new Vector3(-2.5f, 0.11f, 51.25f), 64f, matPlasticYellow),
                (new Vector3(-2.2f, 0.11f, 51.45f), -22f, matPlasticGreen),
                (new Vector3( 2.6f, 0.11f, 62.2f), 42f, matPlasticBlue),
                (new Vector3( 2.85f, 0.11f, 62.0f), 110f, matPlasticRed),
                (new Vector3( 2.70f, 0.26f, 62.1f), 15f, matPlasticYellow),
                (new Vector3(-3.4f, 0.11f, 67.5f), 85f, matPlasticGreen),
                (new Vector3(-3.15f, 0.11f, 67.8f), -40f, matPlasticBlue),
            };
            for (int i = 0; i < toyBlocks.Length; i++)
                U.CreateBox($"ToyBlock_{i:00}", props, toyBlocks[i].pos, Vector3.one * 0.16f, toyBlocks[i].mat, false, true).transform.localRotation = Quaternion.Euler(0f, toyBlocks[i].yaw, 0f);

            // --- WEATHERED PARK BENCHES & RUSTED TRASH BINS (Existing Blender V2 FBXs!) ---
            U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_LoungeBench_V2.fbx", "ParkBench_W", new Vector3(-7.9f, 0.03f, 50.6f),  82f, 1.05f, matAgedTimber, true);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_LoungeBench_V2.fbx", "ParkBench_E", new Vector3( 7.6f, 0.03f, 60.4f), -102f, 1.05f, matAgedTimber, true);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_LoungeBench_V2.fbx", "ParkBench_N", new Vector3(-5.2f, 0.03f, 69.2f),  24f, 1.00f, matAgedTimber, true);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_TrashBin_V2.fbx", "TrashBin_W", new Vector3(-7.6f, 0.03f, 52.4f), 18f, 1.15f, matRustedMetal, true);
            // Tipped-over trash bin on East side (lived-in, slightly disturbing!)
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_TrashBin_V2.fbx", "TrashBin_Tipped", new Vector3( 6.8f, 0.24f, 62.6f), 0f, 1.15f, matRustedMetal, false, new Vector3(84f, 132f, 0f));
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_TrashBin_V2.fbx", "TrashBin_N", new Vector3(-3.4f, 0.03f, 70.0f), -42f, 1.15f, matRustedMetal, true);

            // Silent faceless mannequins perched watching the player!
            U.SpawnProp(props, "Prop_Mannequin_01_TripodArms", "CavernWatcher_1", new Vector3(-8.4f, 0.03f, 46.8f), 118f);
            U.SpawnProp(props, "Prop_Mannequin_02_HeadArmsPedestal", "CavernWatcher_2", new Vector3(8.1f, 0.03f, 64.5f), -128f);

            // TRACE #4 — YELLOW PLASTIC DOME HUT WITH CRAYON ELEVATOR-EYES MURAL
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "PlasticDomeHut_Trace4";
            dome.transform.SetParent(props, false);
            dome.transform.localPosition = new Vector3(5.6f, 0.2f, 68f);
            dome.transform.localScale = new Vector3(5.4f, 4.4f, 5.4f);
            dome.GetComponent<Renderer>().sharedMaterial = matPlasticYellow;
            dome.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            Object.DestroyImmediate(dome.GetComponent<Collider>());
            U.SpawnGuardTraceDesk(props, "Trace4_MemoryDesk", new Vector3(5.4f, 0.03f, 68.0f), -110f, matNote, matDeadFlash);
            U.CreateDecalQuad("CrayonMural_ElevatorEyes", props, new Vector3(2.0f, 1.75f, 75.55f), Quaternion.identity, new Vector2(1.85f, 1.85f), matCrayon);

            // ZONE 4 (Z=76..88): Tight Blue Plastic Crouch Tunnel — UNCHANGED!
            U.AddTiledWallX(walls, "Wall_Bulkhead3_L", -13.8f, -0.82f, 76f, 0f, 10.6f, matBasalt, 0.28f);
            U.AddTiledWallX(walls, "Wall_Bulkhead3_R",  0.82f, 13.8f, 76f, 0f, 10.6f, matBasalt, 0.28f);
            U.CreateTiledBox("Header_Bulkhead3", walls, new Vector3(0f, 1.62f + 4.49f, 76f), new Vector3(1.9f, 8.98f, 0.45f), matBasalt, 0.28f, true, true);
            U.CreateRibbedPlaygroundTube("BlueCrouchTube", floors, new Vector3(0f, 0f, 75.8f), 0f, 12.4f, 0.84f, 5, matPlasticBlue, matPlasticYellow);
            U.AddTiledWallX(walls, "Wall_Bulkhead4_L", -13.8f, -0.82f, 88f, 0f, 10.6f, matBasalt, 0.28f);
            U.AddTiledWallX(walls, "Wall_Bulkhead4_R",  0.82f, 13.8f, 88f, 0f, 10.6f, matBasalt, 0.28f);
            U.CreateTiledBox("Header_Bulkhead4", walls, new Vector3(0f, 1.62f + 4.49f, 88f), new Vector3(1.9f, 8.98f, 0.45f), matBasalt, 0.28f, true, true);

            // ZONE 5 (Z=88..104): Exit Sanctum + 1 Switch on Solid Pillar — UNCHANGED gameplay!
            U.CreateSculptedCavernTunnel("Cave_ExitChamber", walls, new Vector3(0f, 0f, 88f), 0f, 16f, 6.4f, 6.2f, 6, matBasalt, seed: 88);
            U.CreateTiledBox("Wall_CaveSwitchPillar", walls, new Vector3(3.34f, 1.60f, 99.5f), new Vector3(0.40f, 3.20f, 1.40f), matBasalt, 0.40f, true, true);
            U.SpawnProp(props, "Prop_Mannequin_03_ArmlessSquareBase", "ExitTunnelWatcher", new Vector3(-3.8f, 0.03f, 96.0f), 58f);

            int hi = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
            int md = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            var allSwitches = new List<LightSwitch>();
            var lampOrb = U.CreateCylinder("WorkLamp_ExitFixture", props, new Vector3(1.6f, 3.6f, 99.5f), 0.18f, 0.35f, matWorkLamp, false, false);
            allSwitches.Add(U.BuildWallSwitchZone(zonesRoot, switchesRoot, "Cavern Work Lamp",
                new Vector3(3.14f, 1.25f, 99.5f), Vector3.left, null, new List<Renderer> { lampOrb.GetComponent<Renderer>() },
                new Vector3(1.6f, 3.35f, 99.5f), new Color(1.0f, 0.88f, 0.62f), 115f, 22f, hi, 148f, 80f));

            // Dim moody work-lamps: ONLY 2 primary overhead work-lamps in the entire playground grotto!
            // Total shadowed lights = 7 (1 FEWER than BEFORE's 8 — zero new real-time lights!)
            void AddWorkLamp(string lName, Vector3 pos, float inten, float range, int tier)
            {
                U.CreateCylinder($"{lName}_Cord", props, new Vector3(pos.x, (pos.y + 9.2f) * 0.5f, pos.z), 0.025f, Mathf.Max(0.4f, 9.2f - pos.y), matSteelChain, false, false);
                U.CreateCylinder($"{lName}_Cage", props, pos + Vector3.up * 0.26f, 0.24f, 0.12f, matRustedMetal, false, false);
                U.CreateCylinder($"{lName}_Bulb", props, pos + Vector3.up * 0.18f, 0.15f, 0.24f, matWorkLamp, false, false);
                U.AddSpot(lights, lName, pos, Quaternion.Euler(90f, 0f, 0f), new Color(1.0f, 0.88f, 0.64f), inten, range, 156f, 88f, tier);
            }
            AddWorkLamp("CaveLamp_Entry",     new Vector3(0f, 4.4f, 13f),   120f, 26f, md);
            AddWorkLamp("CaveLamp_RedTube",   new Vector3(0f, 2.0f, 31f),    40f, 16f, md);
            AddWorkLamp("CaveLamp_GrottoS",   new Vector3(-1.4f, 7.6f, 51f), 310f, 42f, hi);
            AddWorkLamp("CaveLamp_GrottoN",   new Vector3( 2.2f, 7.4f, 66f), 265f, 40f, hi);
            AddWorkLamp("CaveLamp_BlueTube",  new Vector3(0f, 1.32f, 82f),   26f, 14f, md);

            // Box-Projected ReflectionProbe (renders ONCE on floor Awake -> 0.00ms/frame!) so puddles & wet stone reflect the cave!
            U.AddBoxReflectionProbe(root.transform, "ReflProbe_CavePlayground", new Vector3(0f, 3.2f, 58f), new Vector3(26f, 11f, 42f), new Color(0.05f, 0.06f, 0.08f), 256, 0.90f);

            U.AddFloorAmbienceAudio(root.transform, "F24_CaveDripAudio", "Assets/_Project/Audio/SFX/SFX_Act5_PoolWaterLap_817173.mp3", 0.26f);

            fir.SetReferences(allSwitches, new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Floor_24_CavePlayground.prefab");
            Object.DestroyImmediate(root);

            var cfgPath = $"{CfgDir}/FloorConfig_Act5_F24.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(cfgPath) ?? ScriptableObject.CreateInstance<FloorConfigSO>();
            cfg.presetName = "Act5_F24 (Cave Playground · Memory Tunnel)";
            cfg.description = "Oversized nostalgic plastic playground buried inside damp basalt cavern; crouch tubes & Trace #4 crayon mural.";
            cfg.walkSpeed = 3.5f; cfg.sprintSpeed = 6.0f; cfg.crouchSpeed = 2.0f;
            cfg.standHeight = 1.8f; cfg.standCameraY = 1.62f;
            cfg.ambientLitSky = new Color(0.18f, 0.20f, 0.26f); cfg.ambientLitEquator = new Color(0.13f, 0.14f, 0.18f); cfg.ambientLitGround = new Color(0.07f, 0.07f, 0.09f);
            cfg.ambientDarkSky = new Color(0.08f, 0.09f, 0.13f); cfg.ambientDarkEquator = new Color(0.06f, 0.06f, 0.09f); cfg.ambientDarkGround = new Color(0.03f, 0.03f, 0.05f);
            cfg.moonlightIntensity = 0f; cfg.flashlightIntensity = 40f; cfg.flashlightRange = 26f; cfg.flashlightSpotAngle = 60f;
            if (!AssetDatabase.Contains(cfg)) AssetDatabase.CreateAsset(cfg, cfgPath);
            EditorUtility.SetDirty(cfg);

            var defPath = $"{DefDir}/FloorDef_25_Floor24.asset";
            var def = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(defPath) ?? ScriptableObject.CreateInstance<FloorDefinitionSO>();
            def.floorId = "floor_24"; def.floorDisplayCode = "???"; def.floorTitle = "Floor ??? · Cave Playground";
            def.description = "Oversized plastic crawl tunnels & abandoned playground buried deep beneath damp basalt stone.";
            def.isSafeLobby = false; def.enableFog = false; def.preserveDaylightOnEscape = true; def.useFloorFogMode = false;
            def.outdoorFogMood = OutdoorFogMood.None;
            def.useIndoorDistanceFog = true; def.indoorFogColor = new Color(0.08f, 0.09f, 0.13f, 1f); def.indoorFogDensity = 0.013f;
            def.postFilterPreset = FloorPostFilterPreset.CavePlayground;
            def.hidePersistentElevator = false; def.useRelocatingElevator = true; def.elevatorHasEntryAnchor = true;
            def.elevatorEntryWorldPos = new Vector3(0f, 0f, -1.50f); def.elevatorEntryWorldYaw = -90f;
            def.elevatorExitWorldPos = new Vector3(0f, 0f, 105.50f); def.elevatorExitWorldYaw = 90f;
            def.useWildcardQuestionPanel = true; def.floorConfig = cfg; def.layoutPrefab = prefab;
            def.panelButtonLabel = "???"; def.hiddenUntilUnlocked = true;
            def.overrideSpawnPoint = true; def.spawnWorldPosition = new Vector3(0f, 0.05f, 2.5f); def.spawnYaw = 0f;
            def.watcherMode = WatcherMode.None;
            if (!AssetDatabase.Contains(def)) AssetDatabase.CreateAsset(def, defPath);
            EditorUtility.SetDirty(def);
            return def;
        }
    }
}

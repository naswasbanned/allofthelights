using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using U = AllOfTheLights.Editor.Act5RealmGeometryUtil;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Builds Act 5 Realms Part B + wires the complete 8-floor Act 5 sequence into Greybox_CoreLoop.unity:
    ///   - Floor 25 (777) : Multi-Lift Dead Mall (Option A + Idea #8 — 5 identical elevators, 4 hallucination loops!)
    ///   - Floor 26 (666) : Endless Red Waiting Room (Option B — backward clocks, velvet benches, hush switches!)
    ///   - Floor 27 (000) : Infinite Keycard Hall (Option B + Idea #10 — 40m desk, 12 badges, Act 6 tease!)
    ///
    /// Menu: All of the Lights -> Build All Remaining Act 5 Realms (F22, F24, F25, F26, F27)
    /// </summary>
    public static class Act5RealmsPartBBuilder
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/Floors";
        private const string CfgDir = "Assets/_Project/ScriptableObjects";
        private const string DefDir = "Assets/_Project/ScriptableObjects/Floors";
        private const string ScenePath = "Assets/_Project/Scenes/Greybox_CoreLoop.unity";

        [MenuItem("All of the Lights/Build All Remaining Act 5 Realms (F22, F24, F25, F26, F27)")]
        public static void BuildAllRemainingMenu()
        {
            string msg = BuildAllRemainingAndWire();
            Debug.Log($"[Act5RealmsPartBBuilder] {msg}");
        }

        public static string BuildAllRemainingAndWire()
        {
            var d22 = Act5RealmsPartABuilder.BuildFloor22SwitchCanyon();
            var d24 = Act5RealmsPartABuilder.BuildFloor24CavePlayground();
            var d25 = BuildFloor25DeadMall();
            var d26 = BuildFloor26CrimsonWaiting();
            var d27 = BuildFloor27KeycardHall();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            WireFullAct5Sequence();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"Built & wired F22({d22.floorDisplayCode}), F24({d24.floorDisplayCode}), F25({d25.floorDisplayCode}), F26({d26.floorDisplayCode}), F27({d27.floorDisplayCode}) into complete 8-floor Act 5 sequence!";
        }

        // =====================================================================
        // FLOOR 25 (777) — MULTI-LIFT DEAD MALL (POLISHED)
        // Unmistakable 1990s liminal shopping mall atrium: glossy terrazzo floor +
        // box-projected reflections, 14 storefronts with closed corrugated shutters &
        // empty glass display bays, fictional backlit/dead signs, mall directory map,
        // twin dead escalators sealed into mezzanine fascia, kiosks, benches, planters,
        // food court, chair fountain, AND 5 nearly identical mirrored elevator lobbies
        // with contradictory indicators, confusing signage & distant phantom lift dings!
        // ZERO gameplay logic changes!
        // =====================================================================
        public static FloorDefinitionSO BuildFloor25DeadMall()
        {
            U.EnsureSharedSwitchAssets();
            U.ConfigurePolishTextureImporters();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            string terrDir = $"{U.PolishTexDir}/Terrazzo006";
            string plasDir = $"{U.PolishTexDir}/Plaster007";
            string shutDir = $"{U.PolishTexDir}/CorrugatedSteel005";
            string woodDir = $"{U.PolishTexDir}/Wood066";

            var matTerrazzo = U.MakeMat($"{U.MatDir}/Mat_F25_Terrazzo.mat", lit, new Color(0.90f, 0.87f, 0.84f), 0.62f, 0.04f,
                $"{terrDir}/Terrazzo006_1K-JPG_Color.jpg", $"{terrDir}/Terrazzo006_1K-JPG_NormalGL.jpg", Vector2.one, 0.42f);
            var matTerrazzoTrim = U.MakeMat($"{U.MatDir}/Mat_F25_TerrazzoDark.mat", lit, new Color(0.68f, 0.65f, 0.63f), 0.56f, 0.06f,
                $"{terrDir}/Terrazzo006_1K-JPG_Color.jpg", $"{terrDir}/Terrazzo006_1K-JPG_NormalGL.jpg", Vector2.one, 0.48f);
            var matPeachWall = U.MakeMat($"{U.MatDir}/Mat_F25_PastelPeach.mat", lit, new Color(0.88f, 0.81f, 0.77f), 0.16f, 0f,
                $"{plasDir}/Plaster007_1K-JPG_Color.jpg", $"{plasDir}/Plaster007_1K-JPG_NormalGL.jpg", Vector2.one, 0.45f, $"{plasDir}/Plaster007_1K-JPG_AmbientOcclusion.jpg");
            var matTealTrim = U.MakeMat($"{U.MatDir}/Mat_F25_PastelTeal.mat", lit, new Color(0.36f, 0.58f, 0.59f), 0.34f, 0.10f);
            var matWhiteBeam = U.MakeMat($"{U.MatDir}/Mat_F25_SkylightBeam.mat", lit, new Color(0.93f, 0.92f, 0.90f), 0.28f, 0.10f);
            var matShutter = U.MakeMat($"{U.MatDir}/Mat_F25_RollingShutter.mat", lit, new Color(0.76f, 0.79f, 0.82f), 0.44f, 0.72f,
                $"{shutDir}/CorrugatedSteel005_1K-JPG_Color.jpg", $"{shutDir}/CorrugatedSteel005_1K-JPG_NormalGL.jpg", Vector2.one, 0.95f, $"{shutDir}/CorrugatedSteel005_1K-JPG_AmbientOcclusion.jpg");
            var matShopInterior = U.MakeMat($"{U.MatDir}/Mat_F25_ShopInteriorDark.mat", lit, new Color(0.14f, 0.14f, 0.16f), 0.12f, 0f);
            var matBenchWood = U.MakeMat($"{U.MatDir}/Mat_F25_BenchWood.mat", lit, new Color(0.62f, 0.50f, 0.40f), 0.30f, 0f,
                $"{woodDir}/Wood066_1K-JPG_Color.jpg", $"{woodDir}/Wood066_1K-JPG_NormalGL.jpg", Vector2.one, 0.55f);
            var matSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorPanelSteel.mat")
                        ?? U.MakeMat($"{U.MatDir}/Mat_F25_Steel.mat", lit, ArtPalette.ElevatorSteel, 0.55f, 0.82f);
            var matDarkRecess = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorDarkRecess.mat")
                             ?? U.MakeMat($"{U.MatDir}/Mat_F25_DarkRecess.mat", lit, ArtPalette.ElevatorDarkRecess, 0.24f, 0.20f);
            var matGlass = U.MakeGlassMat($"{U.MatDir}/Mat_F25_MallGlass.mat", lit, new Color(0.84f, 0.93f, 0.95f, 0.22f));
            var matMirror = U.MakeMirrorMat($"{U.MatDir}/Mat_F25_LiftMirror.mat", lit);
            var matNeonPink = U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_NeonPink.mat", lit, new Color(1.0f, 0.56f, 0.72f), new Color(1.0f, 0.44f, 0.66f) * 2.1f);
            var matNeonCyan = U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_NeonCyan.mat", lit, new Color(0.45f, 0.95f, 0.92f), new Color(0.32f, 0.92f, 0.90f) * 1.9f);
            var matFluorOn = U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_FluorStripOn.mat", lit, new Color(0.98f, 0.96f, 0.92f), new Color(0.96f, 0.94f, 0.88f) * 1.65f);
            var matFluorDead = U.MakeMat($"{U.MatDir}/Mat_F25_FluorStripDead.mat", lit, new Color(0.30f, 0.31f, 0.33f), 0.30f, 0.15f);
            var matSkyWhite = U.MakeUnlitMat($"{U.MatDir}/Mat_F25_SkyPanel.mat", new Color(2.2f, 2.16f, 2.10f, 1f));
            var matChalkArrow = U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_ChalkArrow.mat", lit, ArtPalette.SwitchLedGreen, ArtPalette.SwitchLedGreen * 1.4f);

            // Helper for crisp fictional backlit / partially-dead store signs (auto-fit & horizontally centered — zero clipping!)
            Material MakeMallSignMat(string tag, string label, Color bg, Color fg, float emitBoost)
            {
                var tex = U.EnsureProceduralSignTexture($"Tex_F25_Sign_{tag}.png", 512, 128, t =>
                {
                    U.FillRect(t, 0, 0, 512, 128, bg);
                    U.FillRect(t, 8, 8, 496, 6, fg * 0.7f);
                    U.FillRect(t, 8, 114, 496, 6, fg * 0.7f);
                    int scale = Mathf.Clamp(Mathf.FloorToInt(460f / Mathf.Max(1, label.Length * 6)), 2, 5);
                    int textW = label.Length * 6 * scale;
                    int sx = Mathf.Max(16, (512 - textW) / 2);
                    int sy = (128 - 7 * scale) / 2;
                    U.DrawPixelText(t, label, sx, sy, scale, fg);
                });
                if (emitBoost > 0.05f)
                    return U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_Sign_{tag}.mat", lit, Color.white, fg * emitBoost, tex);
                var m = U.MakeMat($"{U.MatDir}/Mat_F25_Sign_{tag}.mat", lit, new Color(0.52f, 0.52f, 0.54f), 0.25f, 0f);
                m.SetTexture("_BaseMap", tex);
                EditorUtility.SetDirty(m);
                return m;
            }

            var matSignVelvet   = MakeMallSignMat("Velvet",   "VELVET CO",     new Color(0.14f, 0.11f, 0.16f), new Color(1.00f, 0.60f, 0.78f), 1.35f);
            var matSignOptica   = MakeMallSignMat("Optica",   "OPTICA 94",     new Color(0.10f, 0.16f, 0.18f), new Color(0.45f, 0.94f, 0.92f), 1.25f);
            var matSignArcade   = MakeMallSignMat("Arcade",   "SUNSET ARCADE", new Color(0.16f, 0.10f, 0.18f), new Color(1.00f, 0.55f, 0.74f), 0.42f); // half-dead dim!
            var matSignRecords  = MakeMallSignMat("Records",  "MALL RECORDS",  new Color(0.14f, 0.14f, 0.15f), new Color(0.88f, 0.86f, 0.80f), 0.00f); // completely dead!
            var matSignBooks    = MakeMallSignMat("Books",    "LUNA BOOKS",    new Color(0.11f, 0.14f, 0.17f), new Color(0.95f, 0.88f, 0.68f), 1.05f);
            var matSignShoes    = MakeMallSignMat("Shoes",    "SILVER SHOES",  new Color(0.15f, 0.15f, 0.16f), new Color(0.75f, 0.82f, 0.86f), 0.00f); // dead!
            var matSignVideo    = MakeMallSignMat("Video",    "DREAM VIDEO",   new Color(0.10f, 0.12f, 0.20f), new Color(0.55f, 0.88f, 1.00f), 1.30f);
            var matSignOpen24   = MakeMallSignMat("Open24",   "OPEN  24H",     new Color(0.12f, 0.14f, 0.18f), new Color(1.00f, 0.58f, 0.76f), 1.45f);
            var matSignBurger   = MakeMallSignMat("Burger",   "BURGER PALACE", new Color(0.20f, 0.10f, 0.08f), new Color(1.00f, 0.82f, 0.36f), 1.15f);
            var matSignNoodle   = MakeMallSignMat("Noodle",   "NOODLE BAR",    new Color(0.14f, 0.12f, 0.10f), new Color(0.95f, 0.64f, 0.42f), 0.35f);
            var matSignSlush    = MakeMallSignMat("Slush",    "SLUSH STOP",    new Color(0.10f, 0.16f, 0.20f), new Color(0.48f, 0.92f, 0.96f), 0.00f);

            // Procedural Mall Directory & "YOU ARE HERE" Impossible Map Board
            var texDirMap = U.EnsureProceduralSignTexture("Tex_F25_MallDirectory.png", 512, 512, t =>
            {
                U.FillRect(t, 0, 0, 512, 512, new Color(0.10f, 0.14f, 0.16f, 1f));
                Color teal = new Color(0.45f, 0.86f, 0.84f, 1f);
                Color pink = new Color(1.00f, 0.56f, 0.72f, 1f);
                Color wht  = new Color(0.94f, 0.92f, 0.88f, 1f);
                U.DrawPixelText(t, "MALL DIRECTORY", 46, 444, 4, teal);
                U.DrawPixelText(t, "LEVEL 777 - WING ?", 46, 404, 3, pink);
                // Looping impossible floorplan corridors
                U.FillRect(t, 64, 150, 384, 210, new Color(0.16f, 0.20f, 0.24f, 1f));
                U.DrawLine(t, 96, 180, 416, 180, 6, teal);
                U.DrawLine(t, 96, 330, 416, 330, 6, teal);
                U.DrawLine(t, 96, 180, 96, 330, 6, teal);
                U.DrawLine(t, 416, 180, 416, 330, 6, teal);
                U.DrawLine(t, 256, 180, 256, 330, 6, wht);
                // 5 identical lift boxes at top AND bottom (disorienting!)
                for (int i = 0; i < 5; i++)
                {
                    U.FillRect(t, 118 + i * 62, 336, 34, 18, pink);
                    U.FillRect(t, 118 + i * 62, 158, 34, 18, pink);
                }
                U.DrawCircle(t, 256, 255, 14, new Color(1f, 0.22f, 0.25f, 1f), true);
                U.DrawPixelText(t, "YOU ARE HERE", 132, 102, 3, new Color(1f, 0.32f, 0.34f, 1f));
                U.DrawPixelText(t, "LIFTS A-A-C-B-A", 86, 52, 3, wht);
            });
            var matDirMap = U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_DirectoryMap.mat", lit, Color.white, new Color(0.45f, 0.52f, 0.55f), texDirMap);

            // Confusing overhead directional signs
            var matDirSign1 = MakeMallSignMat("Confuse1", "LIFTS A-D  -  LIFTS A-D", new Color(0.11f, 0.16f, 0.18f), new Color(0.92f, 0.96f, 0.96f), 0.72f);
            var matDirSign2 = MakeMallSignMat("Confuse2", "LEVEL 777 - SAME FLOOR",  new Color(0.14f, 0.11f, 0.15f), new Color(1.00f, 0.74f, 0.84f), 0.65f);

            var root = new GameObject("Floor_25_DeadMall");
            var fir = root.AddComponent<FloorInstanceRoot>();
            var floors = U.MakeChild(root.transform, "Geometry/Floors");
            var walls = U.MakeChild(root.transform, "Geometry/Walls");
            var ceilings = U.MakeChild(root.transform, "Geometry/Ceilings");
            var props = U.MakeChild(root.transform, "Props");
            var lights = U.MakeChild(root.transform, "Lights");
            var switchesRoot = U.MakeChild(root.transform, "LightSwitches");
            var zonesRoot = U.MakeChild(root.transform, "LightZones");

            // Entry Elevator at (0, 0, -1.50), yaw=-90; REAL Exit Elevator at (4.8, 0, 117.50), yaw=+90 (UNCHANGED!)
            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.position = new Vector3(0f, 0.05f, 2.5f);
            spawn.rotation = Quaternion.identity;

            const float AtriumH = 10.2f;

            // Uniform-texel glossy Terrazzo atrium floor + terrazzo runner accents
            U.CreateTiledBox("FloorSlab_Mall", floors, new Vector3(0f, -0.25f, 58f), new Vector3(31f, 0.50f, 118f), matTerrazzo, 0.45f, true, true);
            // Recessed darker terrazzo promenade inlay strips (zero Z-fighting at +0.008m!)
            U.CreateTiledBox("TerrazzoBand_W", props, new Vector3(-6.2f, 0.006f, 56f), new Vector3(0.45f, 0.012f, 108f), matTerrazzoTrim, 0.5f, false, false);
            U.CreateTiledBox("TerrazzoBand_E", props, new Vector3( 6.2f, 0.006f, 56f), new Vector3(0.45f, 0.012f, 108f), matTerrazzoTrim, 0.5f, false, false);

            // Outer watertight perimeter walls (X = ±15.2) with uniform tiled plaster
            U.AddTiledWallZ(walls, "Wall_MallOuter_W", -15.2f, 0f, 116f, 0f, AtriumH, matPeachWall, 0.35f);
            U.AddTiledWallZ(walls, "Wall_MallOuter_E",  15.2f, 0f, 116f, 0f, AtriumH, matPeachWall, 0.35f);

            // Entry South pocket wall (Z=0.0)
            U.AddTiledElevatorPocketAlongZ(walls, "EntryS", -15.2f, 15.2f, 0f, 0.0f, 0f, AtriumH, matPeachWall, matSteel, props, createEntryPlug: true, 0.35f);

            // Solid side roofs + CENTRAL RIBBED SKYLIGHT ATRIUM (X=-5.0..+5.0)
            U.CreateTiledBox("CeilingSlab_MallW", ceilings, new Vector3(-10.1f, AtriumH + 0.2f, 58f), new Vector3(10.6f, 0.4f, 118f), matPeachWall, 0.35f, true, true);
            U.CreateTiledBox("CeilingSlab_MallE", ceilings, new Vector3( 10.1f, AtriumH + 0.2f, 58f), new Vector3(10.6f, 0.4f, 118f), matPeachWall, 0.35f, true, true);
            U.CreateBox("Skylight_Mall_Glass", ceilings, new Vector3(0f, AtriumH + 0.10f, 58f), new Vector3(10.2f, 0.06f, 116f), matGlass, true, false);
            U.CreateBox("ExteriorSky_MallWhite", ceilings, new Vector3(0f, AtriumH + 1.80f, 58f), new Vector3(16f, 0.08f, 120f), matSkyWhite, false, false);
            for (int rz = 6; rz <= 112; rz += 6)
            {
                U.CreateTiledBox($"SkylightRib_{rz}", ceilings, new Vector3(0f, AtriumH - 0.15f, rz), new Vector3(10.4f, 0.36f, 0.38f), matWhiteBeam, 0.5f, true, true);
                if (rz % 12 == 0)
                    U.CreateBox($"SkylightCrossTie_{rz}", ceilings, new Vector3(0f, AtriumH - 0.36f, rz), new Vector3(10.2f, 0.08f, 0.08f), matTealTrim, false, false);
            }

            // Second-story unreachable mezzanine balconies along both sides (Y=4.8m) + structural columns + partially dead ceiling strips!
            U.CreateTiledBox("Mezzanine_W", walls, new Vector3(-11.4f, 4.8f, 44f), new Vector3(7.6f, 0.36f, 84f), matPeachWall, 0.35f, true, true);
            U.CreateTiledBox("Mezzanine_E", walls, new Vector3( 11.4f, 4.8f, 44f), new Vector3(7.6f, 0.36f, 84f), matPeachWall, 0.35f, true, true);
            U.CreateBox("MezzFascia_W", props, new Vector3(-7.62f, 4.80f, 44f), new Vector3(0.12f, 0.42f, 84f), matTealTrim, false, true);
            U.CreateBox("MezzFascia_E", props, new Vector3( 7.62f, 4.80f, 44f), new Vector3(0.12f, 0.42f, 84f), matTealTrim, false, true);
            U.CreateBox("MezzRail_W_Glass", props, new Vector3(-7.7f, 5.45f, 44f), new Vector3(0.06f, 1.0f, 84f), matGlass, false, false);
            U.CreateBox("MezzRail_E_Glass", props, new Vector3( 7.7f, 5.45f, 44f), new Vector3(0.06f, 1.0f, 84f), matGlass, false, false);
            U.CreateBox("MezzTopTrim_W", props, new Vector3(-7.7f, 5.98f, 44f), new Vector3(0.14f, 0.08f, 84f), matSteel, false, true);
            U.CreateBox("MezzTopTrim_E", props, new Vector3( 7.7f, 5.98f, 44f), new Vector3(0.14f, 0.08f, 84f), matSteel, false, true);

            // Tall atrium columns supporting the mezzanine + partially dead soffit light strips (emissive only, 0 extra lights!)
            for (int cz = 8; cz <= 80; cz += 12)
            {
                U.CreateTiledBox($"AtriumCol_W_{cz}", walls, new Vector3(-7.8f, 2.4f, cz), new Vector3(0.56f, 4.8f, 0.56f), matWhiteBeam, 0.5f, true, true);
                U.CreateTiledBox($"AtriumCol_E_{cz}", walls, new Vector3( 7.8f, 2.4f, cz), new Vector3(0.56f, 4.8f, 0.56f), matWhiteBeam, 0.5f, true, true);
                // Mezzanine rail steel stanchions
                U.CreateBox($"MezzPost_W_{cz}", props, new Vector3(-7.7f, 5.45f, cz), new Vector3(0.10f, 1.05f, 0.10f), matSteel, false, false);
                U.CreateBox($"MezzPost_E_{cz}", props, new Vector3( 7.7f, 5.45f, cz), new Vector3(0.10f, 1.05f, 0.10f), matSteel, false, false);
                // Under-mezzanine soffit fluorescent panels (~40% dead!)
                bool onW = (cz % 24 != 8);
                bool onE = (cz % 24 != 20);
                U.CreateBox($"SoffitLight_W_{cz}", ceilings, new Vector3(-9.5f, 4.60f, cz + 4f), new Vector3(0.45f, 0.05f, 2.8f), onW ? matFluorOn : matFluorDead, false, false);
                U.CreateBox($"SoffitLight_E_{cz}", ceilings, new Vector3( 9.5f, 4.60f, cz + 4f), new Vector3(0.45f, 0.05f, 2.8f), onE ? matFluorOn : matFluorDead, false, false);
            }

            // =================================================================
            // ROWS OF 1990s MALL STOREFRONTS ON BOTH SIDES (X = ±10.6m facade, Z = 6..76)
            // Alternating closed corrugated metal rolling shutters & empty glass display windows!
            // =================================================================
            void BuildStorefrontBay(string tag, float sideSign, float zCenter, float bayLen, bool isShutter, float shutterGapY, Material signMat, bool addEmptyDisplayPedestals)
            {
                float fx = sideSign * 10.6f; // facade plane inside outer wall (±15.2)
                float inX = sideSign * 12.8f; // shop interior center
                float signX = fx - sideSign * 0.20f;
                float faceYaw = sideSign < 0f ? -90f : 90f; // Quad front (-Z) faces into atrium center!

                // Structural storefront piers & fascia header
                U.CreateTiledBox($"StorePierA_{tag}", walls, new Vector3(fx, 2.3f, zCenter - bayLen * 0.5f), new Vector3(0.42f, 4.6f, 0.48f), matPeachWall, 0.45f, true, true);
                U.CreateTiledBox($"StoreHeader_{tag}", walls, new Vector3(fx, 4.05f, zCenter), new Vector3(0.36f, 1.15f, bayLen), matTealTrim, 0.45f, true, true);
                // Dark interior backdrop wall behind storefront
                U.CreateBox($"StoreBack_{tag}", props, new Vector3(sideSign * 14.95f, 2.2f, zCenter), new Vector3(0.12f, 4.4f, bayLen - 0.3f), matShopInterior, false, false);

                if (isShutter)
                {
                    // Corrugated steel rolling shutter (closed or stuck slightly open revealing dark gap!)
                    float shH = 3.45f - shutterGapY;
                    U.CreateTiledBox($"RollingShutter_{tag}", walls, new Vector3(fx + sideSign * 0.04f, shutterGapY + shH * 0.5f, zCenter),
                        new Vector3(0.12f, shH, bayLen - 0.52f), matShutter, 0.85f, true, true);
                    U.CreateBox($"ShutterBottomBar_{tag}", props, new Vector3(fx + sideSign * 0.02f, shutterGapY + 0.05f, zCenter),
                        new Vector3(0.16f, 0.10f, bayLen - 0.50f), matSteel, false, false);
                }
                else
                {
                    // Empty glass storefront window + aluminum mullions & kickplate
                    U.CreateBox($"StoreKick_{tag}", walls, new Vector3(fx, 0.24f, zCenter), new Vector3(0.24f, 0.48f, bayLen - 0.48f), matTerrazzoTrim, true, true);
                    U.CreateBox($"StoreWin_{tag}_Glass", walls, new Vector3(fx, 1.98f, zCenter), new Vector3(0.06f, 3.00f, bayLen - 0.50f), matGlass, true, false);
                    U.CreateBox($"StoreMullion_{tag}", props, new Vector3(fx, 1.98f, zCenter), new Vector3(0.10f, 3.02f, 0.08f), matSteel, false, false);
                    if (addEmptyDisplayPedestals)
                    {
                        U.CreateTiledBox($"DisplayPed1_{tag}", props, new Vector3(inX - sideSign * 1.1f, 0.38f, zCenter - 1.6f), new Vector3(1.1f, 0.76f, 1.1f), matWhiteBeam, 0.6f, false, true);
                        U.CreateTiledBox($"DisplayPed2_{tag}", props, new Vector3(inX - sideSign * 1.1f, 0.28f, zCenter + 1.6f), new Vector3(0.9f, 0.56f, 0.9f), matWhiteBeam, 0.6f, false, true);
                    }
                }

                // Storefront backlit / dead signboard (upright Quad!)
                if (signMat != null)
                {
                    U.CreateBox($"SignBox_{tag}", props, new Vector3(fx - sideSign * 0.10f, 4.08f, zCenter), new Vector3(0.16f, 0.78f, 3.6f), matDarkRecess, false, false);
                    U.CreateDecalQuad($"SignFace_{tag}", props, new Vector3(signX, 4.08f, zCenter), Quaternion.Euler(0f, faceYaw, 0f), new Vector2(3.45f, 0.70f), signMat);
                }
            }

            // West Wing Storefronts (keep Z=35..49 for iconic 12 Wall-Facing Desks shop!)
            BuildStorefrontBay("W1_Velvet",  -1f, 11f, 9.5f, true,  0.00f, matSignVelvet,  false);
            BuildStorefrontBay("W2_Records", -1f, 21f, 9.5f, true,  0.42f, matSignRecords, false);
            BuildStorefrontBay("W3_Books",   -1f, 30f, 8.2f, false, 0.00f, matSignBooks,   true);
            BuildStorefrontBay("W4_Desks",   -1f, 42f, 14.0f, false, 0.00f, matSignOpen24, false);
            BuildStorefrontBay("W5_Shoes",   -1f, 55f, 9.8f, true,  0.00f, matSignShoes,   false);
            BuildStorefrontBay("W6_Video",   -1f, 66f, 10.5f, false, 0.00f, matSignVideo,  true);

            // East Wing Storefronts (keep Z=35..49 for iconic Mannequin Circle + Floating Chair shop!)
            BuildStorefrontBay("E1_Optica",  1f, 11f, 9.5f, false, 0.00f, matSignOptica,  true);
            BuildStorefrontBay("E2_Arcade",  1f, 21f, 9.5f, true,  0.35f, matSignArcade,  false);
            BuildStorefrontBay("E3_Shutter", 1f, 30f, 8.2f, true,  0.00f, matSignShoes,   false);
            BuildStorefrontBay("E4_Manneq",  1f, 42f, 14.0f, false, 0.00f, matSignVelvet, false);
            BuildStorefrontBay("E5_Books",   1f, 55f, 9.8f, false, 0.00f, matSignBooks,   true);
            BuildStorefrontBay("E6_Closed",  1f, 66f, 10.5f, true,  0.00f, matSignRecords, false);

            // Upper mezzanine shutters (2nd floor empty shops visible over glass railing!)
            for (int uz = 12; uz <= 72; uz += 12)
            {
                U.CreateTiledBox($"UpperShutter_W_{uz}", props, new Vector3(-14.95f, 7.1f, uz), new Vector3(0.14f, 3.6f, 8.8f), matShutter, 0.7f, false, false);
                U.CreateTiledBox($"UpperShutter_E_{uz}", props, new Vector3( 14.95f, 7.1f, uz), new Vector3(0.14f, 3.6f, 8.8f), matShutter, 0.7f, false, false);
            }

            // Iconic Shop Interiors: W4 (12 Desks Facing Back Wall) & E4 (8 Mannequins + Floating Chair)
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 4; c++)
                    U.SpawnProp(props, "Prop_OfficeDesk_OakWhite", $"BackWallDesk_{r}_{c}", new Vector3(-13.8f + r * 1.85f, 0f, 37.2f + c * 3.1f), -90f);

            U.CreateBox("ShopE_Neon", props, new Vector3(10.35f, 3.55f, 42f), new Vector3(0.08f, 0.12f, 10f), matNeonCyan, false, false);
            Vector3 ringCenter = new Vector3(12.9f, 0f, 42f);
            for (int m = 0; m < 8; m++)
            {
                float a = (m / 8f) * Mathf.PI * 2f;
                Vector3 mp = ringCenter + new Vector3(Mathf.Cos(a) * 1.85f, 0f, Mathf.Sin(a) * 1.85f);
                float faceIn = Mathf.Atan2(ringCenter.x - mp.x, ringCenter.z - mp.z) * Mathf.Rad2Deg;
                string pf = (m % 3 == 0) ? "Prop_Mannequin_01_TripodArms" : (m % 3 == 1 ? "Prop_Mannequin_02_HeadArmsPedestal" : "Prop_Mannequin_03_ArmlessSquareBase");
                U.SpawnProp(props, pf, $"MallMannequin_{m}", mp, faceIn);
            }
            U.SpawnProp(props, "Prop_OfficeChair", "FloatingMallChair", ringCenter + Vector3.up * 2.55f, 35f, new Vector3(14f, 35f, 172f));

            // Lone eerie mannequin standing in empty E1 Optica window & W6 Video window
            U.SpawnProp(props, "Prop_Mannequin_02_HeadArmsPedestal", "WindowMannequin_E1", new Vector3(11.9f, 0.76f, 9.4f), -95f);
            U.SpawnProp(props, "Prop_Mannequin_03_ArmlessSquareBase", "WindowMannequin_W6", new Vector3(-11.9f, 0.76f, 64.4f), 85f);

            // --- MALL DIRECTORY & MAP BOARD NEAR ENTRY (Z = 8.6, West of centerline, >= 4.5m clear pass!) ---
            var dirKiosk = new GameObject("MallDirectoryBoard").transform;
            dirKiosk.SetParent(props, false);
            dirKiosk.localPosition = new Vector3(-3.0f, 0f, 8.6f);
            dirKiosk.localRotation = Quaternion.Euler(0f, 22f, 0f);
            U.CreateTiledBox("DirBase", dirKiosk, new Vector3(0f, 0.42f, 0f), new Vector3(1.55f, 0.84f, 0.36f), matTealTrim, 0.8f, true, true);
            U.CreateBox("DirFrame", dirKiosk, new Vector3(0f, 1.62f, 0f), new Vector3(1.62f, 1.62f, 0.18f), matSteel, true, true);
            U.CreateDecalQuad("DirMapFront", dirKiosk, new Vector3(0f, 1.62f, -0.10f), Quaternion.identity, new Vector2(1.44f, 1.44f), matDirMap);
            U.CreateDecalQuad("DirMapBack",  dirKiosk, new Vector3(0f, 1.62f,  0.10f), Quaternion.Euler(0f, 180f, 0f), new Vector2(1.44f, 1.44f), matDirMap);

            // --- TWIN DEAD ESCALATORS (Z=14..24) WITH CLEAN STRUCTURAL LANDING DECKS (NO FLOATING CUBES!) ---
            U.CreateDeadEscalator("DeadEscalator_ToNowhere_W", props, new Vector3(-4.4f, 0f, 14f), 0f, 1.55f, 9.6f, 4.85f, matSteel, matDarkRecess, matGlass);
            U.CreateDeadEscalator("DeadEscalator_ToNowhere_E", props, new Vector3( 4.4f, 0f, 24f), 180f, 1.55f, 9.6f, 4.85f, matSteel, matDarkRecess, matGlass);
            // Clean architectural skybridge/landing bridge connecting to West & East mezzanines + sealed plaster bulkhead!
            U.CreateTiledBox("EscLanding_W", walls, new Vector3(-5.8f, 4.80f, 24.4f), new Vector3(4.2f, 0.36f, 2.2f), matPeachWall, 0.4f, true, true);
            U.CreateTiledBox("EscSealWall_W", walls, new Vector3(-4.4f, 6.20f, 23.6f), new Vector3(2.4f, 2.60f, 0.36f), matPeachWall, 0.4f, true, true);
            U.CreateBox("EscTrim_W", props, new Vector3(-4.4f, 4.82f, 23.4f), new Vector3(2.5f, 0.20f, 0.14f), matTealTrim, false, false);
            U.CreateTiledBox("EscLanding_E", walls, new Vector3( 5.8f, 4.80f, 13.6f), new Vector3(4.2f, 0.36f, 2.2f), matPeachWall, 0.4f, true, true);
            U.CreateTiledBox("EscSealWall_E", walls, new Vector3( 4.4f, 6.20f, 14.4f), new Vector3(2.4f, 2.60f, 0.36f), matPeachWall, 0.4f, true, true);
            U.CreateBox("EscTrim_E", props, new Vector3( 4.4f, 4.82f, 14.6f), new Vector3(2.5f, 0.20f, 0.14f), matTealTrim, false, false);

            // --- PROMENADE STREET FURNITURE: BENCHES, PLANTERS, POTTED PLANTS, TRASH BINS & WET FLOOR SIGNS ---
            foreach (float fz in new[] { 10f, 28f, 48f, 68f })
            {
                U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_LoungeBench_V2.fbx", $"MallBench_W_{fz:F0}", new Vector3(-6.4f, 0f, fz),  90f, 1.0f, matBenchWood, true);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_LoungeBench_V2.fbx", $"MallBench_E_{fz:F0}", new Vector3( 6.4f, 0f, fz), -90f, 1.0f, matBenchWood, true);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_TrashBin_V2.fbx", $"MallBin_W_{fz:F0}", new Vector3(-6.4f, 0f, fz + 1.55f), 0f, 1.05f, matSteel, true);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_TrashBin_V2.fbx", $"MallBin_E_{fz:F0}", new Vector3( 6.4f, 0f, fz - 1.55f), 180f, 1.05f, matSteel, true);
            }
            foreach (float pz in new[] { 17f, 38f, 58f, 76f })
            {
                U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_PlanterBox_V2.fbx", $"MallPlanter_W_{pz:F0}", new Vector3(-6.6f, 0f, pz), 90f, 1.0f, null, true);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_PlanterBox_V2.fbx", $"MallPlanter_E_{pz:F0}", new Vector3( 6.6f, 0f, pz), -90f, 1.0f, null, true);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_PottedPlant_V2.fbx", $"MallPlant_W_{pz:F0}", new Vector3(-7.1f, 0f, pz + 1.4f), pz * 17f, 1.15f, null, false);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_PottedPlant_V2.fbx", $"MallPlant_E_{pz:F0}", new Vector3( 7.1f, 0f, pz - 1.4f), pz * 23f, 1.15f, null, false);
            }
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_WetFloorSign_V2.fbx", "MallWetSign_1", new Vector3(-2.4f, 0f, 52.5f), 32f, 1.1f, null, false);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_WetFloorSign_V2.fbx", "MallWetSign_2", new Vector3( 3.1f, 0f, 91.5f), -44f, 1.1f, null, false);

            // --- DRY FOUNTAIN OVERFLOWING WITH STACKED OFFICE CHAIRS (Z=60, Upgraded Multi-Tier Basin!) ---
            U.CreateCylinder("DryFountain_OuterRim", props, new Vector3(0f, 0.44f, 60f), 3.65f, 0.88f, matTealTrim, true, true);
            U.CreateCylinder("DryFountain_CurbCap",  props, new Vector3(0f, 0.90f, 60f), 3.74f, 0.08f, matTerrazzoTrim, false, false);
            U.CreateCylinder("DryFountain_InnerBasin", props, new Vector3(0f, 0.48f, 60f), 3.12f, 0.82f, matTerrazzo, false, false);
            U.CreateCylinder("DryFountain_CenterSpire", props, new Vector3(0f, 1.05f, 60f), 0.55f, 1.25f, matTealTrim, false, true);
            for (int ch = 0; ch < 9; ch++)
            {
                float a = ch * 1.15f;
                float r = (ch < 5) ? 1.65f : 0.75f;
                float y = (ch < 5) ? 0.90f : 1.72f + (ch - 5) * 0.24f;
                U.SpawnProp(props, "Prop_OfficeChair", $"FountainChair_{ch}",
                    new Vector3(Mathf.Cos(a) * r, y, 60f + Mathf.Sin(a) * r), a * 57f, new Vector3(ch * 21f, a * 57f, ch * 33f));
            }

            // --- 2 ABANDONED PROMENADE KIOSKS HOLDING THE 2 BREAKER SWITCHES (EXACT Patch #6 UNCHANGED!) ---
            int hi = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
            int md = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            var allSwitches = new List<LightSwitch>();

            // Kiosk #1 (West, Z=32): solid switch wall at X=-5.40 (East face = -5.26 -> switch facing +X East!)
            U.CreateTiledBox("Wall_Kiosk1_Pillar", walls, new Vector3(-5.40f, 1.6f, 32f), new Vector3(0.28f, 3.2f, 2.2f), matTealTrim, 0.6f, true, true);
            U.CreateTiledBox("Kiosk1_CounterBack", props, new Vector3(-6.35f, 0.52f, 32f), new Vector3(1.65f, 1.04f, 2.6f), matWhiteBeam, 0.6f, true, true);
            U.CreateBox("Kiosk1_GlassCase_Glass", props, new Vector3(-6.35f, 1.24f, 32f), new Vector3(1.55f, 0.42f, 2.5f), matGlass, false, false);
            U.CreateBox("Kiosk1_Canopy", props, new Vector3(-6.10f, 3.22f, 32f), new Vector3(2.20f, 0.16f, 2.8f), matTealTrim, false, true);
            U.CreateBox("Kiosk1_NeonRing", props, new Vector3(-5.40f, 3.32f, 32f), new Vector3(0.36f, 0.10f, 2.4f), matNeonPink, false, false);
            allSwitches.Add(U.BuildWallSwitchZone(zonesRoot, switchesRoot, "West Kiosk Breaker",
                new Vector3(-5.26f, 1.25f, 32f), Vector3.right, null, null,
                new Vector3(-3.8f, 4.2f, 32f), new Color(1.0f, 0.86f, 0.90f), 22f, 20f, md, 146f, 80f));

            // Kiosk #2 (East, Z=74): solid switch wall at X=+5.40 (West face = +5.26 -> switch facing -X West!)
            U.CreateTiledBox("Wall_Kiosk2_Pillar", walls, new Vector3(5.40f, 1.6f, 74f), new Vector3(0.28f, 3.2f, 2.2f), matTealTrim, 0.6f, true, true);
            U.CreateTiledBox("Kiosk2_CounterBack", props, new Vector3(6.35f, 0.52f, 74f), new Vector3(1.65f, 1.04f, 2.6f), matWhiteBeam, 0.6f, true, true);
            U.CreateBox("Kiosk2_GlassCase_Glass", props, new Vector3(6.35f, 1.24f, 74f), new Vector3(1.55f, 0.42f, 2.5f), matGlass, false, false);
            U.CreateBox("Kiosk2_Canopy", props, new Vector3(6.10f, 3.22f, 74f), new Vector3(2.20f, 0.16f, 2.8f), matTealTrim, false, true);
            U.CreateBox("Kiosk2_NeonRing", props, new Vector3(5.40f, 3.32f, 74f), new Vector3(0.36f, 0.10f, 2.4f), matNeonCyan, false, false);
            allSwitches.Add(U.BuildWallSwitchZone(zonesRoot, switchesRoot, "Plaza Breaker",
                new Vector3(5.26f, 1.25f, 74f), Vector3.left, null, null,
                new Vector3(3.8f, 4.2f, 74f), new Color(0.84f, 0.96f, 0.98f), 22f, 20f, md, 146f, 80f));

            // =================================================================
            // FOOD COURT AREA (Z = 78..96, flanking West & East sides, clear central walk!)
            // =================================================================
            // Closed food court stalls along outer walls (X = ±13.6) with counters & half-lit menu boards
            BuildStorefrontBay("FC_Burger", -1f, 85f, 9.0f, true, 0.25f, matSignBurger, false);
            BuildStorefrontBay("FC_Noodle",  1f, 85f, 9.0f, true, 0.00f, matSignNoodle, false);
            BuildStorefrontBay("FC_Slush",  -1f, 94f, 8.0f, true, 0.00f, matSignSlush,  false);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_PantryCounter_V2.fbx", "FoodCounter_W", new Vector3(-9.8f, 0f, 85f),  90f, 1.0f, null, true);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_PantryCounter_V2.fbx", "FoodCounter_E", new Vector3( 9.8f, 0f, 85f), -90f, 1.0f, null, true);

            // Food court dining tables & chairs (organic groupings on West X=-6.4 & East X=+6.4!)
            foreach (var tp in new[] { new Vector2(-6.4f, 83f), new Vector2(-6.2f, 89f), new Vector2(6.4f, 83f), new Vector2(6.2f, 89f), new Vector2(6.8f, 94.5f) })
            {
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_CoffeeTable_V2.fbx", $"FoodTable_{tp.x:F0}_{tp.y:F0}", new Vector3(tp.x, 0f, tp.y), tp.y * 7f, 1.45f, null, true);
                U.SpawnProp(props, "Prop_OfficeChair", $"FoodChairA_{tp.x:F0}_{tp.y:F0}", new Vector3(tp.x - 1.15f, 0f, tp.y + 0.1f),  82f);
                U.SpawnProp(props, "Prop_OfficeChair", $"FoodChairB_{tp.x:F0}_{tp.y:F0}", new Vector3(tp.x + 1.15f, 0f, tp.y - 0.1f), -94f);
            }
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_TrashBin_V2.fbx", "FoodCourtBin_W", new Vector3(-4.6f, 0f, 86f), 15f, 1.1f, matSteel, true);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_TrashBin_V2.fbx", "FoodCourtBin_E", new Vector3( 4.6f, 0f, 86f), -25f, 1.1f, matSteel, true);

            // =================================================================
            // ELEVATOR TRAP PLAZA (Z = 98..116) — PSYCHOLOGICAL MIRRORED BAY LOOP!
            // Visual & audio ONLY (zero logic changes to Act5FakeElevator or persistent Elevator!)
            // =================================================================
            // Confusing overhead suspended directional signs
            void HangDirectionalSign(string n, float zPos, Material m)
            {
                U.CreateCylinder($"{n}_RodL", ceilings, new Vector3(-2.6f, 7.6f, zPos), 0.03f, 5.2f, matSteel, false, false);
                U.CreateCylinder($"{n}_RodR", ceilings, new Vector3( 2.6f, 7.6f, zPos), 0.03f, 5.2f, matSteel, false, false);
                U.CreateBox($"{n}_Box", props, new Vector3(0f, 4.95f, zPos), new Vector3(5.8f, 0.88f, 0.18f), matDarkRecess, false, true);
                U.CreateDecalQuad($"{n}_Front", props, new Vector3(0f, 4.95f, zPos - 0.10f), Quaternion.identity, new Vector2(5.6f, 0.78f), m);
                U.CreateDecalQuad($"{n}_Back",  props, new Vector3(0f, 4.95f, zPos + 0.10f), Quaternion.Euler(0f, 180f, 0f), new Vector2(5.6f, 0.78f), m);
            }
            HangDirectionalSign("HangingSign_Confuse1", 98.0f,  matDirSign1);
            HangDirectionalSign("HangingSign_Confuse2", 107.0f, matDirSign2);

            float[] bayX = { -9.6f, -4.8f, 0.0f, 4.8f, 9.6f };
            string[] fakeCodes = { "7777", "EEE", "---", "777", "0000" };
            string[] bayPlaques = { "LIFT A  FL 7777", "LIFT A  FL B-2", "LIFT C  FL 14", "LIFT B  FL 777", "LIFT A  FL ---" };

            // Real persistent ExitLift pocket at Bay #4 (X = +4.8, Z = 116.0 — UNCHANGED!)
            U.AddTiledElevatorPocketAlongZ(walls, "ExitN", -15.2f, 15.2f, 4.8f, 116.0f, 0f, AtriumH, matPeachWall, matSteel, props, createEntryPlug: false, 0.35f);
            U.CreateBox("GuardChalk_RealLiftCue", props, new Vector3(4.8f, 0.008f, 111.2f), new Vector3(0.18f, 0.012f, 3.2f), matChalkArrow, false, false);

            // Continuous elevator lobby canopy soffit + identical mirrored alcove divider fins between all 5 bays!
            U.CreateTiledBox("LiftLobby_CanopySoffit", ceilings, new Vector3(0f, 3.65f, 114.6f), new Vector3(24.6f, 0.32f, 2.9f), matTealTrim, 0.5f, true, true);
            float[] finXs = { -12.0f, -7.2f, -2.4f, 2.4f, 7.2f, 12.0f };
            for (int f = 0; f < finXs.Length; f++)
            {
                float fx = finXs[f];
                U.CreateTiledBox($"LiftAlcoveFin_{f}", walls, new Vector3(fx, 1.82f, 114.6f), new Vector3(0.42f, 3.64f, 2.75f), matTerrazzoTrim, 0.5f, true, true);
                // Tall full-height mirrors mounted on the inner cheeks of EVERY alcove!
                if (f < finXs.Length - 1)
                    U.CreateBox($"AlcoveMirror_R_{f}", props, new Vector3(fx + 0.22f, 1.65f, 114.55f), new Vector3(0.03f, 2.65f, 2.15f), matMirror, false, false);
                if (f > 0)
                    U.CreateBox($"AlcoveMirror_L_{f}", props, new Vector3(fx - 0.22f, 1.65f, 114.55f), new Vector3(0.03f, 2.65f, 2.15f), matMirror, false, false);
            }

            // Contradictory backlit floor-indicator plaques above ALL 5 bays (including the real bay!)
            for (int b = 0; b < 5; b++)
            {
                float bx = bayX[b];
                var matPlaque = MakeMallSignMat($"LiftBay_{b}", bayPlaques[b], new Color(0.08f, 0.10f, 0.12f),
                    (b == 3) ? new Color(0.86f, 0.98f, 0.90f) : new Color(1.00f, 0.72f, 0.62f), 0.95f);
                U.CreateBox($"LiftPlaqueBox_{b}", props, new Vector3(bx, 3.16f, 115.72f), new Vector3(2.35f, 0.44f, 0.14f), matDarkRecess, false, false);
                U.CreateDecalQuad($"LiftPlaqueFace_{b}", props, new Vector3(bx, 3.16f, 115.63f), Quaternion.identity, new Vector2(2.22f, 0.36f), matPlaque);
                // Subtle recessed alcove soffit light strip (emissive only, 0 lights!)
                U.CreateBox($"LiftAlcoveStrip_{b}", ceilings, new Vector3(bx, 3.48f, 114.6f), new Vector3(1.8f, 0.04f, 0.32f), matFluorOn, false, false);

                if (b == 3) continue; // Bay #4 (X=+4.8) is the REAL persistent Elevator!
                var fake = new GameObject($"FakeElevator_{b + 1}_{fakeCodes[b]}");
                fake.transform.SetParent(props, false);
                fake.transform.localPosition = new Vector3(bx, 0f, 115.80f);
                U.CreateBox("Facade_L", fake.transform, new Vector3(-1.08f, 1.25f, 0f), new Vector3(0.24f, 2.50f, 0.20f), matSteel, true, true);
                U.CreateBox("Facade_R", fake.transform, new Vector3( 1.08f, 1.25f, 0f), new Vector3(0.24f, 2.50f, 0.20f), matSteel, true, true);
                U.CreateBox("Facade_Top", fake.transform, new Vector3(0f, 2.48f, 0f), new Vector3(2.40f, 0.24f, 0.20f), matSteel, true, true);
                U.CreateBox("FakeDoor_L", fake.transform, new Vector3(-0.49f, 1.18f, 0.06f), new Vector3(0.96f, 2.36f, 0.08f), matSteel, true, true);
                U.CreateBox("FakeDoor_R", fake.transform, new Vector3( 0.49f, 1.18f, 0.06f), new Vector3(0.96f, 2.36f, 0.08f), matSteel, true, true);
                U.CreateBox("DeadLantern", fake.transform, new Vector3(0f, 2.75f, -0.06f), new Vector3(0.32f, 0.14f, 0.10f), matDarkRecess, false, false);
                var trig = fake.AddComponent<BoxCollider>();
                trig.isTrigger = true;
                trig.center = new Vector3(0f, 1.25f, -0.55f);
                trig.size = new Vector3(2.1f, 2.4f, 1.2f);
                var comp = fake.AddComponent<Act5FakeElevator>();
                comp.Configure(new Vector3(0f, 0.05f, 84f), 0f, fakeCodes[b]);
            }

            // Box-Projected ReflectionProbes (OnAwake -> 0.00ms/frame!) for glossy terrazzo & lift mirrors!
            U.AddBoxReflectionProbe(root.transform, "ReflProbe_MallAtrium", new Vector3(0f, 3.6f, 44f),  new Vector3(31f, 11f, 92f), new Color(0.76f, 0.72f, 0.72f), 256, 0.90f);
            U.AddBoxReflectionProbe(root.transform, "ReflProbe_MallLifts",  new Vector3(0f, 2.2f, 108f), new Vector3(31f, 10f, 24f), new Color(0.72f, 0.70f, 0.72f), 256, 1.00f);

            // SAME 7 shadowed lights as BEFORE (1 Dir + 4 Spots + 2 Switch LEDs = 7, ZERO new real-time lights!)
            U.AddAct5DirectionalSun(lights, "Mall_SkylightSun", Quaternion.Euler(52f, -24f, 0f), new Color(1.0f, 0.96f, 0.90f), 2.35f, 0.86f);
            U.AddSpot(lights, "Mall_PlazaSpot_W", new Vector3(-6f, 9.2f, 104f), Quaternion.Euler(90f, 0f, 0f), new Color(1.0f, 0.94f, 0.96f), 26f, 34f, 154f, 90f, hi);
            U.AddSpot(lights, "Mall_PlazaSpot_E", new Vector3( 6f, 9.2f, 104f), Quaternion.Euler(90f, 0f, 0f), new Color(0.92f, 0.98f, 1.00f), 26f, 34f, 154f, 90f, hi);

            U.AddFloorAmbienceAudio(root.transform, "F25_MallHumAudio", "Assets/_Project/Audio/SFX/SFX_Act5_WarehouseVent_671456.mp3", 0.22f);

            // Distant phantom elevator ding echoing randomly from the 4 fake lift bays (pure spatial audio!)
            var dingGo = new GameObject("F25_PhantomElevatorDingAudio");
            dingGo.transform.SetParent(root.transform, false);
            var dingComp = dingGo.AddComponent<Act5DistantLiftDingAudio>();
            var dingClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_ElevatorDing.wav");
            dingComp.Configure(dingClip, new[] {
                new Vector3(-9.6f, 2.2f, 114.5f),
                new Vector3(-4.8f, 2.2f, 114.5f),
                new Vector3( 0.0f, 2.2f, 114.5f),
                new Vector3( 9.6f, 2.2f, 114.5f),
            }, 0.25f, 9.5f, 16.5f);

            fir.SetReferences(allSwitches, new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Floor_25_DeadMall.prefab");
            Object.DestroyImmediate(root);

            var cfgPath = $"{CfgDir}/FloorConfig_Act5_F25.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(cfgPath) ?? ScriptableObject.CreateInstance<FloorConfigSO>();
            cfg.presetName = "Act5_F25 (Multi-Lift Dead Mall)";
            cfg.description = "Sun-bleached 1990s pastel dead mall wing with 5 identical elevators — 4 hallucination loops & 1 real exit.";
            cfg.walkSpeed = 3.5f; cfg.sprintSpeed = 6.0f; cfg.crouchSpeed = 1.9f;
            cfg.standHeight = 1.8f; cfg.standCameraY = 1.62f;
            cfg.ambientLitSky = new Color(0.44f, 0.42f, 0.43f); cfg.ambientLitEquator = new Color(0.34f, 0.32f, 0.33f); cfg.ambientLitGround = new Color(0.22f, 0.21f, 0.22f);
            cfg.ambientDarkSky = new Color(0.34f, 0.32f, 0.34f); cfg.ambientDarkEquator = new Color(0.26f, 0.24f, 0.26f); cfg.ambientDarkGround = new Color(0.16f, 0.15f, 0.16f);
            cfg.moonlightIntensity = 0f; cfg.flashlightIntensity = 36f; cfg.flashlightRange = 22f; cfg.flashlightSpotAngle = 60f;
            if (!AssetDatabase.Contains(cfg)) AssetDatabase.CreateAsset(cfg, cfgPath);
            EditorUtility.SetDirty(cfg);

            var defPath = $"{DefDir}/FloorDef_26_Floor25.asset";
            var def = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(defPath) ?? ScriptableObject.CreateInstance<FloorDefinitionSO>();
            def.floorId = "floor_25"; def.floorDisplayCode = "777"; def.floorTitle = "Floor 777 · Dead Mall";
            def.description = "Empty sunlit mall wing ending at 5 identical elevators; only one is real.";
            def.isSafeLobby = false; def.enableFog = false; def.preserveDaylightOnEscape = true; def.useFloorFogMode = false;
            def.outdoorFogMood = OutdoorFogMood.None;
            def.useIndoorDistanceFog = true; def.indoorFogColor = new Color(0.86f, 0.83f, 0.85f, 1f); def.indoorFogDensity = 0.0042f;
            def.postFilterPreset = FloorPostFilterPreset.DeadMallPastel;
            def.hidePersistentElevator = false; def.useRelocatingElevator = true; def.elevatorHasEntryAnchor = true;
            def.elevatorEntryWorldPos = new Vector3(0f, 0f, -1.50f); def.elevatorEntryWorldYaw = -90f;
            def.elevatorExitWorldPos = new Vector3(4.8f, 0f, 117.50f); def.elevatorExitWorldYaw = 90f;
            def.useWildcardQuestionPanel = true; def.floorConfig = cfg; def.layoutPrefab = prefab;
            def.panelButtonLabel = "777"; def.hiddenUntilUnlocked = true;
            def.overrideSpawnPoint = true; def.spawnWorldPosition = new Vector3(0f, 0.05f, 2.5f); def.spawnYaw = 0f;
            def.watcherMode = WatcherMode.None;
            if (!AssetDatabase.Contains(def)) AssetDatabase.CreateAsset(def, defPath);
            EditorUtility.SetDirty(def);
            return def;
        }

        // =====================================================================
        // FLOOR 26 (666) — ENDLESS RED WAITING ROOM (POLISHED)
        // High-craft CC0 PBR hotel horror: dark veined Marble012 floor (with box-projected
        // ReflectionProbes killing the skybox glare!), Wood066 mahogany wainscoting & coffered
        // ceiling beams, aged oxblood Plaster007 walls with grime/crack decals, Fabric030
        // crimson velvet tufted sofas & wall tapestries, antique brass & warm ivory trim
        // contrast, crisp circular glowing backward clocks, and disturbingly neat waiting props!
        // =====================================================================
        public static FloorDefinitionSO BuildFloor26CrimsonWaiting()
        {
            U.EnsureSharedSwitchAssets();
            U.ConfigurePolishTextureImporters();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            string marbDir = $"{U.PolishTexDir}/Marble012";
            string plasDir = $"{U.PolishTexDir}/Plaster007";
            string woodDir = $"{U.PolishTexDir}/Wood066";
            string fabDir  = $"{U.PolishTexDir}/Fabric030";
            string metDir  = "Assets/_Project/Textures/PBR/Metal032";

            // Rich tonal value hierarchy: obsidian-burgundy marble + dark espresso mahogany + deep aged oxblood plaster + scarlet velvet + warm ivory & antique brass contrast!
            var matCrimsonWall = U.MakeMat($"{U.MatDir}/Mat_F26_CrimsonWallpaper.mat", lit, new Color(0.46f, 0.11f, 0.12f), 0.16f, 0f,
                $"{plasDir}/Plaster007_1K-JPG_Color.jpg", $"{plasDir}/Plaster007_1K-JPG_NormalGL.jpg", Vector2.one, 0.85f, $"{plasDir}/Plaster007_1K-JPG_AmbientOcclusion.jpg");
            var matObsidianFloor = U.MakeMat($"{U.MatDir}/Mat_F26_ObsidianMarble.mat", lit, new Color(0.32f, 0.13f, 0.14f), 0.34f, 0.04f,
                $"{marbDir}/Marble012_1K-JPG_Color.jpg", $"{marbDir}/Marble012_1K-JPG_NormalGL.jpg", Vector2.one, 0.72f);
            matObsidianFloor.SetFloat("_EnvironmentReflections", 0.28f);
            EditorUtility.SetDirty(matObsidianFloor);
            var matRunnerCarpet = U.MakeMat($"{U.MatDir}/Mat_F26_RunnerCarpet.mat", lit, new Color(0.38f, 0.06f, 0.08f), 0.08f, 0f,
                $"{fabDir}/Fabric030_1K-JPG_Color.jpg", $"{fabDir}/Fabric030_1K-JPG_NormalGL.jpg", Vector2.one, 0.85f, $"{fabDir}/Fabric030_1K-JPG_AmbientOcclusion.jpg");
            var matVelvet = U.MakeMat($"{U.MatDir}/Mat_F26_ScarletVelvet.mat", lit, new Color(0.54f, 0.08f, 0.11f), 0.10f, 0f,
                $"{fabDir}/Fabric030_1K-JPG_Color.jpg", $"{fabDir}/Fabric030_1K-JPG_NormalGL.jpg", Vector2.one, 0.90f, $"{fabDir}/Fabric030_1K-JPG_AmbientOcclusion.jpg");
            var matDarkWood = U.MakeMat($"{U.MatDir}/Mat_F26_DarkMahogany.mat", lit, new Color(0.28f, 0.14f, 0.11f), 0.34f, 0.04f,
                $"{woodDir}/Wood066_1K-JPG_Color.jpg", $"{woodDir}/Wood066_1K-JPG_NormalGL.jpg", Vector2.one, 0.72f);
            var matCeilingWood = U.MakeMat($"{U.MatDir}/Mat_F26_BlackenedWood.mat", lit, new Color(0.16f, 0.09f, 0.08f), 0.24f, 0.02f,
                $"{woodDir}/Wood066_1K-JPG_Color.jpg", $"{woodDir}/Wood066_1K-JPG_NormalGL.jpg", Vector2.one, 0.65f);
            var matBrass = U.MakeMat($"{U.MatDir}/Mat_F26_AntiqueBrass.mat", lit, ArtPalette.ElevatorBrassTrim, 0.62f, 0.84f,
                $"{metDir}/Metal032_Color.jpg", $"{metDir}/Metal032_NormalGL.jpg", Vector2.one, 0.45f);
            var matIvoryTrim = U.MakeMat($"{U.MatDir}/Mat_F26_IvoryTrim.mat", lit, new Color(0.76f, 0.70f, 0.60f), 0.22f, 0f,
                $"{plasDir}/Plaster007_1K-JPG_Color.jpg", $"{plasDir}/Plaster007_1K-JPG_NormalGL.jpg", Vector2.one, 0.35f);
            var matDarkCanvas = U.MakeMat($"{U.MatDir}/Mat_F26_BlankCanvas.mat", lit, new Color(0.10f, 0.05f, 0.06f), 0.14f, 0f,
                $"{fabDir}/Fabric030_1K-JPG_Color.jpg", $"{fabDir}/Fabric030_1K-JPG_NormalGL.jpg", Vector2.one, 0.55f);
            var matMirror = U.MakeMirrorMat($"{U.MatDir}/Mat_F26_WallMirror.mat", lit);
            var matCrimsonNeon = U.MakeEmissiveMat($"{U.MatDir}/Mat_F26_CrimsonNeon.mat", lit, new Color(1.0f, 0.20f, 0.18f), new Color(1.0f, 0.14f, 0.14f) * 2.5f);
            var matLampShade = U.MakeEmissiveMat($"{U.MatDir}/Mat_F26_LampShadeGlow.mat", lit, new Color(0.95f, 0.82f, 0.58f), new Color(0.95f, 0.72f, 0.42f) * 1.35f);
            var matClockHand = U.MakeMat($"{U.MatDir}/Mat_F26_ClockHand.mat", lit, new Color(0.05f, 0.04f, 0.04f), 0.45f, 0.50f);
            var matNote = U.MakeMat($"{U.MatDir}/Mat_F26_Note.mat", lit, new Color(0.92f, 0.88f, 0.78f), 0.08f, 0f);
            var matDeadFlash = U.MakeMat($"{U.MatDir}/Mat_F26_DeadFlash.mat", lit, new Color(0.22f, 0.24f, 0.26f), 0.35f, 0.35f);

            // Procedural Grime / Aged Water-Stain & Plaster-Crack Decal (true alpha transparency — zero square borders!)
            var texGrime = U.EnsureProceduralSignTexture("Tex_F26_WallGrimeCrack.png", 256, 256, t =>
            {
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        float nx = (x - 128f) / 118f;
                        float ny = (y - 128f) / 118f;
                        float d = Mathf.Sqrt(nx * nx + ny * ny);
                        float blotch = Mathf.Clamp01(1f - Mathf.SmoothStep(0.35f, 1.0f, d)) * 0.42f;
                        float n = Mathf.PerlinNoise(x * 0.045f + 3.1f, y * 0.045f + 7.4f);
                        float a = Mathf.Clamp01(blotch * (0.55f + 0.75f * n));
                        t.SetPixel(x, y, new Color(0.08f, 0.02f, 0.02f, a));
                    }
                Color crk = new Color(0.04f, 0.01f, 0.01f, 0.65f);
                U.DrawLine(t, 124, 215, 134, 165, 2, crk);
                U.DrawLine(t, 134, 165, 118, 112, 2, crk);
                U.DrawLine(t, 118, 112, 130,  58, 2, crk);
            }, alphaTransparent: true);
            var matGrimeDecal = U.MakeTransparentDecalMat($"{U.MatDir}/Mat_F26_WallGrimeDecal.mat", lit, Color.white, texGrime, 0.0f, 0f);

            // Procedural REVERSED Circular Clock Dial (warm luminous antique parchment!)
            var texClock = U.EnsureProceduralSignTexture("Tex_F26_BackwardClockDial.png", 512, 512, t =>
            {
                U.FillRect(t, 0, 0, 512, 512, new Color(0.95f, 0.90f, 0.78f, 1f));
                Color ink = new Color(0.10f, 0.04f, 0.04f, 1f);
                Color red = new Color(0.66f, 0.08f, 0.08f, 1f);
                U.DrawCircle(t, 256, 256, 242, ink, false, 12);
                U.DrawCircle(t, 256, 256, 222, red, false, 5);
                for (int h = 0; h < 12; h++)
                {
                    float a = (h / 12f) * Mathf.PI * 2f;
                    int x0 = 256 + Mathf.RoundToInt(Mathf.Sin(a) * 182);
                    int y0 = 256 + Mathf.RoundToInt(Mathf.Cos(a) * 182);
                    int x1 = 256 + Mathf.RoundToInt(Mathf.Sin(a) * 214);
                    int y1 = 256 + Mathf.RoundToInt(Mathf.Cos(a) * 214);
                    U.DrawLine(t, x0, y0, x1, y1, (h % 3 == 0) ? 10 : 5, (h % 3 == 0) ? red : ink);
                }
                U.DrawPixelText(t, "12", 232, 396, 4, red);
                U.DrawPixelText(t, "3",  76,  242, 5, red);  // REVERSED! 3 is on the LEFT!
                U.DrawPixelText(t, "9",  406, 242, 5, red);  // REVERSED! 9 is on the RIGHT!
                U.DrawPixelText(t, "6",  244, 74,  5, red);
            });
            var matClockDial = U.MakeEmissiveMat($"{U.MatDir}/Mat_F26_ClockDial.mat", lit, Color.white, new Color(1.00f, 0.90f, 0.72f) * 1.45f, texClock);

            var root = new GameObject("Floor_26_CrimsonWaiting");
            var fir = root.AddComponent<FloorInstanceRoot>();
            var floors = U.MakeChild(root.transform, "Geometry/Floors");
            var walls = U.MakeChild(root.transform, "Geometry/Walls");
            var ceilings = U.MakeChild(root.transform, "Geometry/Ceilings");
            var props = U.MakeChild(root.transform, "Props");
            var lights = U.MakeChild(root.transform, "Lights");
            var switchesRoot = U.MakeChild(root.transform, "LightSwitches");
            var zonesRoot = U.MakeChild(root.transform, "LightZones");

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.position = new Vector3(0f, 0.05f, 2.5f);
            spawn.rotation = Quaternion.identity;

            const float HallH = 5.4f;
            const float HalfW = 5.2f;

            // Uniform-texel dark veined marble floor + plush burgundy carpet runner + coffered mahogany ceiling!
            U.CreateTiledBox("FloorSlab_Crimson", floors, new Vector3(0f, -0.25f, 56f), new Vector3(17.5f, 0.50f, 114f), matObsidianFloor, 0.40f, true, true);
            U.CreateTiledBox("CarpetRunner_S", props, new Vector3(0f, 0.008f, 22f), new Vector3(2.4f, 0.016f, 41f), matRunnerCarpet, 1.0f, false, false);
            U.CreateTiledBox("CarpetRunner_N", props, new Vector3(0f, 0.008f, 90f), new Vector3(2.4f, 0.016f, 41f), matRunnerCarpet, 1.0f, false, false);
            U.CreateBox("CarpetBorder_SL", props, new Vector3(-1.24f, 0.010f, 22f), new Vector3(0.08f, 0.016f, 41f), matBrass, false, false);
            U.CreateBox("CarpetBorder_SR", props, new Vector3( 1.24f, 0.010f, 22f), new Vector3(0.08f, 0.016f, 41f), matBrass, false, false);
            U.CreateBox("CarpetBorder_NL", props, new Vector3(-1.24f, 0.010f, 90f), new Vector3(0.08f, 0.016f, 41f), matBrass, false, false);
            U.CreateBox("CarpetBorder_NR", props, new Vector3( 1.24f, 0.010f, 90f), new Vector3(0.08f, 0.016f, 41f), matBrass, false, false);
            U.CreateTiledBox("CeilingSlab_Crimson", ceilings, new Vector3(0f, HallH + 0.25f, 56f), new Vector3(17.5f, 0.50f, 114f), matCeilingWood, 0.35f, true, true);

            // Uniform-texel perimeter walls (South corridor, Rotunda, North corridor)
            U.AddTiledWallZ(walls, "Wall_CrimS_W", -HalfW, 0f, 44f, 0f, HallH, matCrimsonWall, 0.40f);
            U.AddTiledWallZ(walls, "Wall_CrimS_E",  HalfW, 0f, 44f, 0f, HallH, matCrimsonWall, 0.40f);
            U.AddTiledWallX(walls, "Wall_RotundaS_W", -8.4f, -HalfW, 44f, 0f, HallH, matCrimsonWall, 0.40f);
            U.AddTiledWallX(walls, "Wall_RotundaS_E",  HalfW,  8.4f, 44f, 0f, HallH, matCrimsonWall, 0.40f);
            U.AddTiledWallZ(walls, "Wall_Rotunda_W", -8.4f, 44f, 68f, 0f, HallH, matCrimsonWall, 0.40f);
            U.AddTiledWallZ(walls, "Wall_Rotunda_E",  8.4f, 44f, 68f, 0f, HallH, matCrimsonWall, 0.40f);
            U.AddTiledWallX(walls, "Wall_RotundaN_W", -8.4f, -HalfW, 68f, 0f, HallH, matCrimsonWall, 0.40f);
            U.AddTiledWallX(walls, "Wall_RotundaN_E",  HalfW,  8.4f, 68f, 0f, HallH, matCrimsonWall, 0.40f);
            U.AddTiledWallZ(walls, "Wall_CrimN_W", -HalfW, 68f, 112f, 0f, HallH, matCrimsonWall, 0.40f);
            U.AddTiledWallZ(walls, "Wall_CrimN_E",  HalfW, 68f, 112f, 0f, HallH, matCrimsonWall, 0.40f);

            // Entry & Exit Elevator pockets (Patch #2!)
            U.AddTiledElevatorPocketAlongZ(walls, "EntryS", -HalfW, HalfW, 0f, 0.0f, 0f, HallH, matCrimsonWall, matBrass, props, createEntryPlug: true, 0.40f);
            U.AddTiledElevatorPocketAlongZ(walls, "ExitN",  -HalfW, HalfW, 0f, 112.0f, 0f, HallH, matCrimsonWall, matBrass, props, createEntryPlug: false, 0.40f);

            // --- ARCHITECTURAL TRIM: MAHOGANY WAINSCOTING, BRASS CHAIR RAILS, IVORY CORNICE & COFFERED BEAMS ---
            // Keep exact clearance around Switch #1 (-5.062, 1.25, 31.0) & Switch #2 (+5.062, 1.25, 87.0) so switches sit flush on Wall_CrimS_W/N_E!
            void AddWainscotRunZ(string tag, float xWall, float inwardSign, float z0, float z1)
            {
                float len = Mathf.Max(0.2f, z1 - z0);
                float zm = (z0 + z1) * 0.5f;
                float wx = xWall + inwardSign * 0.165f;
                U.CreateTiledBox($"Wainscot_{tag}", props, new Vector3(wx, 0.62f, zm), new Vector3(0.05f, 1.24f, len), matDarkWood, 0.6f, false, true);
                U.CreateBox($"ChairRail_{tag}", props, new Vector3(wx + inwardSign * 0.02f, 1.28f, zm), new Vector3(0.08f, 0.08f, len), matBrass, false, false);
                U.CreateBox($"Baseboard_{tag}", props, new Vector3(wx + inwardSign * 0.02f, 0.08f, zm), new Vector3(0.08f, 0.16f, len), matCeilingWood, false, false);
                U.CreateTiledBox($"Cornice_{tag}", props, new Vector3(wx + inwardSign * 0.04f, HallH - 0.14f, zm), new Vector3(0.14f, 0.24f, len), matIvoryTrim, 0.5f, false, false);
            }
            // Split West South wainscoting cleanly around Switch #1 at Z=31.0 (gap Z=30.0..32.0)!
            AddWainscotRunZ("SW_A", -HalfW,  1f, 0.5f, 30.0f);
            AddWainscotRunZ("SW_B", -HalfW,  1f, 32.0f, 43.5f);
            AddWainscotRunZ("SE",    HalfW, -1f, 0.5f, 43.5f);
            AddWainscotRunZ("RotW", -8.4f,   1f, 44.5f, 67.5f);
            AddWainscotRunZ("RotE",  8.4f,  -1f, 44.5f, 67.5f);
            AddWainscotRunZ("NW",   -HalfW,  1f, 68.5f, 111.5f);
            // Split East North wainscoting cleanly around Switch #2 at Z=87.0 (gap Z=86.0..88.0)!
            AddWainscotRunZ("NE_A",  HalfW, -1f, 68.5f, 86.0f);
            AddWainscotRunZ("NE_B",  HalfW, -1f, 88.0f, 111.5f);

            // Coffered mahogany ceiling beams & vertical wall pilasters every 7m for crisp depth rhythm!
            for (int bz = 7; bz <= 105; bz += 7)
            {
                bool inRot = (bz >= 44 && bz <= 68);
                float spanW = inRot ? 16.6f : (HalfW * 2f - 0.1f);
                float wallX = inRot ? 8.20f : (HalfW - 0.20f);
                U.CreateTiledBox($"CeilBeam_{bz}", ceilings, new Vector3(0f, HallH - 0.24f, bz), new Vector3(spanW, 0.44f, 0.36f), matCeilingWood, 0.5f, false, true);
                U.CreateBox($"CeilBeamTrim_{bz}", ceilings, new Vector3(0f, HallH - 0.47f, bz), new Vector3(spanW, 0.04f, 0.40f), matBrass, false, false);
                // Keep pilasters away from switches (Z=31, Z=87) & impossible doors (Z=18, 34, 84)
                if (Mathf.Abs(bz - 31) > 2 && Mathf.Abs(bz - 87) > 2 && Mathf.Abs(bz - 18) > 2)
                {
                    U.CreateTiledBox($"Pilaster_W_{bz}", props, new Vector3(-wallX, HallH * 0.5f, bz), new Vector3(0.24f, HallH, 0.34f), matDarkWood, 0.55f, false, true);
                    U.CreateTiledBox($"Pilaster_E_{bz}", props, new Vector3( wallX, HallH * 0.5f, bz), new Vector3(0.24f, HallH, 0.34f), matDarkWood, 0.55f, false, true);
                }
            }

            // Subtle grime / plaster-crack wall variation decals along the hall & Rotunda
            for (int gz = 9; gz <= 103; gz += 11)
            {
                bool inRot = (gz >= 45 && gz <= 67);
                float wx = inRot ? 8.23f : (HalfW - 0.16f);
                float side = (gz % 2 == 0) ? -1f : 1f;
                U.CreateDecalQuad($"WallGrime_{gz}", props, new Vector3(side * wx, 2.35f + (gz % 3) * 0.35f, gz),
                    Quaternion.Euler(0f, side < 0f ? -90f : 90f, 0f), new Vector2(2.6f, 2.4f), matGrimeDecal);
            }

            // --- PLUSH SCARLET VELVET SEATING + NEAT DISTURBING WAITING ROOM PROPS ---
            for (int bz = 10; bz <= 100; bz += 14)
            {
                if (bz >= 44 && bz <= 68) continue;
                foreach (float sx in new[] { -4.22f, 4.22f })
                {
                    float faceYaw = sx < 0f ? 90f : -90f;
                    // Real Blender V2 tufted lounge sofa wrapped in CC0 Fabric030 scarlet velvet!
                    U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_LoungeSofa_V2.fbx", $"VelvetSofa_{bz}_{sx:F0}",
                        new Vector3(sx, 0f, bz), faceYaw, 1.12f, matVelvet, true);
                    // Neat mahogany side table + rotary desk phone / paper stack / warm brass desk lamp beside every other sofa!
                    float tableZ = bz + 2.45f;
                    if (Mathf.Abs(tableZ - 31f) > 1.8f && Mathf.Abs(tableZ - 87f) > 1.8f && tableZ < 103f)
                    {
                        U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_CoffeeTable_V2.fbx", $"SideTable_{bz}_{sx:F0}",
                            new Vector3(sx, 0f, tableZ), faceYaw, 0.72f, matDarkWood, true);
                        if (((bz + (sx > 0 ? 1 : 0)) % 2) == 0)
                        {
                            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_DeskLamp_V2.fbx", $"SideLamp_{bz}_{sx:F0}",
                                new Vector3(sx, 0.45f, tableZ - 0.14f), faceYaw + 18f, 1.0f, matBrass, false);
                            // Subtle warm emissive lampshade bulb (ZERO extra Spot lights!)
                            U.CreateCylinder($"LampGlow_{bz}_{sx:F0}", props, new Vector3(sx, 0.80f, tableZ - 0.14f), 0.10f, 0.16f, matLampShade, false, false);
                            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_PaperStack_V2.fbx", $"SidePapers_{bz}_{sx:F0}",
                                new Vector3(sx, 0.45f, tableZ + 0.18f), faceYaw - 6f, 1.0f, null, false);
                        }
                        else
                        {
                            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_DeskPhone_V2.fbx", $"SidePhone_{bz}_{sx:F0}",
                                new Vector3(sx, 0.45f, tableZ), faceYaw + 8f, 1.15f, null, false);
                        }
                    }
                }
            }

            // Framed dark blank canvases, gilded mirrors & velvet wall tapestries alternating along walls
            foreach (float fz in new[] { 16f, 26f, 38f, 74f, 84f, 96f })
            {
                bool isMirror = (fz == 26f || fz == 74f);
                float side = (fz == 16f || fz == 38f || fz == 84f) ? 1f : -1f;
                float fx = side * (HalfW - 0.17f);
                float tilt = (fz == 38f || fz == 96f) ? 7f : 0f; // subtly crooked frames!
                var fr = new GameObject($"GildedFrame_{fz:F0}").transform;
                fr.SetParent(props, false);
                fr.localPosition = new Vector3(fx, 2.85f, fz);
                fr.localRotation = Quaternion.Euler(tilt, 0f, 0f);
                U.CreateBox("OuterGold", fr, Vector3.zero, new Vector3(0.08f, 1.95f, 1.45f), matBrass, false, true);
                U.CreateBox("InnerArt",  fr, new Vector3(-side * 0.03f, 0f, 0f), new Vector3(0.04f, 1.72f, 1.22f), isMirror ? matMirror : matDarkCanvas, false, false);
            }

            // Orderly Antique Brass Velvet Stanchions framing the Rotunda & Exit threshold
            void AddStanchionPair(string tag, float zPos, float xDist)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    U.CreateCylinder($"StanchBase_{tag}_{s:F0}", props, new Vector3(s * xDist, 0.04f, zPos), 0.18f, 0.08f, matBrass, false, true);
                    U.CreateCylinder($"StanchPost_{tag}_{s:F0}", props, new Vector3(s * xDist, 0.52f, zPos), 0.035f, 0.96f, matBrass, false, true);
                    U.CreateCylinder($"StanchFinial_{tag}_{s:F0}", props, new Vector3(s * xDist, 1.02f, zPos), 0.055f, 0.08f, matBrass, false, false);
                }
            }
            AddStanchionPair("RotS", 44.2f, 3.2f);
            AddStanchionPair("RotN", 67.8f, 3.2f);
            AddStanchionPair("Exit", 104.5f, 2.6f);

            // Empty coat racks & dark withered potted plants in eerie neat symmetry
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_CoatRack_V2.fbx", "CoatRack_S1", new Vector3(-4.4f, 0f, 15.8f), 25f, 1.05f, matDarkWood, true);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_CoatRack_V2.fbx", "CoatRack_N1", new Vector3( 4.4f, 0f, 82.0f), -40f, 1.05f, matDarkWood, true);
            foreach (var pp in new[] { new Vector2(-7.2f, 46.2f), new Vector2(7.2f, 46.2f), new Vector2(-7.2f, 65.8f), new Vector2(7.2f, 65.8f) })
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_PottedPlant_V2.fbx", $"RotundaPlant_{pp.x:F0}_{pp.y:F0}", new Vector3(pp.x, 0f, pp.y), pp.x * 15f, 1.25f, null, true);

            // --- DETAILED IMPOSSIBLE MAHOGANY DOORS (GIANT 4.8m, TINY 0.84m, SIDEWAYS & UPSIDE-DOWN!) ---
            void BuildDetailedImpossibleDoor(string n, Vector3 pos, Vector3 sz, float sideSign, bool hasKnob, Vector3 knobOff)
            {
                U.CreateTiledBox($"{n}_Frame", props, pos, new Vector3(sz.x, sz.y + 0.18f, sz.z + 0.18f), matBrass, 0.8f, false, true);
                U.CreateTiledBox($"{n}_Leaf",  props, pos + new Vector3(-sideSign * 0.03f, 0f, 0f), sz, matDarkWood, 0.7f, false, true);
                U.CreateTiledBox($"{n}_Inset", props, pos + new Vector3(-sideSign * 0.06f, 0f, 0f), new Vector3(0.04f, sz.y * 0.74f, sz.z * 0.68f), matCeilingWood, 0.7f, false, false);
                if (hasKnob)
                    U.CreateBox($"{n}_Knob", props, pos + knobOff, new Vector3(0.12f, 0.12f, 0.12f), matBrass, false, false);
            }
            BuildDetailedImpossibleDoor("GiantImpossibleDoor", new Vector3(-HalfW + 0.18f, 2.40f, 18.0f), new Vector3(0.10f, 4.70f, 2.30f), -1f, true, new Vector3(0.12f, -0.10f, 0.90f));
            BuildDetailedImpossibleDoor("TinyImpossibleDoor",  new Vector3(-HalfW + 0.18f, 0.44f, 20.6f), new Vector3(0.10f, 0.82f, 0.44f), -1f, true, new Vector3(0.08f, -0.02f, 0.14f));
            BuildDetailedImpossibleDoor("SidewaysUpperDoor_E", new Vector3( HalfW - 0.18f, 3.85f, 34.0f), new Vector3(0.10f, 1.32f, 2.30f),  1f, true, new Vector3(-0.08f, -0.42f, 0.0f));
            BuildDetailedImpossibleDoor("UpsideDownDoor_W",    new Vector3(-HalfW + 0.18f, 3.95f, 84.0f), new Vector3(0.10f, 2.15f, 1.22f), -1f, true, new Vector3(0.08f, 0.15f, -0.45f));

            // --- 14 BACKWARD-TICKING CLOCKS + TWO COLOSSAL 3.4m ROTUNDA CLOCKS (CRISP CIRCULAR DIALS!) ---
            int clkIdx = 0;
            for (int cz = 12; cz <= 102; cz += 15)
            {
                if (cz >= 44 && cz <= 68) continue;
                U.CreateBackwardClock($"BackwardClock_W_{clkIdx++}", props, new Vector3(-HalfW + 0.22f, 3.00f, cz), -90f, 1.35f, matBrass, matClockDial, matClockHand, 1.8f, cz * 3.7f);
                U.CreateBackwardClock($"BackwardClock_E_{clkIdx++}", props, new Vector3( HalfW - 0.22f, 3.00f, cz),  90f, 1.35f, matBrass, matClockDial, matClockHand, 1.8f, cz * 5.1f);
            }
            U.CreateBackwardClock("GiantRotundaClock_W", props, new Vector3(-8.12f, 2.95f, 56f), -90f, 3.4f, matBrass, matClockDial, matClockHand, 2.4f, 12f);
            U.CreateBackwardClock("GiantRotundaClock_E", props, new Vector3( 8.12f, 2.95f, 56f),  90f, 3.4f, matBrass, matClockDial, matClockHand, 2.4f, 48f);

            // Rotunda Center Desk surrounded by 6 silent swivel chairs + dark mahogany rug medallion underneath!
            U.CreateCylinder("RotundaRugMedallion", props, new Vector3(0f, 0.008f, 56f), 5.4f, 0.016f, matRunnerCarpet, false, false);
            U.CreateCylinder("RotundaRugBrassRim",  props, new Vector3(0f, 0.006f, 56f), 5.52f, 0.014f, matBrass, false, false);
            U.SpawnGuardTraceDesk(props, "Rotunda_CenterDesk", new Vector3(0f, 0.016f, 56f), 180f, matNote, matDeadFlash);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_DeskPhone_V2.fbx", "RotundaDeskPhone", new Vector3(-0.36f, 0.77f, 56.12f), 195f, 1.05f, null, false);
            for (int c = 0; c < 6; c++)
            {
                float a = (c / 6f) * Mathf.PI * 2f;
                Vector3 cp = new Vector3(Mathf.Cos(a) * 4.4f, 0.016f, 56f + Mathf.Sin(a) * 4.4f);
                U.SpawnProp(props, "Prop_OfficeChair", $"WaitingChair_{c}", cp, Mathf.Atan2(-cp.x, 56f - cp.z) * Mathf.Rad2Deg);
            }

            // ROARING CRIMSON NEON TUBES grouped into 2 Switch Zones (same gameplay!)
            var neonGroup1 = new List<Renderer>();
            var neonGroup2 = new List<Renderer>();
            for (int nz = 8; nz <= 104; nz += 12)
            {
                var tube = U.CreateBox($"CrimsonNeonTube_{nz}", ceilings, new Vector3(0f, HallH - 0.14f, nz), new Vector3(5.6f, 0.10f, 0.14f), matCrimsonNeon, false, false);
                if (nz < 56) neonGroup1.Add(tube.GetComponent<Renderer>());
                else neonGroup2.Add(tube.GetComponent<Renderer>());
            }

            // Box-Projected ReflectionProbes (OnAwake -> 0.00ms/frame!) — KILLS ugly blue skybox glare on marble!
            U.AddBoxReflectionProbe(root.transform, "ReflProbe_CrimsonS", new Vector3(0f, 2.4f, 28f), new Vector3(18f, 6.2f, 64f), new Color(0.10f, 0.02f, 0.03f), 256, 0.82f);
            U.AddBoxReflectionProbe(root.transform, "ReflProbe_CrimsonN", new Vector3(0f, 2.4f, 84f), new Vector3(18f, 6.2f, 64f), new Color(0.10f, 0.02f, 0.03f), 256, 0.82f);

            int hi = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
            int md = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            var allSwitches = new List<LightSwitch>();
            var crimsonCol = new Color(1.0f, 0.28f, 0.24f); // nuanced blood-crimson, not neon flat red!

            // SAME 8 shadowed Spots as BEFORE (ZERO new real-time lights, EXACT Patch #6 switches!)
            var extraS1 = new List<Light> { U.AddSpot(zonesRoot, "CrimsonGlow_S1", new Vector3(0f, 4.9f, 16f), Quaternion.Euler(90f, 0f, 0f), crimsonCol, 185f, 34f, 152f, 88f, md) };
            allSwitches.Add(U.BuildWallSwitchZone(zonesRoot, switchesRoot, "South Neon Bank",
                new Vector3(-HalfW + 0.138f, 1.25f, 31.0f), Vector3.right, extraS1, neonGroup1,
                new Vector3(0f, 4.9f, 34f), crimsonCol, 195f, 34f, hi, 152f, 88f));

            var extraS2 = new List<Light> { U.AddSpot(zonesRoot, "CrimsonGlow_N1", new Vector3(0f, 4.9f, 70f), Quaternion.Euler(90f, 0f, 0f), crimsonCol, 185f, 34f, 152f, 88f, md) };
            allSwitches.Add(U.BuildWallSwitchZone(zonesRoot, switchesRoot, "North Neon Bank",
                new Vector3(HalfW - 0.138f, 1.25f, 87.0f), Vector3.left, extraS2, neonGroup2,
                new Vector3(0f, 4.9f, 92f), crimsonCol, 195f, 34f, hi, 152f, 88f));

            U.AddSpot(lights, "Rotunda_DeskSpot", new Vector3(0f, 5.0f, 56f), Quaternion.Euler(90f, 0f, 0f), ArtPalette.LightElevatorCabin, 175f, 30f, 144f, 80f, hi);
            U.AddSpot(lights, "Crimson_ExitWarm", new Vector3(0f, 4.8f, 108f), Quaternion.Euler(90f, 0f, 0f), ArtPalette.LightElevatorCabin, 120f, 24f, 144f, 80f, md);

            var roarSrc = U.AddFloorAmbienceAudio(root.transform, "F26_CrimsonNeonRoar", "Assets/_Project/Audio/SFX/SFX_Act5_FluorescentHum_119838.mp3", 0.42f);
            var hush = root.AddComponent<Act5CrimsonHushController>();
            hush.Configure(roarSrc, 0.42f);

            fir.SetReferences(allSwitches, new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Floor_26_CrimsonWaiting.prefab");
            Object.DestroyImmediate(root);

            var cfgPath = $"{CfgDir}/FloorConfig_Act5_F26.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(cfgPath) ?? ScriptableObject.CreateInstance<FloorConfigSO>();
            cfg.presetName = "Act5_F26 (Endless Red Waiting Room)";
            cfg.description = "Surreal crimson hotel waiting hall with backward-ticking clocks; flipping switches silences the neon roar into hush.";
            cfg.walkSpeed = 3.5f; cfg.sprintSpeed = 6.0f; cfg.crouchSpeed = 1.9f;
            cfg.standHeight = 1.8f; cfg.standCameraY = 1.62f;
            cfg.ambientLitSky = new Color(0.24f, 0.08f, 0.08f); cfg.ambientLitEquator = new Color(0.18f, 0.06f, 0.06f); cfg.ambientLitGround = new Color(0.10f, 0.04f, 0.04f);
            cfg.ambientDarkSky = new Color(0.08f, 0.05f, 0.05f); cfg.ambientDarkEquator = new Color(0.05f, 0.03f, 0.03f); cfg.ambientDarkGround = new Color(0.03f, 0.02f, 0.02f);
            cfg.moonlightIntensity = 0f; cfg.flashlightIntensity = 38f; cfg.flashlightRange = 24f; cfg.flashlightSpotAngle = 60f;
            if (!AssetDatabase.Contains(cfg)) AssetDatabase.CreateAsset(cfg, cfgPath);
            EditorUtility.SetDirty(cfg);

            var defPath = $"{DefDir}/FloorDef_27_Floor26.asset";
            var def = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(defPath) ?? ScriptableObject.CreateInstance<FloorDefinitionSO>();
            def.floorId = "floor_26"; def.floorDisplayCode = "666"; def.floorTitle = "Floor 666 · Red Waiting Room";
            def.description = "Crimson waiting room lined with clocks ticking backward; silence the neon roar to reach the quiet lift.";
            def.isSafeLobby = false; def.enableFog = false; def.preserveDaylightOnEscape = true; def.useFloorFogMode = false;
            def.outdoorFogMood = OutdoorFogMood.None;
            def.useIndoorDistanceFog = true; def.indoorFogColor = new Color(0.18f, 0.03f, 0.04f, 1f); def.indoorFogDensity = 0.0085f;
            def.postFilterPreset = FloorPostFilterPreset.CrimsonWaitingRoom;
            def.hidePersistentElevator = false; def.useRelocatingElevator = true; def.elevatorHasEntryAnchor = true;
            def.elevatorEntryWorldPos = new Vector3(0f, 0f, -1.50f); def.elevatorEntryWorldYaw = -90f;
            def.elevatorExitWorldPos = new Vector3(0f, 0f, 113.50f); def.elevatorExitWorldYaw = 90f;
            def.useWildcardQuestionPanel = true; def.floorConfig = cfg; def.layoutPrefab = prefab;
            def.panelButtonLabel = "666"; def.hiddenUntilUnlocked = true;
            def.overrideSpawnPoint = true; def.spawnWorldPosition = new Vector3(0f, 0.05f, 2.5f); def.spawnYaw = 0f;
            def.watcherMode = WatcherMode.None;
            if (!AssetDatabase.Contains(def)) AssetDatabase.CreateAsset(def, defPath);
            EditorUtility.SetDirty(def);
            return def;
        }

        // =====================================================================
        // FLOOR 27 (000) — INFINITE KEYCARD HALL · ACT 5 CLOSER (Option B + Idea #10!)
        // Blinding minimalist pure-white museum atrium bathed in 1 Directional Sun through
        // tall vertical light slits: 40-meter unbroken white desk holding 12 identical
        // night-guard badges, 12 mugs, 12 dead flashlights & 12 pulled-out swivel chairs,
        // 6 glass relic vitrines from past Act 5 realms, stark warning wall ("DO NOT TURN IT
        // OFF NEXT TIME."), and 1 lone tempting switch right beside the Exit Lift!
        // =====================================================================
        public static FloorDefinitionSO BuildFloor27KeycardHall()
        {
            U.EnsureSharedSwitchAssets();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var matPureWhite = U.MakeMat($"{U.MatDir}/Mat_F27_PureWhiteWall.mat", lit, new Color(0.95f, 0.96f, 0.97f), 0.14f, 0f);
            var matWhiteMarble = U.MakeMat($"{U.MatDir}/Mat_F27_WhiteMarble.mat", lit, new Color(0.92f, 0.93f, 0.95f), 0.58f, 0.04f);
            var matWhiteDesk = U.MakeMat($"{U.MatDir}/Mat_F27_MinimalDesk.mat", lit, new Color(0.96f, 0.96f, 0.96f), 0.36f, 0f);
            var matSteel = U.MakeMat($"{U.MatDir}/Mat_F27_SatinChrome.mat", lit, new Color(0.84f, 0.86f, 0.88f), 0.72f, 0.82f);
            var matGlass = U.MakeGlassMat($"{U.MatDir}/Mat_F27_VitrineGlass.mat", lit, new Color(0.92f, 0.96f, 0.98f, 0.16f));
            var matSkyWhite = U.MakeUnlitMat($"{U.MatDir}/Mat_F27_PureLightSlit.mat", new Color(2.8f, 2.82f, 2.85f, 1f));
            var matDeadFlash = U.MakeMat($"{U.MatDir}/Mat_F27_DeadFlash.mat", lit, new Color(0.20f, 0.22f, 0.24f), 0.35f, 0.35f);

            // Procedural Night-Guard Laminated Badge Texture
            var texBadge = U.EnsureProceduralSignTexture("Tex_F27_GuardBadge.png", 256, 384, t =>
            {
                U.FillRect(t, 0, 0, 256, 384, new Color(0.96f, 0.97f, 0.98f, 1f));
                U.FillRect(t, 0, 310, 256, 74, new Color(0.10f, 0.14f, 0.20f, 1f));
                U.DrawPixelText(t, "NIGHT SHIFT", 22, 336, 3, Color.white);
                // Faceless silhouette portrait
                U.FillRect(t, 56, 146, 144, 148, new Color(0.82f, 0.85f, 0.88f, 1f));
                U.DrawCircle(t, 128, 244, 34, new Color(0.16f, 0.18f, 0.20f, 1f), true);
                U.FillRect(t, 82, 146, 92, 66, new Color(0.16f, 0.18f, 0.20f, 1f));
                U.DrawPixelText(t, "GUARD", 68, 92, 4, new Color(0.12f, 0.14f, 0.18f, 1f));
                // Barcode lines
                for (int x = 36; x < 220; x += 9)
                    U.FillRect(t, x, 24, (x % 18 == 0) ? 5 : 2, 42, new Color(0.10f, 0.10f, 0.12f, 1f));
            });
            var matBadge = U.MakeMat($"{U.MatDir}/Mat_F27_GuardBadge.mat", lit, Color.white, 0.55f, 0f);
            matBadge.SetTexture("_BaseMap", texBadge);
            EditorUtility.SetDirty(matBadge);

            // Stark Black-on-White Act 6 Warning Banner ("DO NOT TURN IT OFF NEXT TIME.")
            var texWarn = U.EnsureProceduralSignTexture("Tex_F27_Act6Warning.png", 1024, 256, t =>
            {
                U.FillRect(t, 0, 0, 1024, 256, new Color(0.95f, 0.96f, 0.97f, 1f));
                Color ink = new Color(0.06f, 0.06f, 0.08f, 1f);
                Color red = new Color(0.72f, 0.10f, 0.10f, 1f);
                U.DrawPixelText(t, "12 SHIFTS BEFORE YOU", 190, 166, 5, ink);
                U.DrawPixelText(t, "DO NOT TURN IT OFF NEXT TIME.", 64, 70, 5, red);
            });
            var matWarnWall = U.MakeMat($"{U.MatDir}/Mat_F27_WarningWall.mat", lit, Color.white, 0.10f, 0f);
            matWarnWall.SetTexture("_BaseMap", texWarn);
            EditorUtility.SetDirty(matWarnWall);

            var root = new GameObject("Floor_27_KeycardHall");
            var fir = root.AddComponent<FloorInstanceRoot>();
            var floors = U.MakeChild(root.transform, "Geometry/Floors");
            var walls = U.MakeChild(root.transform, "Geometry/Walls");
            var ceilings = U.MakeChild(root.transform, "Geometry/Ceilings");
            var props = U.MakeChild(root.transform, "Props");
            var lights = U.MakeChild(root.transform, "Lights");
            var switchesRoot = U.MakeChild(root.transform, "LightSwitches");
            var zonesRoot = U.MakeChild(root.transform, "LightZones");

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.position = new Vector3(0f, 0.05f, 2.5f);
            spawn.rotation = Quaternion.identity;

            const float HallH = 11.5f;
            const float HalfW = 11.0f;

            // Continuous pure-white marble floor (Z=0..96) & solid cathedral ceiling
            U.CreateBox("FloorSlab_WhiteHall", floors, new Vector3(0f, -0.25f, 48f), new Vector3(HalfW * 2f + 1.0f, 0.50f, 98f), matWhiteMarble, true, true);
            U.CreateBox("CeilingSlab_WhiteHall", ceilings, new Vector3(0f, HallH + 0.25f, 48f), new Vector3(HalfW * 2f + 1.0f, 0.50f, 98f), matPureWhite, true, true);

            // West wall SOLID pure white; East wall has 5 tall minimalist vertical light slits (for 1 Directional Sun!)
            U.AddWallZ(walls, "Wall_White_W", -HalfW, 0f, 96f, 0f, HallH, matPureWhite);
            float curZ = 0f;
            foreach (float sz in new[] { 16f, 32f, 48f, 64f, 80f })
            {
                U.AddWallZ(walls, $"Wall_WhiteE_Pier_{sz:F0}", HalfW, curZ, sz - 2.0f, 0f, HallH, matPureWhite);
                U.CreateBox($"Header_Slit_{sz:F0}", walls, new Vector3(HalfW, HallH - 0.6f, sz), new Vector3(0.276f, 1.2f, 4.04f), matPureWhite, true, true);
                U.CreateBox($"SlitGlass_{sz:F0}_Glass", props, new Vector3(HalfW, (HallH - 1.2f) * 0.5f, sz), new Vector3(0.04f, HallH - 1.2f, 3.96f), matGlass, true, false);
                // Pure blinding white light slit backdrop behind glass (castShadows=Off!)
                var sky = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sky.name = $"ExteriorSky_WhiteSlit_{sz:F0}";
                sky.transform.SetParent(props, false);
                sky.transform.localPosition = new Vector3(HalfW + 0.36f, (HallH - 1.2f) * 0.5f, sz);
                sky.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                sky.transform.localScale = new Vector3(4.6f, HallH, 1f);
                sky.GetComponent<Renderer>().sharedMaterial = matSkyWhite;
                sky.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Object.DestroyImmediate(sky.GetComponent<Collider>());
                curZ = sz + 2.0f;
            }
            U.AddWallZ(walls, "Wall_WhiteE_End", HalfW, curZ, 96f, 0f, HallH, matPureWhite);

            // Entry South pocket (Z=0.0) & Exit North pocket (Z=96.0)
            U.AddElevatorPocketAlongZ(walls, "EntryS", -HalfW, HalfW, 0f, 0.0f, 0f, HallH, matPureWhite, matSteel, props, createEntryPlug: true);
            U.AddElevatorPocketAlongZ(walls, "ExitN",  -HalfW, HalfW, 0f, 96.0f, 0f, HallH, matPureWhite, matSteel, props, createEntryPlug: false);

            // Minimalist tall white colonnade piers along X = ±6.8
            for (int pz = 12; pz <= 84; pz += 12)
            {
                U.CreateBox($"WhitePier_W_{pz}", walls, new Vector3(-6.8f, HallH * 0.5f, pz), new Vector3(0.95f, HallH, 0.95f), matPureWhite, true, true);
                U.CreateBox($"WhitePier_E_{pz}", walls, new Vector3( 6.8f, HallH * 0.5f, pz), new Vector3(0.95f, HallH, 0.95f), matPureWhite, true, true);
            }

            // UNCANNY CENTERPIECE: ONE CONTINUOUS 40-METER MINIMALIST DESK HOLDING 12 IDENTICAL GUARD BADGES!
            U.CreateBox("InfiniteDesk_Top", props, new Vector3(0f, 0.76f, 44f), new Vector3(1.55f, 0.08f, 40.0f), matWhiteDesk, true, true);
            for (int legZ = 25; legZ <= 63; legZ += 6)
                U.CreateBox($"InfiniteDesk_Leg_{legZ}", props, new Vector3(0f, 0.36f, legZ), new Vector3(1.35f, 0.72f, 0.10f), matSteel, true, true);

            var mugPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Props_Tier3/Prop_CoffeeMug_V2.fbx");
            for (int g = 0; g < 12; g++)
            {
                float gz = 26.2f + g * 3.25f;
                // Identical laminated Night-Guard ID badge laid neatly on the white desk!
                var badge = U.CreateBox($"GuardBadge_{g + 1:00}", props, new Vector3(-0.22f, 0.808f, gz), new Vector3(0.20f, 0.008f, 0.30f), matBadge, false, false);
                badge.transform.localRotation = Quaternion.Euler(0f, 6f - (g % 3) * 4f, 0f);
                // Identical dead flashlight & half-drunk coffee mug beside every badge!
                var fl = U.CreateCylinder($"GuardFlash_{g + 1:00}", props, new Vector3(0.28f, 0.835f, gz + 0.14f), 0.032f, 0.28f, matDeadFlash, false, false);
                fl.transform.localRotation = Quaternion.Euler(90f, 18f, 0f);
                if (mugPrefab != null)
                {
                    var m = (GameObject)PrefabUtility.InstantiatePrefab(mugPrefab, props);
                    m.name = $"GuardMug_{g + 1:00}";
                    m.transform.localPosition = new Vector3(0.18f, 0.80f, gz - 0.28f);
                }
                // 12 identical pulled-out swivel chairs on the West side ALL facing East in eerie unison!
                U.SpawnProp(props, "Prop_OfficeChair", $"GuardChair_{g + 1:00}", new Vector3(-1.35f, 0f, gz), 90f);
            }

            // 6 MUSEUM RELIC VITRINES (3 West, 3 East) displaying uncanny shards of Act 5 Realms!
            Color[] relicCols = {
                new Color(0.88f, 0.82f, 0.34f), // F20 Yellow Backrooms
                new Color(0.28f, 0.62f, 0.28f), // F21 Suburban Green
                new Color(0.45f, 0.48f, 0.52f), // F22 Switch Canyon
                ArtPalette.PoolWaterShallow,    // F23 Poolrooms Teal
                new Color(0.76f, 0.18f, 0.16f), // F24 Cave Red Tube
                new Color(0.62f, 0.08f, 0.10f)  // F26 Crimson Clock
            };
            for (int v = 0; v < 6; v++)
            {
                float vx = (v % 2 == 0) ? -9.0f : 9.0f;
                float vz = 24f + (v / 2) * 20f;
                U.CreateBox($"VitrinePedestal_{v}", props, new Vector3(vx, 0.55f, vz), new Vector3(1.1f, 1.1f, 1.1f), matPureWhite, true, true);
                U.CreateBox($"VitrineCase_{v}_Glass", props, new Vector3(vx, 1.65f, vz), new Vector3(1.05f, 1.1f, 1.05f), matGlass, true, false);
                var rMat = U.MakeMat($"{U.MatDir}/Mat_F27_Relic_{v}.mat", lit, relicCols[v], 0.40f, 0.1f);
                var relic = U.CreateBox($"RelicShard_{v}", props, new Vector3(vx, 1.55f, vz), new Vector3(0.42f, 0.42f, 0.42f), rMat, false, true);
                relic.transform.localRotation = Quaternion.Euler(28f, 45f + v * 15f, 18f);
            }

            // Stark warning banner UPRIGHT on Quad above the Exit Elevator ("12 SHIFTS BEFORE YOU / DO NOT TURN IT OFF NEXT TIME.")
            var warnQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            warnQuad.name = "WarningMural_Act6Tease";
            warnQuad.transform.SetParent(props, false);
            warnQuad.transform.localPosition = new Vector3(0f, 4.4f, 95.84f);
            warnQuad.transform.localRotation = Quaternion.identity; // front (-Z) faces player approaching from South!
            warnQuad.transform.localScale = new Vector3(7.6f, 1.9f, 1f);
            warnQuad.GetComponent<Renderer>().sharedMaterial = matWarnWall;
            warnQuad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(warnQuad.GetComponent<Collider>());

            // 1 LONE TEMPTING SWITCH RIGHT BESIDE THE EXIT LIFT (Patch #6 EXACT: North wall Z=96.0, South face=95.86 -> switch at 95.80!)
            int hi = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
            var allSwitches = new List<LightSwitch>
            {
                U.BuildWallSwitchZone(zonesRoot, switchesRoot, "Final Shift Switch",
                    new Vector3(1.65f, 1.25f, 95.86f), Vector3.back, null, null,
                    new Vector3(0f, 6.2f, 90f), Color.white, 24f, 24f, hi, 148f, 84f)
            };

            // 1 Act 5 Directional Sun streaming pure white museum shafts through the 5 East light slits! (Total = 1 Dir + 1 Spot + 1 LED = 3 lights!)
            U.AddAct5DirectionalSun(lights, "WhiteAtrium_Sun", Quaternion.Euler(24f, -84f, 0f), new Color(1.0f, 0.99f, 0.97f), 2.85f, 0.80f);

            U.AddFloorAmbienceAudio(root.transform, "F27_QuietAtriumTone", "Assets/_Project/Audio/SFX/SFX_Act5_FluorescentHum_119838.mp3", 0.09f);

            fir.SetReferences(allSwitches, new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Floor_27_KeycardHall.prefab");
            Object.DestroyImmediate(root);

            var cfgPath = $"{CfgDir}/FloorConfig_Act5_F27.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(cfgPath) ?? ScriptableObject.CreateInstance<FloorConfigSO>();
            cfg.presetName = "Act5_F27 (Infinite Keycard Hall · Act 5 Closer)";
            cfg.description = "Blinding pure-white atrium with a 40m desk of 12 identical guard badges & 1 lone switch beside the lift.";
            cfg.walkSpeed = 3.5f; cfg.sprintSpeed = 6.0f; cfg.crouchSpeed = 1.9f;
            cfg.standHeight = 1.8f; cfg.standCameraY = 1.62f;
            cfg.ambientLitSky = new Color(0.72f, 0.74f, 0.76f); cfg.ambientLitEquator = new Color(0.62f, 0.64f, 0.66f); cfg.ambientLitGround = new Color(0.48f, 0.50f, 0.52f);
            cfg.ambientDarkSky = new Color(0.62f, 0.64f, 0.66f); cfg.ambientDarkEquator = new Color(0.52f, 0.54f, 0.56f); cfg.ambientDarkGround = new Color(0.40f, 0.42f, 0.44f);
            cfg.moonlightIntensity = 0f; cfg.flashlightIntensity = 34f; cfg.flashlightRange = 20f; cfg.flashlightSpotAngle = 60f;
            if (!AssetDatabase.Contains(cfg)) AssetDatabase.CreateAsset(cfg, cfgPath);
            EditorUtility.SetDirty(cfg);

            var defPath = $"{DefDir}/FloorDef_28_Floor27.asset";
            var def = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(defPath) ?? ScriptableObject.CreateInstance<FloorDefinitionSO>();
            def.floorId = "floor_27"; def.floorDisplayCode = "000"; def.floorTitle = "Floor 000 · Keycard Hall";
            def.description = "Twelve identical night-guard badges wait along one endless white desk. One last switch sits beside the lift.";
            def.isSafeLobby = false; def.enableFog = false; def.preserveDaylightOnEscape = true; def.useFloorFogMode = false;
            def.outdoorFogMood = OutdoorFogMood.None;
            def.useIndoorDistanceFog = true; def.indoorFogColor = new Color(0.95f, 0.96f, 0.97f, 1f); def.indoorFogDensity = 0.0085f;
            def.postFilterPreset = FloorPostFilterPreset.InfiniteWhiteAtrium;
            def.hidePersistentElevator = false; def.useRelocatingElevator = true; def.elevatorHasEntryAnchor = true;
            def.elevatorEntryWorldPos = new Vector3(0f, 0f, -1.50f); def.elevatorEntryWorldYaw = -90f;
            def.elevatorExitWorldPos = new Vector3(0f, 0f, 97.50f); def.elevatorExitWorldYaw = 90f;
            def.useWildcardQuestionPanel = true; def.floorConfig = cfg; def.layoutPrefab = prefab;
            def.panelButtonLabel = "000"; def.hiddenUntilUnlocked = true;
            def.overrideSpawnPoint = true; def.spawnWorldPosition = new Vector3(0f, 0.05f, 2.5f); def.spawnYaw = 0f;
            def.watcherMode = WatcherMode.None;
            if (!AssetDatabase.Contains(def)) AssetDatabase.CreateAsset(def, defPath);
            EditorUtility.SetDirty(def);
            return def;
        }

        // =====================================================================
        // WIRE COMPLETE 8-FLOOR ACT 5 SEQUENCE (20 -> 21 -> 22 -> 23 -> 24 -> 25 -> 26 -> 27)
        // Preserves Acts 1-4 (indices 0..20) untouched!
        // =====================================================================
        public static void WireFullAct5Sequence()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var glm = Object.FindFirstObjectByType<GameLoopManager>();
            if (glm == null) return;

            var act5Paths = new[] {
                $"{DefDir}/FloorDef_21_Floor20.asset", // 999 Backrooms
                $"{DefDir}/FloorDef_22_Floor21.asset", // 404 Suburban Basement
                $"{DefDir}/FloorDef_23_Floor22.asset", // 1000 Switch Gallery (NEW)
                $"{DefDir}/FloorDef_23_Floor23.asset", // B-∞ Poolrooms (Built)
                $"{DefDir}/FloorDef_25_Floor24.asset", // ??? Cave Playground (NEW)
                $"{DefDir}/FloorDef_26_Floor25.asset", // 777 Multi-Lift Dead Mall (NEW)
                $"{DefDir}/FloorDef_27_Floor26.asset", // 666 Endless Red Waiting Room (NEW)
                $"{DefDir}/FloorDef_28_Floor27.asset", // 000 Infinite Keycard Hall (NEW)
            };

            var so = new SerializedObject(glm);
            var seq = so.FindProperty("floorSequence");
            // Keep Acts 1-4 (all entries before floor_20) intact, then append exact Act 5 order!
            var kept = new List<Object>();
            for (int i = 0; i < seq.arraySize; i++)
            {
                var obj = seq.GetArrayElementAtIndex(i).objectReferenceValue as FloorDefinitionSO;
                if (obj == null) continue;
                if (obj.floorId.StartsWith("floor_2")) continue; // replace all Act 5 entries in clean exact order
                kept.Add(obj);
            }
            foreach (var p in act5Paths)
            {
                var d = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(p);
                if (d != null) kept.Add(d);
            }
            seq.arraySize = kept.Count;
            for (int i = 0; i < kept.Count; i++)
                seq.GetArrayElementAtIndex(i).objectReferenceValue = kept[i];

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}

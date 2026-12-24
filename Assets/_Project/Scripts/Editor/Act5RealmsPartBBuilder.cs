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
            string marbDir = $"{U.PolishTexDir}/Marble012";

            // 90s Sun-Bleached Liminal Pastel Material Palette (soft, nostalgic, airy — zero harsh black caves!)
            var matTerrazzo = U.MakeMat($"{U.MatDir}/Mat_F25_Terrazzo.mat", lit, new Color(0.91f, 0.89f, 0.86f), 0.62f, 0.04f,
                $"{terrDir}/Terrazzo006_1K-JPG_Color.jpg", $"{terrDir}/Terrazzo006_1K-JPG_NormalGL.jpg", Vector2.one, 0.42f);
            var matTerrazzoTrim = U.MakeMat($"{U.MatDir}/Mat_F25_TerrazzoDark.mat", lit, new Color(0.62f, 0.60f, 0.59f), 0.56f, 0.06f,
                $"{terrDir}/Terrazzo006_1K-JPG_Color.jpg", $"{terrDir}/Terrazzo006_1K-JPG_NormalGL.jpg", Vector2.one, 0.48f);
            var matLobbyMarble = U.MakeMat($"{U.MatDir}/Mat_F25_LobbyMarble.mat", lit, new Color(0.32f, 0.34f, 0.36f), 0.72f, 0.08f,
                $"{marbDir}/Marble012_1K-JPG_Color.jpg", $"{marbDir}/Marble012_1K-JPG_NormalGL.jpg", Vector2.one, 0.40f);
            var matPeachWall = U.MakeMat($"{U.MatDir}/Mat_F25_PastelPeach.mat", lit, new Color(0.89f, 0.84f, 0.80f), 0.16f, 0f,
                $"{plasDir}/Plaster007_1K-JPG_Color.jpg", $"{plasDir}/Plaster007_1K-JPG_NormalGL.jpg", Vector2.one, 0.42f, $"{plasDir}/Plaster007_1K-JPG_AmbientOcclusion.jpg");
            var matShopCream = U.MakeMat($"{U.MatDir}/Mat_F25_ShopCream.mat", lit, new Color(0.76f, 0.73f, 0.69f), 0.16f, 0f,
                $"{plasDir}/Plaster007_1K-JPG_Color.jpg", $"{plasDir}/Plaster007_1K-JPG_NormalGL.jpg", Vector2.one, 0.38f);
            var matShopMint = U.MakeMat($"{U.MatDir}/Mat_F25_ShopMint.mat", lit, new Color(0.66f, 0.74f, 0.72f), 0.18f, 0f,
                $"{plasDir}/Plaster007_1K-JPG_Color.jpg", $"{plasDir}/Plaster007_1K-JPG_NormalGL.jpg", Vector2.one, 0.38f);
            var matShopRose = U.MakeMat($"{U.MatDir}/Mat_F25_ShopRose.mat", lit, new Color(0.76f, 0.68f, 0.70f), 0.18f, 0f,
                $"{plasDir}/Plaster007_1K-JPG_Color.jpg", $"{plasDir}/Plaster007_1K-JPG_NormalGL.jpg", Vector2.one, 0.38f);
            var matShopFloor = U.MakeMat($"{U.MatDir}/Mat_F25_ShopFloor.mat", lit, new Color(0.66f, 0.58f, 0.50f), 0.34f, 0f,
                $"{woodDir}/Wood066_1K-JPG_Color.jpg", $"{woodDir}/Wood066_1K-JPG_NormalGL.jpg", Vector2.one, 0.55f);
            var matTealTrim = U.MakeMat($"{U.MatDir}/Mat_F25_PastelTeal.mat", lit, new Color(0.36f, 0.56f, 0.57f), 0.34f, 0.12f);
            var matBrassTrim = U.MakeMat($"{U.MatDir}/Mat_F25_BrassTrim.mat", lit, new Color(0.76f, 0.65f, 0.44f), 0.62f, 0.78f);
            var matWhiteBeam = U.MakeMat($"{U.MatDir}/Mat_F25_SkylightBeam.mat", lit, new Color(0.92f, 0.91f, 0.89f), 0.28f, 0.08f);
            var matShutter = U.MakeMat($"{U.MatDir}/Mat_F25_RollingShutter.mat", lit, new Color(0.74f, 0.77f, 0.80f), 0.44f, 0.72f,
                $"{shutDir}/CorrugatedSteel005_1K-JPG_Color.jpg", $"{shutDir}/CorrugatedSteel005_1K-JPG_NormalGL.jpg", Vector2.one, 0.95f, $"{shutDir}/CorrugatedSteel005_1K-JPG_AmbientOcclusion.jpg");
            var matBenchWood = U.MakeMat($"{U.MatDir}/Mat_F25_BenchWood.mat", lit, new Color(0.62f, 0.50f, 0.40f), 0.32f, 0f,
                $"{woodDir}/Wood066_1K-JPG_Color.jpg", $"{woodDir}/Wood066_1K-JPG_NormalGL.jpg", Vector2.one, 0.55f);
            var matSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorPanelSteel.mat")
                        ?? U.MakeMat($"{U.MatDir}/Mat_F25_Steel.mat", lit, ArtPalette.ElevatorSteel, 0.55f, 0.82f);
            var matDarkRecess = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_ElevatorDarkRecess.mat")
                             ?? U.MakeMat($"{U.MatDir}/Mat_F25_DarkRecess.mat", lit, ArtPalette.ElevatorDarkRecess, 0.24f, 0.20f);
            var matGlass = U.MakeGlassMat($"{U.MatDir}/Mat_F25_MallGlass.mat", lit, new Color(0.84f, 0.92f, 0.94f, 0.16f));
            var matMirror = U.MakeMirrorMat($"{U.MatDir}/Mat_F25_LiftMirror.mat", lit);
            var matNeonPink = U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_NeonPink.mat", lit, new Color(1.0f, 0.58f, 0.74f), new Color(1.0f, 0.46f, 0.68f) * 1.65f);
            var matNeonCyan = U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_NeonCyan.mat", lit, new Color(0.45f, 0.92f, 0.90f), new Color(0.32f, 0.88f, 0.86f) * 1.50f);
            var matFluorOn = U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_FluorStripOn.mat", lit, new Color(0.98f, 0.96f, 0.92f), new Color(0.96f, 0.94f, 0.88f) * 1.55f);
            var matFluorDim = U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_FluorStripDim.mat", lit, new Color(0.92f, 0.90f, 0.82f), new Color(0.86f, 0.82f, 0.72f) * 0.65f);
            var matFluorDead = U.MakeMat($"{U.MatDir}/Mat_F25_FluorStripDead.mat", lit, new Color(0.34f, 0.35f, 0.37f), 0.30f, 0.15f);
            var matSkyWhite = U.MakeUnlitMat($"{U.MatDir}/Mat_F25_SkyPanel.mat", new Color(1.85f, 1.84f, 1.80f, 1f));
            var matChalkArrow = U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_ChalkArrow.mat", lit, ArtPalette.SwitchLedGreen, ArtPalette.SwitchLedGreen * 1.1f);
            var matStockA = U.MakeMat($"{U.MatDir}/Mat_F25_StockMutedA.mat", lit, new Color(0.58f, 0.42f, 0.42f), 0.25f, 0f);
            var matStockB = U.MakeMat($"{U.MatDir}/Mat_F25_StockMutedB.mat", lit, new Color(0.40f, 0.50f, 0.54f), 0.25f, 0f);
            var matStockC = U.MakeMat($"{U.MatDir}/Mat_F25_StockMutedC.mat", lit, new Color(0.68f, 0.62f, 0.48f), 0.25f, 0f);
            var matStockD = U.MakeMat($"{U.MatDir}/Mat_F25_StockMutedD.mat", lit, new Color(0.76f, 0.74f, 0.72f), 0.25f, 0f);
            Material[] stockMats = { matStockA, matStockB, matStockC, matStockD };

            // Auto-fit centered mall signs with generous margin so ZERO letters ever clip!
            Material MakeMallSignMat(string tag, string label, Color bg, Color fg, float emitBoost)
            {
                var tex = U.EnsureProceduralSignTexture($"Tex_F25_Sign_{tag}.png", 512, 128, t =>
                {
                    U.FillRect(t, 0, 0, 512, 128, bg);
                    U.FillRect(t, 8, 8, 496, 5, fg * 0.65f);
                    U.FillRect(t, 8, 115, 496, 5, fg * 0.65f);
                    // Exact pixel font advance = 6 * scale per char (5 glyph + 1 gap); fit strictly inside 430px!
                    int scale = 4;
                    while (scale > 2 && label.Length * 6 * scale > 430) scale--;
                    int textW = label.Length * 6 * scale - scale;
                    int sx = Mathf.Max(24, (512 - textW) / 2);
                    int sy = (128 - 7 * scale) / 2;
                    U.DrawPixelText(t, label, sx, sy, scale, fg);
                });
                if (emitBoost > 0.05f)
                    return U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_Sign_{tag}.mat", lit, Color.white, fg * emitBoost, tex);
                var m = U.MakeMat($"{U.MatDir}/Mat_F25_Sign_{tag}.mat", lit, new Color(0.56f, 0.56f, 0.58f), 0.25f, 0f);
                m.SetTexture("_BaseMap", tex);
                EditorUtility.SetDirty(m);
                return m;
            }

            var matSignVelvet   = MakeMallSignMat("Velvet",   "VELVET CO",     new Color(0.14f, 0.11f, 0.16f), new Color(1.00f, 0.62f, 0.78f), 1.10f);
            var matSignOptica   = MakeMallSignMat("Optica",   "OPTICA 94",     new Color(0.10f, 0.16f, 0.18f), new Color(0.45f, 0.92f, 0.90f), 1.05f);
            var matSignArcade   = MakeMallSignMat("Arcade",   "SUNSET ARCADE", new Color(0.16f, 0.10f, 0.18f), new Color(1.00f, 0.56f, 0.74f), 0.55f);
            var matSignRecords  = MakeMallSignMat("Records",  "MALL RECORDS",  new Color(0.14f, 0.14f, 0.15f), new Color(0.88f, 0.86f, 0.80f), 0.25f);
            var matSignBooks    = MakeMallSignMat("Books",    "LUNA BOOKS",    new Color(0.11f, 0.14f, 0.17f), new Color(0.95f, 0.88f, 0.68f), 0.92f);
            var matSignShoes    = MakeMallSignMat("Shoes",    "SILVER SHOES",  new Color(0.15f, 0.15f, 0.16f), new Color(0.75f, 0.82f, 0.86f), 0.00f);
            var matSignVideo    = MakeMallSignMat("Video",    "DREAM VIDEO",   new Color(0.10f, 0.12f, 0.20f), new Color(0.55f, 0.88f, 1.00f), 1.05f);
            var matSignOpen24   = MakeMallSignMat("Open24",   "OPEN 24H",      new Color(0.12f, 0.14f, 0.18f), new Color(1.00f, 0.60f, 0.76f), 1.15f);
            var matSignBurger   = MakeMallSignMat("Burger",   "BURGER PALACE", new Color(0.22f, 0.11f, 0.09f), new Color(1.00f, 0.82f, 0.36f), 0.95f);
            var matSignNoodle   = MakeMallSignMat("Noodle",   "NOODLE BAR",    new Color(0.15f, 0.12f, 0.10f), new Color(0.95f, 0.64f, 0.42f), 0.55f);
            var matSignSlush    = MakeMallSignMat("Slush",    "SLUSH STOP",    new Color(0.10f, 0.16f, 0.20f), new Color(0.48f, 0.92f, 0.96f), 0.45f);
            var matSignCafe     = MakeMallSignMat("Cafe94",   "CAFE 94",       new Color(0.15f, 0.13f, 0.12f), new Color(0.95f, 0.84f, 0.64f), 0.75f);
            var matSignKioskW   = MakeMallSignMat("KioskW",   "INFO & KEYS",   new Color(0.10f, 0.15f, 0.16f), new Color(1.00f, 0.74f, 0.82f), 0.95f);
            var matSignKioskE   = MakeMallSignMat("KioskE",   "WATCH REPAIR",  new Color(0.10f, 0.14f, 0.17f), new Color(0.55f, 0.94f, 0.94f), 0.95f);

            var texDirMap = U.EnsureProceduralSignTexture("Tex_F25_MallDirectory.png", 512, 512, t =>
            {
                U.FillRect(t, 0, 0, 512, 512, new Color(0.10f, 0.13f, 0.15f, 1f));
                Color teal = new Color(0.45f, 0.86f, 0.84f, 1f);
                Color pink = new Color(1.00f, 0.56f, 0.72f, 1f);
                Color wht  = new Color(0.94f, 0.92f, 0.88f, 1f);
                U.DrawPixelText(t, "MALL DIRECTORY", 46, 444, 4, teal);
                U.DrawPixelText(t, "LEVEL 777 - WING ?", 46, 404, 3, pink);
                U.FillRect(t, 64, 150, 384, 210, new Color(0.16f, 0.20f, 0.24f, 1f));
                U.DrawLine(t, 96, 180, 416, 180, 6, teal);
                U.DrawLine(t, 96, 330, 416, 330, 6, teal);
                U.DrawLine(t, 96, 180, 96, 330, 6, teal);
                U.DrawLine(t, 416, 180, 416, 330, 6, teal);
                U.DrawLine(t, 256, 180, 256, 330, 6, wht);
                for (int i = 0; i < 5; i++)
                {
                    U.FillRect(t, 118 + i * 62, 336, 34, 18, pink);
                    U.FillRect(t, 118 + i * 62, 158, 34, 18, pink);
                }
                U.DrawCircle(t, 256, 255, 14, new Color(1f, 0.22f, 0.25f, 1f), true);
                U.DrawPixelText(t, "YOU ARE HERE", 132, 102, 3, new Color(1f, 0.32f, 0.34f, 1f));
                U.DrawPixelText(t, "LIFTS A-A-C-B-A", 86, 52, 3, wht);
            });
            var matDirMap = U.MakeEmissiveMat($"{U.MatDir}/Mat_F25_DirectoryMap.mat", lit, Color.white, new Color(0.36f, 0.42f, 0.44f), texDirMap);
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

            // Entry Elevator (0, 0, -1.50), yaw=-90; REAL Exit Elevator (4.8, 0, 117.50), yaw=+90 (UNCHANGED!)
            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.position = new Vector3(0f, 0.05f, 2.5f);
            spawn.rotation = Quaternion.identity;

            const float AtriumH = 10.2f;

            // Watertight Terrazzo atrium floor (116.24m -> 0.02m clear of CabinFloor!) + inlaid promenade bands
            U.CreateTiledBox("FloorSlab_Mall", floors, new Vector3(0f, -0.25f, 58f), new Vector3(31f, 0.50f, 116.24f), matTerrazzo, 0.45f, true, true);
            U.CreateTiledBox("TerrazzoBand_W", props, new Vector3(-6.2f, 0.006f, 54f), new Vector3(0.45f, 0.012f, 106f), matTerrazzoTrim, 0.5f, false, false);
            U.CreateTiledBox("TerrazzoBand_E", props, new Vector3( 6.2f, 0.006f, 54f), new Vector3(0.45f, 0.012f, 106f), matTerrazzoTrim, 0.5f, false, false);
            // Brass center runner inlay strips guiding subtly down the atrium
            U.CreateBox("BrassInlay_W", props, new Vector3(-5.90f, 0.008f, 54f), new Vector3(0.06f, 0.012f, 106f), matBrassTrim, false, false);
            U.CreateBox("BrassInlay_E", props, new Vector3( 5.90f, 0.008f, 54f), new Vector3(0.06f, 0.012f, 106f), matBrassTrim, false, false);

            // Outer watertight perimeter walls (X = ±15.2) + Entry South pocket wall
            U.AddTiledWallZ(walls, "Wall_MallOuter_W", -15.2f, 0f, 116f, 0f, AtriumH, matPeachWall, 0.35f);
            U.AddTiledWallZ(walls, "Wall_MallOuter_E",  15.2f, 0f, 116f, 0f, AtriumH, matPeachWall, 0.35f);
            U.AddTiledElevatorPocketAlongZ(walls, "EntryS", -15.2f, 15.2f, 0f, 0.0f, 0f, AtriumH, matPeachWall, matSteel, props, createEntryPlug: true, 0.35f);

            // Side ceilings + Central Ribbed Skylight Atrium (X=-5.0..+5.0)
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

            // Second-story continuous Mezzanine Balconies (Y=4.8m, Z=4..98) with glass balustrades, brass handrails & columns!
            U.CreateTiledBox("Mezzanine_W", walls, new Vector3(-11.4f, 4.8f, 51f), new Vector3(7.6f, 0.36f, 94f), matPeachWall, 0.35f, true, true);
            U.CreateTiledBox("Mezzanine_E", walls, new Vector3( 11.4f, 4.8f, 51f), new Vector3(7.6f, 0.36f, 94f), matPeachWall, 0.35f, true, true);
            U.CreateBox("MezzFascia_W", props, new Vector3(-7.62f, 4.80f, 51f), new Vector3(0.14f, 0.44f, 94f), matTealTrim, false, true);
            U.CreateBox("MezzFascia_E", props, new Vector3( 7.62f, 4.80f, 51f), new Vector3(0.14f, 0.44f, 94f), matTealTrim, false, true);
            U.CreateBox("MezzBrassLip_W", props, new Vector3(-7.53f, 5.00f, 51f), new Vector3(0.06f, 0.06f, 94f), matBrassTrim, false, false);
            U.CreateBox("MezzBrassLip_E", props, new Vector3( 7.53f, 5.00f, 51f), new Vector3(0.06f, 0.06f, 94f), matBrassTrim, false, false);
            U.CreateBox("MezzRail_W_Glass", props, new Vector3(-7.7f, 5.45f, 51f), new Vector3(0.06f, 1.0f, 94f), matGlass, false, false);
            U.CreateBox("MezzRail_E_Glass", props, new Vector3( 7.7f, 5.45f, 51f), new Vector3(0.06f, 1.0f, 94f), matGlass, false, false);
            U.CreateBox("MezzTopTrim_W", props, new Vector3(-7.7f, 5.98f, 51f), new Vector3(0.14f, 0.08f, 94f), matBrassTrim, false, true);
            U.CreateBox("MezzTopTrim_E", props, new Vector3( 7.7f, 5.98f, 51f), new Vector3(0.14f, 0.08f, 94f), matBrassTrim, false, true);

            // Tall atrium columns + brass base collars + under-mezzanine recessed fluorescent strips!
            for (int cz = 8; cz <= 92; cz += 12)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    float cx = side * 7.8f;
                    U.CreateTiledBox($"AtriumCol_{(side < 0 ? "W" : "E")}_{cz}", walls, new Vector3(cx, 2.4f, cz), new Vector3(0.56f, 4.8f, 0.56f), matWhiteBeam, 0.5f, true, true);
                    U.CreateBox($"AtriumColBase_{(side < 0 ? "W" : "E")}_{cz}", props, new Vector3(cx, 0.14f, cz), new Vector3(0.68f, 0.28f, 0.68f), matTerrazzoTrim, false, true);
                    U.CreateBox($"AtriumColCap_{(side < 0 ? "W" : "E")}_{cz}", props, new Vector3(cx, 4.56f, cz), new Vector3(0.68f, 0.14f, 0.68f), matBrassTrim, false, false);
                    U.CreateBox($"MezzPost_{(side < 0 ? "W" : "E")}_{cz}", props, new Vector3(side * 7.7f, 5.45f, cz), new Vector3(0.10f, 1.05f, 0.10f), matSteel, false, false);
                    Material lm = ((cz + (side > 0 ? 12 : 0)) % 36 == 8) ? matFluorDead : (((cz % 24) == 8) ? matFluorDim : matFluorOn);
                    U.CreateBox($"SoffitLight_{(side < 0 ? "W" : "E")}_{cz}", ceilings, new Vector3(side * 9.3f, 4.60f, cz + 4f), new Vector3(0.45f, 0.05f, 2.8f), lm, false, false);
                }
            }

            // Helper: Stock a realistic shelf rack with muted colorful merchandise boxes
            void StockShelf(string tag, Vector3 shelfPos, float shelfYaw, int rows = 3)
            {
                var sh = U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_ArchiveShelf_V2.fbx", tag, shelfPos, shelfYaw, 1.0f, null, true);
                if (sh == null) return;
                for (int r = 0; r < rows; r++)
                    for (int k = 0; k < 4; k++)
                    {
                        float lx = -0.58f + k * 0.38f;
                        float ly = 0.56f + r * 0.52f;
                        float bh = 0.22f + ((r * 3 + k) % 3) * 0.06f;
                        var b = U.CreateBox($"{tag}_Item_{r}_{k}", sh.transform, new Vector3(lx, ly + bh * 0.5f, 0.02f),
                            new Vector3(0.28f, bh, 0.24f), stockMats[(r * 5 + k) % stockMats.Length], false, false);
                        b.transform.localRotation = Quaternion.Euler(0f, ((k + r) % 2 == 0) ? 4f : -6f, 0f);
                    }
            }

            // =================================================================
            // REALISTIC 90s STOREFRONTS WITH LIT INTERIORS & 3 WALKABLE SHOPS!
            // =================================================================
            void BuildStorefrontBay(string tag, float sideSign, float zCenter, float bayLen, int mode, Material signMat, Material wallMat, bool foodCourt = false)
            {
                // mode: 0 = glass window w/ stocked interior, 1 = rolling shutter (closed/partial), 2 = WIDE OPEN walkable anchor shop!
                float fx = sideSign * 10.6f;
                float signX = fx - sideSign * 0.24f;
                float faceYaw = sideSign < 0f ? -90f : 90f;
                float z0 = zCenter - bayLen * 0.5f;
                float z1 = zCenter + bayLen * 0.5f;
                float inX = sideSign * 12.9f;

                // Solid interior partition walls separating every shop cleanly (NO endless void behind glass!)
                U.CreateTiledBox($"ShopDivA_{tag}", walls, new Vector3(inX, 2.25f, z0), new Vector3(4.6f, 4.5f, 0.24f), wallMat, 0.45f, true, true);
                U.CreateTiledBox($"ShopDivB_{tag}", walls, new Vector3(inX, 2.25f, z1), new Vector3(4.6f, 4.5f, 0.24f), wallMat, 0.45f, true, true);
                U.CreateTiledBox($"ShopBackWall_{tag}", props, new Vector3(sideSign * 14.95f, 2.25f, zCenter), new Vector3(0.14f, 4.5f, bayLen - 0.1f), wallMat, 0.45f, false, false);
                U.CreateTiledBox($"ShopFloor_{tag}", props, new Vector3(inX, 0.008f, zCenter), new Vector3(4.4f, 0.016f, bayLen - 0.2f), matShopFloor, 0.55f, false, false);

                // Shop ceiling fluorescent tubes (soft lit emissive depth visible through glass!)
                U.CreateBox($"ShopLightA_{tag}", ceilings, new Vector3(sideSign * 12.2f, 4.46f, zCenter - bayLen * 0.22f), new Vector3(0.32f, 0.04f, 2.2f), mode == 1 ? matFluorDim : matFluorOn, false, false);
                U.CreateBox($"ShopLightB_{tag}", ceilings, new Vector3(sideSign * 13.6f, 4.46f, zCenter + bayLen * 0.22f), new Vector3(0.32f, 0.04f, 2.2f), mode == 2 ? matFluorOn : matFluorDim, false, false);

                // Facade piers, teal fascia header, brass trim lip & aluminum window frame
                U.CreateTiledBox($"StorePierA_{tag}", walls, new Vector3(fx, 2.3f, z0), new Vector3(0.42f, 4.6f, 0.48f), matPeachWall, 0.45f, true, true);
                U.CreateTiledBox($"StoreHeader_{tag}", walls, new Vector3(fx, 4.05f, zCenter), new Vector3(0.38f, 1.15f, bayLen), matTealTrim, 0.45f, true, true);
                U.CreateBox($"StoreBrassTrim_{tag}", props, new Vector3(fx - sideSign * 0.20f, 3.49f, zCenter), new Vector3(0.06f, 0.08f, bayLen), matBrassTrim, false, false);

                if (mode == 1)
                {
                    float gapY = foodCourt ? 0.95f : (tag.Contains("Records") ? 0.52f : (tag.Contains("Arcade") ? 0.38f : 0.0f));
                    float shH = 3.45f - gapY;
                    U.CreateBox($"ShutterBox_{tag}", props, new Vector3(fx + sideSign * 0.04f, 3.42f, zCenter), new Vector3(0.28f, 0.24f, bayLen - 0.44f), matDarkRecess, false, true);
                    U.CreateBox($"ShutterTrackA_{tag}", props, new Vector3(fx + sideSign * 0.04f, 1.72f, z0 + 0.26f), new Vector3(0.16f, 3.44f, 0.08f), matSteel, false, false);
                    U.CreateBox($"ShutterTrackB_{tag}", props, new Vector3(fx + sideSign * 0.04f, 1.72f, z1 - 0.26f), new Vector3(0.16f, 3.44f, 0.08f), matSteel, false, false);
                    U.CreateTiledBox($"RollingShutter_{tag}", walls, new Vector3(fx + sideSign * 0.04f, gapY + shH * 0.5f, zCenter),
                        new Vector3(0.12f, shH, bayLen - 0.52f), matShutter, 0.85f, true, true);
                    U.CreateBox($"ShutterBar_{tag}", props, new Vector3(fx + sideSign * 0.02f, gapY + 0.05f, zCenter),
                        new Vector3(0.18f, 0.10f, bayLen - 0.50f), matSteel, false, false);
                }
                else if (mode == 0)
                {
                    // Full window showcase with mullions, kickplate & solid glass (non-walkable display window)
                    U.CreateBox($"StoreKick_{tag}", walls, new Vector3(fx, 0.22f, zCenter), new Vector3(0.24f, 0.44f, bayLen - 0.48f), matTerrazzoTrim, true, true);
                    U.CreateBox($"StoreWin_{tag}_Glass", walls, new Vector3(fx, 1.96f, zCenter), new Vector3(0.05f, 3.04f, bayLen - 0.50f), matGlass, true, false);
                    for (int m = -1; m <= 1; m++)
                        U.CreateBox($"StoreMullion_{tag}_{m}", props, new Vector3(fx, 1.96f, zCenter + m * (bayLen * 0.25f)), new Vector3(0.10f, 3.06f, 0.07f), matSteel, false, false);
                }
                else
                {
                    // WIDE OPEN walkable anchor storefront (side window panels + huge 3.8m walk-in doorway!)
                    float winW = Mathf.Max(1.0f, (bayLen - 4.0f) * 0.5f);
                    foreach (float sgn in new[] { -1f, 1f })
                    {
                        float wz = zCenter + sgn * (2.0f + winW * 0.5f);
                        U.CreateBox($"OpenKick_{tag}_{sgn}", walls, new Vector3(fx, 0.22f, wz), new Vector3(0.24f, 0.44f, winW), matTerrazzoTrim, true, true);
                        U.CreateBox($"OpenWin_{tag}_{sgn}_Glass", walls, new Vector3(fx, 1.96f, wz), new Vector3(0.05f, 3.04f, winW), matGlass, true, false);
                    }
                    // Door jamb frame + open glass sliding header
                    U.CreateBox($"DoorJambA_{tag}", props, new Vector3(fx, 1.72f, zCenter - 2.0f), new Vector3(0.14f, 3.44f, 0.12f), matBrassTrim, false, false);
                    U.CreateBox($"DoorJambB_{tag}", props, new Vector3(fx, 1.72f, zCenter + 2.0f), new Vector3(0.14f, 3.44f, 0.12f), matBrassTrim, false, false);
                    U.CreateBox($"DoorLintel_{tag}", props, new Vector3(fx, 3.38f, zCenter), new Vector3(0.16f, 0.14f, 4.12f), matBrassTrim, false, false);
                }

                // Storefront crisp framed backlit signboard (zero clipped letters!)
                if (signMat != null)
                {
                    U.CreateBox($"SignFrame_{tag}", props, new Vector3(fx - sideSign * 0.11f, 4.08f, zCenter), new Vector3(0.18f, 0.86f, 3.84f), matBrassTrim, false, false);
                    U.CreateBox($"SignBox_{tag}", props, new Vector3(fx - sideSign * 0.13f, 4.08f, zCenter), new Vector3(0.18f, 0.78f, 3.72f), matDarkRecess, false, false);
                    U.CreateDecalQuad($"SignFace_{tag}", props, new Vector3(signX, 4.08f, zCenter), Quaternion.Euler(0f, faceYaw, 0f), new Vector2(3.56f, 0.70f), signMat);
                }
            }

            // West Wing Storefronts (Z = 6..72) — W3 & W4 are WIDE OPEN walkable shops!
            BuildStorefrontBay("W1_Velvet",  -1f, 11f, 9.5f, 0, matSignVelvet,  matShopRose);
            BuildStorefrontBay("W2_Records", -1f, 21f, 9.5f, 1, matSignRecords, matShopCream);
            BuildStorefrontBay("W3_Books",   -1f, 30f, 8.2f, 2, matSignBooks,   matShopCream);  // WALKABLE #1: Luna Books!
            BuildStorefrontBay("W4_Desks",   -1f, 42f, 14.0f, 2, matSignOpen24, matShopMint);   // WALKABLE #2: 8 Desks Facing Wall!
            BuildStorefrontBay("W5_Shoes",   -1f, 55f, 9.8f, 1, matSignShoes,   matShopCream);
            BuildStorefrontBay("W6_Video",   -1f, 66f, 10.5f, 0, matSignVideo,  matShopMint);

            // East Wing Storefronts (Z = 6..72) — E4 is WIDE OPEN walkable boutique!
            BuildStorefrontBay("E1_Optica",  1f, 11f, 9.5f, 0, matSignOptica,  matShopMint);
            BuildStorefrontBay("E2_Arcade",  1f, 21f, 9.5f, 1, matSignArcade,  matShopRose);
            BuildStorefrontBay("E3_Shoes",   1f, 30f, 8.2f, 1, matSignShoes,   matShopCream);
            BuildStorefrontBay("E4_Manneq",  1f, 42f, 14.0f, 2, matSignVelvet, matShopRose);   // WALKABLE #3: Mannequin Circle Boutique!
            BuildStorefrontBay("E5_Books",   1f, 55f, 9.8f, 0, matSignBooks,   matShopCream);
            BuildStorefrontBay("E6_Closed",  1f, 66f, 10.5f, 1, matSignRecords, matShopMint);

            // --- Rich Shop Interiors (Visible through every window + Walkable inside W3, W4, E4!) ---
            // W1 Velvet Boutique window display
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_CoatRack_V2.fbx", "W1_CoatRack1", new Vector3(-13.4f, 0.01f, 9.2f), 90f, 1.0f, null, false);
            U.SpawnProp(props, "Prop_Mannequin_01_TripodArms", "W1_Manneq", new Vector3(-11.8f, 0.01f, 12.2f), 108f);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_ReceptionDesk_Compact_V2.fbx", "W1_Counter", new Vector3(-13.8f, 0.01f, 13.0f), 90f, 0.9f, null, false);
            // W2 Records partially open shutter (visible racks inside gap!)
            StockShelf("W2_RecShelf1", new Vector3(-13.6f, 0.01f, 19.2f), 90f, 3);
            StockShelf("W2_RecShelf2", new Vector3(-13.6f, 0.01f, 22.8f), 90f, 3);
            // W3 Luna Books (WALKABLE!)
            StockShelf("W3_BookShelf_A", new Vector3(-13.9f, 0.01f, 27.6f), 90f, 3);
            StockShelf("W3_BookShelf_B", new Vector3(-13.9f, 0.01f, 32.4f), 90f, 3);
            StockShelf("W3_BookShelf_C", new Vector3(-12.2f, 0.01f, 32.8f), 0f, 3);
            var w3Desk = U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_ReceptionDesk_Compact_V2.fbx", "W3_Checkout", new Vector3(-13.3f, 0.01f, 29.8f), 90f, 0.85f, null, true);
            if (w3Desk != null)
            {
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_DeskLamp_V2.fbx", "W3_Lamp", new Vector3(-13.1f, 0.88f, 29.5f), 40f, 1.0f, null, false);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_PaperStack_V2.fbx", "W3_Papers", new Vector3(-13.2f, 0.88f, 30.2f), 12f, 1.0f, null, false);
            }
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_WallClock_V2.fbx", "W3_Clock", new Vector3(-14.84f, 2.85f, 30.0f), 90f, 1.2f, null, false);
            // W4 Open 24H (WALKABLE iconic surreal room: 8 desks facing back wall!)
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 4; c++)
                    U.SpawnProp(props, "Prop_OfficeDesk_OakWhite", $"BackWallDesk_{r}_{c}", new Vector3(-13.9f + r * 1.9f, 0.01f, 37.2f + c * 3.1f), -90f);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_WaterCooler_V2.fbx", "W4_Cooler", new Vector3(-11.4f, 0.01f, 36.2f), 180f, 1.0f, null, true);
            // W6 Dream Video showcase
            StockShelf("W6_VhsShelf1", new Vector3(-13.8f, 0.01f, 63.2f), 90f, 3);
            StockShelf("W6_VhsShelf2", new Vector3(-13.8f, 0.01f, 66.2f), 90f, 3);
            StockShelf("W6_VhsShelf3", new Vector3(-13.8f, 0.01f, 69.2f), 90f, 3);
            U.SpawnProp(props, "Prop_Mannequin_03_ArmlessSquareBase", "WindowMannequin_W6", new Vector3(-11.9f, 0.01f, 64.6f), 85f);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_ReceptionDesk_Compact_V2.fbx", "W6_Counter", new Vector3(-12.2f, 0.01f, 68.2f), 90f, 0.9f, null, false);
            // E1 Optica 94 window display
            StockShelf("E1_OptShelf1", new Vector3(13.8f, 0.01f, 9.0f), -90f, 3);
            StockShelf("E1_OptShelf2", new Vector3(13.8f, 0.01f, 13.0f), -90f, 3);
            U.SpawnProp(props, "Prop_Mannequin_02_HeadArmsPedestal", "WindowMannequin_E1", new Vector3(12.0f, 0.01f, 10.6f), -95f);
            // E4 Velvet Co Boutique (WALKABLE iconic mannequin circle + floating chair!)
            U.CreateBox("ShopE_Neon", props, new Vector3(10.35f, 3.44f, 42f), new Vector3(0.06f, 0.10f, 11f), matNeonCyan, false, false);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_CoatRack_V2.fbx", "E4_Rack1", new Vector3(14.0f, 0.01f, 36.8f), -90f, 1.0f, null, true);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_CoatRack_V2.fbx", "E4_Rack2", new Vector3(14.0f, 0.01f, 47.2f), -90f, 1.0f, null, true);
            Vector3 ringCenter = new Vector3(12.9f, 0.01f, 42f);
            for (int m = 0; m < 8; m++)
            {
                float a = (m / 8f) * Mathf.PI * 2f;
                Vector3 mp = ringCenter + new Vector3(Mathf.Cos(a) * 1.80f, 0f, Mathf.Sin(a) * 1.80f);
                float faceIn = Mathf.Atan2(ringCenter.x - mp.x, ringCenter.z - mp.z) * Mathf.Rad2Deg;
                string pf = (m % 3 == 0) ? "Prop_Mannequin_01_TripodArms" : (m % 3 == 1 ? "Prop_Mannequin_02_HeadArmsPedestal" : "Prop_Mannequin_03_ArmlessSquareBase");
                U.SpawnProp(props, pf, $"MallMannequin_{m}", mp, faceIn);
            }
            U.SpawnProp(props, "Prop_OfficeChair", "FloatingMallChair", ringCenter + Vector3.up * 2.55f, 35f, new Vector3(14f, 35f, 172f));
            // E5 East Books display
            StockShelf("E5_BookShelf1", new Vector3(13.8f, 0.01f, 52.8f), -90f, 3);
            StockShelf("E5_BookShelf2", new Vector3(13.8f, 0.01f, 57.2f), -90f, 3);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_LoungeSofa_V2.fbx", "E5_ReadingSofa", new Vector3(12.1f, 0.01f, 55.0f), -90f, 0.9f, null, false);

            // Upper mezzanine 2nd-story dressed shopfronts (rolling shutters + framed upper signs + potted plants!)
            Material[] upperSigns = { matSignVelvet, matSignOptica, matSignBooks, matSignArcade, matSignVideo, matSignRecords };
            for (int ui = 0; ui < 6; ui++)
            {
                float uz = 14f + ui * 14f;
                foreach (float side in new[] { -1f, 1f })
                {
                    string sfx = side < 0f ? "W" : "E";
                    U.CreateTiledBox($"UpperShutter_{sfx}_{uz:F0}", props, new Vector3(side * 14.90f, 6.85f, uz), new Vector3(0.14f, 3.6f, 8.8f), (ui % 2 == 0) ? matShutter : matGlass, 0.7f, false, false);
                    U.CreateBox($"UpperFascia_{sfx}_{uz:F0}", props, new Vector3(side * 14.82f, 8.95f, uz), new Vector3(0.20f, 0.85f, 9.2f), matTealTrim, false, false);
                    U.CreateDecalQuad($"UpperSign_{sfx}_{uz:F0}", props, new Vector3(side * 14.68f, 8.95f, uz), Quaternion.Euler(0f, side < 0 ? -90f : 90f, 0f), new Vector2(3.4f, 0.65f), upperSigns[(ui + (side > 0 ? 2 : 0)) % upperSigns.Length]);
                    U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_PottedPlant_V2.fbx", $"UpperPlant_{sfx}_{uz:F0}", new Vector3(side * 8.4f, 4.98f, uz), uz * 13f, 1.15f, null, false);
                }
            }

            // --- SLEEK MALL DIRECTORY TOTEM (Z = 8.4, clean brushed steel & brass frame!) ---
            var dirKiosk = new GameObject("MallDirectoryBoard").transform;
            dirKiosk.SetParent(props, false);
            dirKiosk.localPosition = new Vector3(-3.3f, 0f, 8.4f);
            dirKiosk.localRotation = Quaternion.Euler(0f, 18f, 0f);
            U.CreateTiledBox("DirPlinth", dirKiosk, new Vector3(0f, 0.14f, 0f), new Vector3(1.52f, 0.28f, 0.42f), matLobbyMarble, 0.7f, true, true);
            U.CreateTiledBox("DirStem", dirKiosk, new Vector3(0f, 0.56f, 0f), new Vector3(1.24f, 0.58f, 0.20f), matSteel, 0.8f, true, true);
            U.CreateBox("DirBezel", dirKiosk, new Vector3(0f, 1.62f, 0f), new Vector3(1.58f, 1.58f, 0.16f), matBrassTrim, true, true);
            U.CreateBox("DirFrame", dirKiosk, new Vector3(0f, 1.62f, 0f), new Vector3(1.50f, 1.50f, 0.18f), matDarkRecess, false, true);
            U.CreateDecalQuad("DirMapFront", dirKiosk, new Vector3(0f, 1.62f, -0.10f), Quaternion.identity, new Vector2(1.40f, 1.40f), matDirMap);
            U.CreateDecalQuad("DirMapBack",  dirKiosk, new Vector3(0f, 1.62f,  0.10f), Quaternion.Euler(0f, 180f, 0f), new Vector2(1.40f, 1.40f), matDirMap);

            // --- STRUCTURALLY REAL MALL ESCALATORS CONNECTED TO COLUMNED MEZZANINE BRIDGES (NO FLOATING SLABS!) ---
            U.CreateDeadEscalator("Escalator_Mezz_W", props, new Vector3(-5.6f, 0f, 14.0f), 0f, 1.50f, 9.6f, 4.82f, matSteel, matDarkRecess, matGlass);
            U.CreateDeadEscalator("Escalator_Mezz_E", props, new Vector3( 5.6f, 0f, 23.6f), 180f, 1.50f, 9.6f, 4.82f, matSteel, matDarkRecess, matGlass);
            // West solid mezzanine landing bridge spanning X = -7.8 .. -4.4 (flush into Mezzanine_W!), supported by 2 grounded columns!
            U.CreateTiledBox("EscLandingBridge_W", walls, new Vector3(-6.1f, 4.80f, 24.8f), new Vector3(3.6f, 0.36f, 2.6f), matPeachWall, 0.45f, true, true);
            U.CreateBox("EscLandingTrim_W", props, new Vector3(-6.1f, 4.80f, 26.12f), new Vector3(3.68f, 0.42f, 0.08f), matTealTrim, false, false);
            U.CreateBox("EscLandingGlassN_W", props, new Vector3(-6.1f, 5.45f, 26.05f), new Vector3(3.5f, 1.0f, 0.06f), matGlass, false, false);
            U.CreateBox("EscLandingRailN_W", props, new Vector3(-6.1f, 5.96f, 26.05f), new Vector3(3.6f, 0.08f, 0.12f), matBrassTrim, false, false);
            U.CreateBox("EscLandingGlassE_W", props, new Vector3(-4.35f, 5.45f, 24.8f), new Vector3(0.06f, 1.0f, 2.5f), matGlass, false, false);
            U.CreateBox("EscLandingRailE_W", props, new Vector3(-4.35f, 5.96f, 24.8f), new Vector3(0.12f, 0.08f, 2.6f), matBrassTrim, false, false);
            U.CreateTiledBox("EscCol_W1", walls, new Vector3(-4.55f, 2.38f, 25.8f), new Vector3(0.42f, 4.76f, 0.42f), matWhiteBeam, 0.5f, true, true);
            U.CreateTiledBox("EscCol_W2", walls, new Vector3(-4.55f, 2.38f, 23.8f), new Vector3(0.42f, 4.76f, 0.42f), matWhiteBeam, 0.5f, true, true);
            U.CreateBox("EscColBase_W1", props, new Vector3(-4.55f, 0.12f, 25.8f), new Vector3(0.54f, 0.24f, 0.54f), matTerrazzoTrim, false, false);
            U.CreateBox("EscColBase_W2", props, new Vector3(-4.55f, 0.12f, 23.8f), new Vector3(0.54f, 0.24f, 0.54f), matTerrazzoTrim, false, false);

            // East solid mezzanine landing bridge spanning X = +4.4 .. +7.8 (flush into Mezzanine_E!), supported by 2 grounded columns!
            U.CreateTiledBox("EscLandingBridge_E", walls, new Vector3(6.1f, 4.80f, 12.8f), new Vector3(3.6f, 0.36f, 2.6f), matPeachWall, 0.45f, true, true);
            U.CreateBox("EscLandingTrim_E", props, new Vector3(6.1f, 4.80f, 11.48f), new Vector3(3.68f, 0.42f, 0.08f), matTealTrim, false, false);
            U.CreateBox("EscLandingGlassS_E", props, new Vector3(6.1f, 5.45f, 11.55f), new Vector3(3.5f, 1.0f, 0.06f), matGlass, false, false);
            U.CreateBox("EscLandingRailS_E", props, new Vector3(6.1f, 5.96f, 11.55f), new Vector3(3.6f, 0.08f, 0.12f), matBrassTrim, false, false);
            U.CreateBox("EscLandingGlassW_E", props, new Vector3(4.35f, 5.45f, 12.8f), new Vector3(0.06f, 1.0f, 2.5f), matGlass, false, false);
            U.CreateBox("EscLandingRailW_E", props, new Vector3(4.35f, 5.96f, 12.8f), new Vector3(0.12f, 0.08f, 2.6f), matBrassTrim, false, false);
            U.CreateTiledBox("EscCol_E1", walls, new Vector3(4.55f, 2.38f, 11.8f), new Vector3(0.42f, 4.76f, 0.42f), matWhiteBeam, 0.5f, true, true);
            U.CreateTiledBox("EscCol_E2", walls, new Vector3(4.55f, 2.38f, 13.8f), new Vector3(0.42f, 4.76f, 0.42f), matWhiteBeam, 0.5f, true, true);
            U.CreateBox("EscColBase_E1", props, new Vector3(4.55f, 0.12f, 11.8f), new Vector3(0.54f, 0.24f, 0.54f), matTerrazzoTrim, false, false);
            U.CreateBox("EscColBase_E2", props, new Vector3(4.55f, 0.12f, 13.8f), new Vector3(0.54f, 0.24f, 0.54f), matTerrazzoTrim, false, false);

            // --- PROMENADE SEATING, PLANTERS, POTTED PLANTS, TRASH BINS & WET FLOOR SIGNS ---
            foreach (float fz in new[] { 10f, 28f, 48f, 68f })
            {
                U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_LoungeBench_V2.fbx", $"MallBench_W_{fz:F0}", new Vector3(-6.7f, 0f, fz),  90f, 1.0f, matBenchWood, true);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_LoungeBench_V2.fbx", $"MallBench_E_{fz:F0}", new Vector3( 6.7f, 0f, fz), -90f, 1.0f, matBenchWood, true);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_TrashBin_V2.fbx", $"MallBin_W_{fz:F0}", new Vector3(-6.7f, 0f, fz + 1.65f), 0f, 1.05f, matSteel, true);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_TrashBin_V2.fbx", $"MallBin_E_{fz:F0}", new Vector3( 6.7f, 0f, fz - 1.65f), 180f, 1.05f, matSteel, true);
            }
            foreach (float pz in new[] { 17f, 38f, 58f, 76f })
            {
                U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_PlanterBox_V2.fbx", $"MallPlanter_W_{pz:F0}", new Vector3(-6.9f, 0f, pz), 90f, 1.0f, null, true);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_PlanterBox_V2.fbx", $"MallPlanter_E_{pz:F0}", new Vector3( 6.9f, 0f, pz), -90f, 1.0f, null, true);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_PottedPlant_V2.fbx", $"MallPlant_W_{pz:F0}", new Vector3(-7.4f, 0f, pz + 1.4f), pz * 17f, 1.15f, null, false);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_PottedPlant_V2.fbx", $"MallPlant_E_{pz:F0}", new Vector3( 7.4f, 0f, pz - 1.4f), pz * 23f, 1.15f, null, false);
            }
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_WetFloorSign_V2.fbx", "MallWetSign_1", new Vector3(-2.6f, 0f, 52.5f), 32f, 1.1f, null, false);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_WetFloorSign_V2.fbx", "MallWetSign_2", new Vector3( 3.1f, 0f, 92.5f), -44f, 1.1f, null, false);

            // --- MULTI-TIER DRY PLAZA FOUNTAIN (Z=60, stepped curb + brass lip + stacked chairs!) ---
            U.CreateCylinder("DryFountain_StepBase", props, new Vector3(0f, 0.14f, 60f), 4.05f, 0.28f, matTerrazzoTrim, true, true);
            U.CreateCylinder("DryFountain_OuterRim", props, new Vector3(0f, 0.50f, 60f), 3.60f, 0.68f, matTealTrim, true, true);
            U.CreateCylinder("DryFountain_CurbCap",  props, new Vector3(0f, 0.88f, 60f), 3.70f, 0.08f, matTerrazzo, false, false);
            U.CreateCylinder("DryFountain_SpirePed", props, new Vector3(0f, 1.15f, 60f), 0.68f, 0.62f, matTealTrim, false, true);
            U.CreateCylinder("DryFountain_SpireBowl", props, new Vector3(0f, 1.50f, 60f), 1.48f, 0.14f, matBrassTrim, false, true);
            U.CreateCylinder("DryFountain_SpireTop", props, new Vector3(0f, 1.98f, 60f), 0.36f, 0.84f, matBrassTrim, false, true);
            // 5 upright chairs resting cleanly ON top of CurbCap (Y=0.92m — zero sinking!)
            for (int ch = 0; ch < 5; ch++)
            {
                float a = (ch / 5f) * Mathf.PI * 2f + 0.3f;
                U.SpawnProp(props, "Prop_OfficeChair", $"FountainChair_Base_{ch}",
                    new Vector3(Mathf.Cos(a) * 2.35f, 0.92f, 60f + Mathf.Sin(a) * 2.35f), a * Mathf.Rad2Deg + 180f);
            }
            // 3 chairs resting cleanly ON the brass SpireBowl (Y=1.57m), leaning inward against SpireTop (zero floating!)
            for (int ch = 0; ch < 3; ch++)
            {
                float a = (ch / 3f) * Mathf.PI * 2f + 0.8f;
                float deg = -a * Mathf.Rad2Deg + 90f;
                U.SpawnProp(props, "Prop_OfficeChair", $"FountainChair_Top_{ch}",
                    new Vector3(Mathf.Cos(a) * 0.92f, 1.57f, 60f + Mathf.Sin(a) * 0.92f), 0f, new Vector3(8f, deg, 0f));
            }

            // --- 2 REAL ARCHITECTURAL 90s ISLAND KIOSKS HOLDING THE 2 BREAKER SWITCHES (EXACT Patch #6!) ---
            int hi = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
            int md = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            var allSwitches = new List<LightSwitch>();

            void BuildRealIslandKiosk(string kName, float centerX, float centerZ, float faceSign, Material signMat, Material neonMat, string swName, Color swLightCol)
            {
                // faceSign: +1 means breaker utility column faces East (+X); -1 faces West (-X)
                var kr = new GameObject(kName).transform;
                kr.SetParent(props, false);
                kr.localPosition = new Vector3(centerX, 0f, centerZ);

                const float kW = 2.2f, kL = 4.0f, hCan = 3.05f;
                // Wrap-around dark marble plinth + warm wood counter + glass vitrine cases on North/South/Outer sides
                U.CreateTiledBox("BasePlinth", kr, new Vector3(0f, 0.08f, 0f), new Vector3(kW + 0.08f, 0.16f, kL + 0.08f), matLobbyMarble, 0.7f, true, true);
                U.CreateTiledBox("Counter_N", kr, new Vector3(0f, 0.54f, kL * 0.5f - 0.32f), new Vector3(kW, 0.90f, 0.64f), matBenchWood, 0.65f, true, true);
                U.CreateTiledBox("Counter_S", kr, new Vector3(0f, 0.54f, -kL * 0.5f + 0.32f), new Vector3(kW, 0.90f, 0.64f), matBenchWood, 0.65f, true, true);
                U.CreateTiledBox("Counter_Back", kr, new Vector3(-faceSign * (kW * 0.5f - 0.32f), 0.54f, 0f), new Vector3(0.64f, 0.90f, kL - 1.28f), matBenchWood, 0.65f, true, true);
                // Countertop terrazzo slabs
                U.CreateTiledBox("Top_N", kr, new Vector3(0f, 1.01f, kL * 0.5f - 0.32f), new Vector3(kW + 0.06f, 0.06f, 0.68f), matTerrazzo, 0.7f, false, true);
                U.CreateTiledBox("Top_S", kr, new Vector3(0f, 1.01f, -kL * 0.5f + 0.32f), new Vector3(kW + 0.06f, 0.06f, 0.68f), matTerrazzo, 0.7f, false, true);
                U.CreateTiledBox("Top_Back", kr, new Vector3(-faceSign * (kW * 0.5f - 0.32f), 1.01f, 0f), new Vector3(0.68f, 0.06f, kL - 1.24f), matTerrazzo, 0.7f, false, true);
                // Display glass vitrines sitting neatly on counters (castShadows = false!)
                U.CreateBox("Vitrine_N_Glass", kr, new Vector3(0f, 1.32f, kL * 0.5f - 0.32f), new Vector3(kW - 0.24f, 0.56f, 0.56f), matGlass, false, false);
                U.CreateBox("Vitrine_S_Glass", kr, new Vector3(0f, 1.32f, -kL * 0.5f + 0.32f), new Vector3(kW - 0.24f, 0.56f, 0.56f), matGlass, false, false);
                U.CreateBox("VitrineCap_N", kr, new Vector3(0f, 1.61f, kL * 0.5f - 0.32f), new Vector3(kW - 0.20f, 0.04f, 0.60f), matBrassTrim, false, false);
                U.CreateBox("VitrineCap_S", kr, new Vector3(0f, 1.61f, -kL * 0.5f + 0.32f), new Vector3(kW - 0.20f, 0.04f, 0.60f), matBrassTrim, false, false);
                // Props inside kiosk: desk lamp, register monitor, paper stack, small key/jewelry boxes
                U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_PC_Monitor_V2.fbx",
                    $"{kName}_PosMonitor", new Vector3(centerX - faceSign * 0.78f, 1.04f, centerZ + 0.5f), faceSign > 0 ? 90f : -90f, 0.85f, null, false);
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_DeskLamp_V2.fbx", $"{kName}_Lamp", new Vector3(centerX - faceSign * 0.76f, 1.04f, centerZ - 0.6f), 0f, 0.95f, null, false);
                U.CreateBox("DisplayTray_N", kr, new Vector3(0f, 1.09f, kL * 0.5f - 0.32f), new Vector3(0.8f, 0.08f, 0.34f), matLobbyMarble, false, false);
                U.CreateBox("DisplayTray_S", kr, new Vector3(0f, 1.09f, -kL * 0.5f + 0.32f), new Vector3(0.8f, 0.08f, 0.34f), matStockC, false, false);

                // 4 sturdy corner brass-collared canopy columns supporting a cohesive layered canopy roof!
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                    {
                        float px = sx * (kW * 0.5f - 0.14f);
                        float pz = sz * (kL * 0.5f - 0.14f);
                        U.CreateBox($"CanopyCol_{sx}_{sz}", kr, new Vector3(px, hCan * 0.5f, pz), new Vector3(0.14f, hCan, 0.14f), matSteel, true, true);
                        U.CreateBox($"ColRing_{sx}_{sz}", kr, new Vector3(px, hCan - 0.14f, pz), new Vector3(0.20f, 0.08f, 0.20f), matBrassTrim, false, false);
                    }
                U.CreateTiledBox("CanopyDeck", kr, new Vector3(0f, hCan + 0.12f, 0f), new Vector3(kW + 0.44f, 0.24f, kL + 0.44f), matTealTrim, 0.55f, true, true);
                U.CreateBox("CanopyBrassBand", kr, new Vector3(0f, hCan + 0.02f, 0f), new Vector3(kW + 0.50f, 0.06f, kL + 0.50f), matBrassTrim, false, false);
                U.CreateBox("CanopyNeonBand", kr, new Vector3(0f, hCan + 0.25f, 0f), new Vector3(kW + 0.48f, 0.06f, kL + 0.48f), neonMat, false, false);
                U.CreateBox("CanopySoffitLight", kr, new Vector3(0f, hCan - 0.01f, 0f), new Vector3(kW - 0.5f, 0.04f, kL - 0.8f), matFluorOn, false, false);

                // Backlit kiosk sign facing promenade center
                float signX = faceSign * (kW * 0.5f + 0.25f);
                U.CreateBox("KioskSignBox", kr, new Vector3(signX, hCan + 0.52f, 0f), new Vector3(0.16f, 0.56f, 2.55f), matDarkRecess, false, false);
                U.CreateDecalQuad("KioskSignFace", kr, new Vector3(signX + faceSign * 0.09f, hCan + 0.52f, 0f),
                    Quaternion.Euler(0f, faceSign > 0f ? -90f : 90f, 0f), new Vector2(2.42f, 0.48f), signMat);

                // Solid structural utility breaker column (clean wide face facing promenade!) — exact Patch #6 mounting!
                float colCenterX = centerX + faceSign * (kW * 0.5f - 0.20f);
                U.CreateTiledBox($"Wall_{kName}_BreakerPillar", walls, new Vector3(colCenterX, 1.50f, centerZ),
                    new Vector3(0.32f, 3.00f, 0.68f), matWhiteBeam, 0.65f, true, true);
                U.CreateBox($"{kName}_PillarTrim", props, new Vector3(colCenterX, 0.14f, centerZ),
                    new Vector3(0.38f, 0.28f, 0.76f), matBrassTrim, false, false);
                float surfX = colCenterX + faceSign * 0.16f;
                Vector3 norm = faceSign > 0f ? Vector3.right : Vector3.left;
                allSwitches.Add(U.BuildWallSwitchZone(zonesRoot, switchesRoot, swName,
                    new Vector3(surfX, 1.25f, centerZ), norm, null, null,
                    new Vector3(centerX + faceSign * 1.6f, 4.4f, centerZ), swLightCol, 28f, 22f, md, 148f, 82f));
            }

            // West Island Kiosk at (-4.3, 32) facing East; East Island Kiosk at (+4.3, 74) facing West!
            BuildRealIslandKiosk("Kiosk_West", -4.3f, 32f,  1f, matSignKioskW, matNeonPink, "West Kiosk Breaker", new Color(1.0f, 0.88f, 0.90f));
            BuildRealIslandKiosk("Kiosk_East",  4.3f, 74f, -1f, matSignKioskE, matNeonCyan, "Plaza Breaker",      new Color(0.86f, 0.96f, 0.98f));

            // =================================================================
            // FOOD COURT AREA (Z = 78..96) — dressed stalls, counters & dining!
            // =================================================================
            BuildStorefrontBay("FC_Burger", -1f, 84f, 8.6f, 1, matSignBurger, matShopCream, foodCourt: true);
            BuildStorefrontBay("FC_Noodle",  1f, 84f, 8.6f, 1, matSignNoodle, matShopRose,  foodCourt: true);
            BuildStorefrontBay("FC_Slush",  -1f, 93f, 8.2f, 1, matSignSlush,  matShopMint,  foodCourt: true);
            BuildStorefrontBay("FC_Cafe",    1f, 93f, 8.2f, 0, matSignCafe,   matShopCream, foodCourt: true);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_PantryCounter_V2.fbx", "FoodCounter_W1", new Vector3(-9.7f, 0f, 84f),  90f, 1.0f, null, true);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_PantryCounter_V2.fbx", "FoodCounter_E1", new Vector3( 9.7f, 0f, 84f), -90f, 1.0f, null, true);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_PantryCounter_V2.fbx", "FoodCounter_W2", new Vector3(-9.7f, 0f, 93f),  90f, 1.0f, null, true);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Furniture_V2/Furn_PantryCounter_V2.fbx", "FoodCounter_E2", new Vector3( 9.7f, 0f, 93f), -90f, 1.0f, null, true);

            // Dining tables & chairs on both sides (clear 7m central promenade!)
            foreach (var tp in new[] { new Vector2(-6.2f, 82f), new Vector2(-6.0f, 89f), new Vector2(6.2f, 82f), new Vector2(6.0f, 89f), new Vector2(6.6f, 94.5f) })
            {
                U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_CoffeeTable_V2.fbx", $"FoodTable_{tp.x:F0}_{tp.y:F0}", new Vector3(tp.x, 0f, tp.y), tp.y * 7f, 1.38f, null, true);
                U.SpawnProp(props, "Prop_OfficeChair", $"FoodChairA_{tp.x:F0}_{tp.y:F0}", new Vector3(tp.x - 1.12f, 0f, tp.y + 0.1f),  82f);
                U.SpawnProp(props, "Prop_OfficeChair", $"FoodChairB_{tp.x:F0}_{tp.y:F0}", new Vector3(tp.x + 1.12f, 0f, tp.y - 0.1f), -94f);
            }
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_TrashBin_V2.fbx", "FoodCourtBin_W", new Vector3(-4.5f, 0f, 86f), 15f, 1.1f, matSteel, true);
            U.SpawnFbxProp(props, "Assets/_Project/Models/Props_Tier3/Prop_TrashBin_V2.fbx", "FoodCourtBin_E", new Vector3( 4.5f, 0f, 86f), -25f, 1.1f, matSteel, true);

            // =================================================================
            // LUXURY 5-ELEVATOR MARBLE & BRASS LOBBY (Z = 104..116, REAL = Bay #4 X=+4.8)
            // =================================================================
            U.CreateTiledBox("LobbyFloorInlay", props, new Vector3(0f, 0.008f, 111.5f), new Vector3(26f, 0.016f, 9.0f), matLobbyMarble, 0.45f, false, false);
            U.CreateBox("LobbyBrassThreshold", props, new Vector3(0f, 0.014f, 107.0f), new Vector3(26f, 0.012f, 0.14f), matBrassTrim, false, false);

            void HangDirectionalSign(string n, float zPos, Material m)
            {
                U.CreateCylinder($"{n}_RodL", ceilings, new Vector3(-2.6f, 7.6f, zPos), 0.03f, 5.2f, matBrassTrim, false, false);
                U.CreateCylinder($"{n}_RodR", ceilings, new Vector3( 2.6f, 7.6f, zPos), 0.03f, 5.2f, matBrassTrim, false, false);
                U.CreateBox($"{n}_Trim", props, new Vector3(0f, 4.95f, zPos), new Vector3(5.96f, 0.96f, 0.16f), matBrassTrim, false, false);
                U.CreateBox($"{n}_Box", props, new Vector3(0f, 4.95f, zPos), new Vector3(5.80f, 0.86f, 0.19f), matDarkRecess, false, true);
                U.CreateDecalQuad($"{n}_Front", props, new Vector3(0f, 4.95f, zPos - 0.10f), Quaternion.identity, new Vector2(5.6f, 0.76f), m);
                U.CreateDecalQuad($"{n}_Back",  props, new Vector3(0f, 4.95f, zPos + 0.10f), Quaternion.Euler(0f, 180f, 0f), new Vector2(5.6f, 0.76f), m);
            }
            HangDirectionalSign("HangingSign_Confuse1", 98.5f,  matDirSign1);
            HangDirectionalSign("HangingSign_Confuse2", 107.5f, matDirSign2);

            float[] bayX = { -9.6f, -4.8f, 0.0f, 4.8f, 9.6f };
            string[] fakeCodes = { "7777", "EEE", "---", "777", "0000" };
            string[] bayPlaques = { "LIFT A  FL 7777", "LIFT A  FL B-2", "LIFT C  FL 14", "LIFT B  FL 777", "LIFT A  FL ---" };

            U.AddTiledElevatorPocketAlongZ(walls, "ExitN", -15.2f, 15.2f, 4.8f, 116.0f, 0f, AtriumH, matLobbyMarble, matBrassTrim, props, createEntryPlug: false, 0.35f);
            U.CreateBox("GuardChalk_RealLiftCue", props, new Vector3(4.8f, 0.018f, 111.5f), new Vector3(0.14f, 0.010f, 3.0f), matChalkArrow, false, false);

            // Luxury marble & brass elevator canopy soffit + mirrored divider piers
            U.CreateTiledBox("LiftLobby_CanopySoffit", ceilings, new Vector3(0f, 3.72f, 114.6f), new Vector3(25.2f, 0.36f, 2.95f), matLobbyMarble, 0.45f, true, true);
            U.CreateBox("LiftLobby_BrassCornice", props, new Vector3(0f, 3.56f, 113.12f), new Vector3(25.3f, 0.12f, 0.10f), matBrassTrim, false, false);
            float[] finXs = { -12.0f, -7.2f, -2.4f, 2.4f, 7.2f, 12.0f };
            for (int f = 0; f < finXs.Length; f++)
            {
                float fx = finXs[f];
                U.CreateTiledBox($"LiftAlcoveFin_{f}", walls, new Vector3(fx, 1.86f, 114.6f), new Vector3(0.46f, 3.72f, 2.75f), matLobbyMarble, 0.45f, true, true);
                U.CreateBox($"LiftFinBrass_{f}", props, new Vector3(fx, 1.86f, 113.20f), new Vector3(0.50f, 3.72f, 0.08f), matBrassTrim, false, false);
                if (f < finXs.Length - 1)
                    U.CreateBox($"AlcoveMirror_R_{f}", props, new Vector3(fx + 0.24f, 1.65f, 114.55f), new Vector3(0.03f, 2.65f, 2.10f), matMirror, false, false);
                if (f > 0)
                    U.CreateBox($"AlcoveMirror_L_{f}", props, new Vector3(fx - 0.24f, 1.65f, 114.55f), new Vector3(0.03f, 2.65f, 2.10f), matMirror, false, false);
            }

            for (int b = 0; b < 5; b++)
            {
                float bx = bayX[b];
                var matPlaque = MakeMallSignMat($"LiftBay_{b}", bayPlaques[b], new Color(0.08f, 0.10f, 0.12f),
                    (b == 3) ? new Color(0.86f, 0.98f, 0.90f) : new Color(1.00f, 0.72f, 0.62f), 0.90f);
                U.CreateBox($"LiftPlaqueTrim_{b}", props, new Vector3(bx, 3.16f, 115.72f), new Vector3(2.48f, 0.50f, 0.12f), matBrassTrim, false, false);
                U.CreateBox($"LiftPlaqueBox_{b}", props, new Vector3(bx, 3.16f, 115.70f), new Vector3(2.38f, 0.42f, 0.14f), matDarkRecess, false, false);
                U.CreateDecalQuad($"LiftPlaqueFace_{b}", props, new Vector3(bx, 3.16f, 115.61f), Quaternion.identity, new Vector2(2.22f, 0.36f), matPlaque);
                U.CreateBox($"LiftAlcoveStrip_{b}", ceilings, new Vector3(bx, 3.52f, 114.6f), new Vector3(1.9f, 0.04f, 0.34f), matFluorOn, false, false);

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
                U.CreateBox("CallPanel", fake.transform, new Vector3(1.38f, 1.18f, -0.04f), new Vector3(0.14f, 0.34f, 0.04f), matBrassTrim, false, false);
                var trig = fake.AddComponent<BoxCollider>();
                trig.isTrigger = true;
                trig.center = new Vector3(0f, 1.25f, -0.55f);
                trig.size = new Vector3(2.1f, 2.4f, 1.2f);
                var comp = fake.AddComponent<Act5FakeElevator>();
                comp.Configure(new Vector3(0f, 0.05f, 84f), 0f, fakeCodes[b]);
            }

            // Box-Projected ReflectionProbes (OnAwake -> 0.00ms/frame!) for glossy terrazzo & lift mirrors!
            U.AddBoxReflectionProbe(root.transform, "ReflProbe_MallAtrium", new Vector3(0f, 3.6f, 44f),  new Vector3(31f, 11f, 92f), new Color(0.84f, 0.82f, 0.82f), 256, 0.85f);
            U.AddBoxReflectionProbe(root.transform, "ReflProbe_MallLifts",  new Vector3(0f, 2.2f, 108f), new Vector3(31f, 10f, 24f), new Color(0.80f, 0.78f, 0.80f), 256, 0.95f);

            // Soft 90s Sun-Bleached Liminal Lighting (7 shadowed lights total: 1 soft overhead Dir + 4 wide Spots + 2 Switch Zone Spots!)
            U.AddAct5DirectionalSun(lights, "Mall_SkylightSun", Quaternion.Euler(72f, -16f, 0f), new Color(0.96f, 0.95f, 0.92f), 1.65f, 0.52f);
            U.AddSpot(lights, "Mall_AtriumSpot_Mid", new Vector3(0f, 9.4f, 44f), Quaternion.Euler(90f, 0f, 0f), new Color(0.98f, 0.96f, 0.94f), 32f, 36f, 156f, 94f, md);
            U.AddSpot(lights, "Mall_FoodCourtSpot",  new Vector3(0f, 9.2f, 86f), Quaternion.Euler(90f, 0f, 0f), new Color(1.00f, 0.95f, 0.90f), 28f, 34f, 154f, 92f, md);
            U.AddSpot(lights, "Mall_PlazaSpot_W", new Vector3(-6f, 9.2f, 106f), Quaternion.Euler(90f, 0f, 0f), new Color(1.0f, 0.94f, 0.96f), 28f, 34f, 154f, 90f, hi);
            U.AddSpot(lights, "Mall_PlazaSpot_E", new Vector3( 6f, 9.2f, 106f), Quaternion.Euler(90f, 0f, 0f), new Color(0.92f, 0.98f, 1.00f), 28f, 34f, 154f, 90f, hi);

            U.AddFloorAmbienceAudio(root.transform, "F25_MallHumAudio", "Assets/_Project/Audio/SFX/SFX_Act5_WarehouseVent_671456.mp3", 0.22f);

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
            cfg.ambientLitSky = new Color(0.56f, 0.55f, 0.58f); cfg.ambientLitEquator = new Color(0.45f, 0.44f, 0.46f); cfg.ambientLitGround = new Color(0.30f, 0.29f, 0.31f);
            cfg.ambientDarkSky = new Color(0.42f, 0.40f, 0.44f); cfg.ambientDarkEquator = new Color(0.33f, 0.31f, 0.34f); cfg.ambientDarkGround = new Color(0.22f, 0.20f, 0.22f);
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
            U.CreateTiledBox("FloorSlab_Crimson", floors, new Vector3(0f, -0.25f, 56f), new Vector3(17.5f, 0.50f, 112.24f), matObsidianFloor, 0.40f, true, true);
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
            U.CreateBox("FloorSlab_WhiteHall", floors, new Vector3(0f, -0.25f, 48f), new Vector3(HalfW * 2f + 1.0f, 0.50f, 96.24f), matWhiteMarble, true, true);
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

            var act5Ids = new HashSet<string>
            {
                "floor_20", "floor_21", "floor_22", "floor_23",
                "floor_24", "floor_25", "floor_26", "floor_27"
            };
            // Ensure Acts 1-4 never drop FloorDef_02_Floor2 ("floor_2")!
            bool hasFloor2 = false;
            var so = new SerializedObject(glm);
            var seq = so.FindProperty("floorSequence");
            // Keep Acts 1-4 (including floor_2!) intact, then append exact Act 5 order!
            var kept = new List<Object>();
            for (int i = 0; i < seq.arraySize; i++)
            {
                var obj = seq.GetArrayElementAtIndex(i).objectReferenceValue as FloorDefinitionSO;
                if (obj == null) continue;
                if (act5Ids.Contains(obj.floorId)) continue; // replace only Act 5 entries (never strip floor_2!)
                if (obj.floorId == "floor_2") hasFloor2 = true;
                kept.Add(obj);
            }
            if (!hasFloor2)
            {
                var f2 = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>($"{DefDir}/FloorDef_02_Floor2.asset");
                if (f2 != null)
                {
                    int insertAt = kept.FindIndex(o => ((FloorDefinitionSO)o).floorId == "floor_3");
                    if (insertAt >= 0) kept.Insert(insertAt, f2);
                }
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

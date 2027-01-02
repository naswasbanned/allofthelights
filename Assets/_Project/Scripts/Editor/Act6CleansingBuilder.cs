using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using U = AllOfTheLights.Editor.Act5RealmGeometryUtil;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Builds Act 6 · F2 — The Cleansing Memory Corridor (Floor_Act6_Cleansing.prefab):
    ///   - 252m straight nostalgic linear spine covering ALL 28 floors of Acts 1–5 + Cleansing Chamber
    ///   - GROUP_A_PreAct4 (Z = -4..117m): Entry + Act 1 (Lobby, F1–F4) + Act 2 (F5–F9 + Brick) + Act 3 (F10–F13)
    ///   - GROUP_B_Act4 (Z = 117..171m): Uncanny Act 4 Pocket Dimension (F14–F19) — hides Pre & Post groups while inside!
    ///   - GROUP_C_PostAct4 (Z = 171..248m): All 8 unique Act 5 floors (F20–F27) + Pure-White Cleansing Chamber (LIM-05)
    ///   - Automatically reached after choosing the unlocked Light Lift (LUX) in Act 6 · F1, and also in [Tab] Floor Preview!
    ///
    /// Menu: All of the Lights -> Build Act 6 Cleansing Memory Corridor (All 28 Floors)
    /// </summary>
    public static class Act6CleansingBuilder
    {
        private const string MatDir   = "Assets/_Project/Materials/Act6_Cleansing";
        private const string FloorDir = "Assets/_Project/Prefabs/Floors";
        private const string CfgDir   = "Assets/_Project/ScriptableObjects";
        private const string DefDir   = "Assets/_Project/ScriptableObjects/Floors";
        private const string ScenePath = "Assets/_Project/Scenes/Greybox_CoreLoop.unity";
        private const string PropDir  = "Assets/_Project/Prefabs/Props";

        [MenuItem("All of the Lights/Build Act 6 Cleansing Memory Corridor (All 28 Floors)")]
        public static void BuildMenu()
        {
            Debug.Log($"[Act6CleansingBuilder] {BuildAll()}");
        }

        public static string BuildAll()
        {
            EnsureDir(MatDir);
            var m = BuildMaterials();
            var def = BuildCleansingFloorPrefab(m);
            WireIntoSequence(def);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return $"Built Act 6 Cleansing Memory Corridor ({def.floorDisplayCode} · {def.floorTitle}) covering all 28 floors + Uncanny Act 4 Dimension!";
        }

        private static void EnsureDir(string assetPath)
        {
            string full = Path.GetFullPath(assetPath);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
        }

        // =====================================================================
        // 1. MATERIALS (Reusing Project CC0 PBR Textures + Bespoke Act 1–6 Palette)
        // =====================================================================
        private struct Mats
        {
            public Material pureWhite, pureWhiteGlow, satinPlatinum, darkObsidian;
            public Material lobbyPlaster, lobbyRug, lobbyMahogany;
            public Material act1Plaster, act1Charcoal, act1Tile, act1Ceil, act1Aero, act1Glass, act1Fluor, act1Moon, act1Oak, act1Emerald, act1Steel, act1Mug;
            public Material act2Plaster, act2Concrete, act2Brick, act2GreenGlow, act2DarkWood, act2CrimsonStain;
            public Material act3Concrete, act3Plank, act3Chain, act3Hazard, act3CrimsonGlow, act3ColdLight;
            public Material act4Limestone, act4Brass, act4Grating, act4Vine, act4Glass, act4Tower, act4GoldGlow, act4PoolReflect, act4Asphalt, act4HeliYellow;
            public Material act5YellowWall, act5YellowCarpet, act5GreenTile, act5GreenPipe, act5GalleryWall;
            public Material act5PoolTile, act5PoolWater, act5CaveRock, act5PlayRed, act5PlayBlue, act5PlayYellow, act5PlayGreen;
            public Material act5CasinoCarpet, act5CasinoGold, act5CasinoNeon, act5RedVelvet, act5RedGlow, act5KeycardWall, act5KeycardCyan;

            // Authentic real project materials reused directly for 1:1 floor nostalgia (Batch 1: Act 1–3)!
            public Material realHotelSign, realCarpetLobby, realExitSign, realStairsOpen, realStairsLocked;
            public Material realVentWarning, realGlassMoon, realNightSkyMoon, realWallAct1, realFloorAct1, realCeilAct1, realAeroStripe;
            public Material realFloorAct2, realWallAct2, realCeilAct2, realDoorAct2, realDoorFrame, realBrickWall, realBloodStain, realBloodPrints;
            public Material realBrutalistWall, realPlankWood, realChainLink, realElevMetal, realElevBrass, realElevDark;

            // Batch 2 — Authentic Act 4 materials
            public Material realA4FloorWarm, realA4ConcreteWarm, realA4FloorDark, realA4Moss, realA4MossDark;
            public Material realA4Grating, realA4Steel, realA4Brass, realA4Hazard, realA4CraneYellow;
            public Material realA4Water, realA4Helipad, realA4SkylineGolden, realA4SkylineNear, realA4CloudSea;

            // Batch 2 — Authentic Act 5 materials (F20–F27) & Act 6/7 Cleansing materials
            public Material realF20Wallpaper, realF20Carpet, realF20Ceiling, realF20Skirting, realF20Fluoro;
            public Material realF21Bunker, realF21Sky, realF21SkyPanel, realF21Sidewalk, realF21Turf, realF21Hedge, realF21HouseSage, realF21HouseCream, realF21Roof, realF21WinWarm, realF21TrimWhite;
            public Material realF22Concrete, realF22Floor, realF22DarkSteel, realF22GreenLed, realF22AmberHum, realF22Chalk;
            public Material realF23PoolTile, realF23FloorTile, realF23Water, realF23SkyGlow, realF23Terracotta, realF23Depth12M, realF23NoDiving;
            public Material realF24Basalt, realF24DampStone, realF24Mulch, realF24Moss, realF24Red, realF24Blue, realF24Yellow, realF24Green, realF24WorkLamp, realF24Hopscotch;
            public Material realF25CarpetRed, realF25Mahogany, realF25Gold, realF25CeilIndigo, realF25CeilGold, realF25SlotReels, realF25Sign777, realF25SignWelcome, realF25Roulette, realF25NeonMag, realF25NeonCyan, realF25AmberLED, realF25WalkGlass;
            public Material realF26Wallpaper, realF26Obsidian, realF26Runner, realF26Mahogany, realF26CeilWood, realF26Brass, realF26CrimsonNeon, realF26ClockDial;
            public Material realF27Marble, realF27WhiteWall, realF27Chrome, realF27LightSlit, realF27VitrineGlass, realF27WarnWall, realF27GuardBadge, realF27Relic;
            public Material realA6Ceramic, realA6Platinum;
        }

        private static Material LoadRealMat(string fileName, Material fallback)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/{fileName}") ?? fallback;
        }

        private static Material MakeLit(string name, Color col, float smooth, float metal,
            string baseTex = null, string nrmTex = null, Vector2? tile = null, Color? emit = null, bool transparent = false)
        {
            string path = $"{MatDir}/{name}.mat";
            Shader shd = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shd); AssetDatabase.CreateAsset(m, path); }
            else m.shader = shd;

            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);

            Texture2D bMap = !string.IsNullOrEmpty(baseTex) ? AssetDatabase.LoadAssetAtPath<Texture2D>(baseTex) : null;
            m.SetTexture("_BaseMap", bMap);
            if (bMap != null && tile.HasValue) m.SetTextureScale("_BaseMap", tile.Value);

            Texture2D nMap = !string.IsNullOrEmpty(nrmTex) ? AssetDatabase.LoadAssetAtPath<Texture2D>(nrmTex) : null;
            m.SetTexture("_BumpMap", nMap);
            if (nMap != null)
            {
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_BumpScale", 0.55f);
                if (tile.HasValue) m.SetTextureScale("_BumpMap", tile.Value);
            }
            else m.DisableKeyword("_NORMALMAP");

            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                m.SetFloat("_Surface", 0f);
                m.SetFloat("_ZWrite", 1f);
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = -1;
            }

            if (emit.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emit.Value);
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(m);
            return m;
        }

        private static Mats BuildMaterials()
        {
            const string t107 = "Assets/_Project/Textures/PBR/Tiles107_1K-JPG_Color.jpg";
            const string t107n = "Assets/_Project/Textures/PBR/Tiles107_1K-JPG_NormalGL.jpg";
            const string t141 = "Assets/_Project/Textures/PBR/Tiles141_1K-JPG_Color.jpg";
            const string t141n = "Assets/_Project/Textures/PBR/Tiles141_1K-JPG_NormalGL.jpg";
            const string c033 = "Assets/_Project/Textures/PBR/Concrete033_1K-JPG_Color.jpg";
            const string c033n = "Assets/_Project/Textures/PBR/Concrete033_1K-JPG_NormalGL.jpg";
            const string p003 = "Assets/_Project/Textures/PBR/Plaster003_1K-JPG_Color.jpg";
            const string p003n = "Assets/_Project/Textures/PBR/Plaster003_1K-JPG_NormalGL.jpg";
            const string cer = "Assets/_Project/Textures/Act6_7/Tex_Act6_CeramicPanel_Albedo.png";
            const string cern = "Assets/_Project/Textures/Act6_7/Tex_Act6_CeramicPanel_Normal.png";

            var r = new Mats();
            r.pureWhite     = MakeLit("Mat_Cln_PureWhite",     new Color(0.95f, 0.96f, 0.98f), 0.36f, 0f, cer, cern, new Vector2(2f, 2f));
            r.pureWhiteGlow = MakeLit("Mat_Cln_PureWhiteGlow", new Color(0.99f, 0.995f, 1.0f), 0.25f, 0f, emit: new Color(0.96f, 0.98f, 1.0f) * 2.6f);
            r.satinPlatinum = MakeLit("Mat_Cln_SatinPlatinum", new Color(0.78f, 0.82f, 0.87f), 0.72f, 0.84f);
            r.darkObsidian  = MakeLit("Mat_Cln_DarkObsidian",  new Color(0.05f, 0.055f, 0.065f), 0.30f, 0.30f);

            // Act 1
            r.lobbyPlaster  = MakeLit("Mat_Cln_LobbyPlaster",  new Color(0.88f, 0.83f, 0.74f), 0.14f, 0f, p003, p003n, new Vector2(2f, 2f));
            r.lobbyRug      = MakeLit("Mat_Cln_LobbyRug",      new Color(0.54f, 0.32f, 0.18f), 0.08f, 0f);
            r.lobbyMahogany = MakeLit("Mat_Cln_LobbyMahogany", new Color(0.32f, 0.16f, 0.10f), 0.44f, 0.05f);
            r.act1Plaster   = MakeLit("Mat_Cln_Act1Plaster",   new Color(0.86f, 0.88f, 0.90f), 0.12f, 0f, p003, p003n, new Vector2(2f, 2f));
            r.act1Charcoal  = MakeLit("Mat_Cln_Act1Charcoal",  new Color(0.16f, 0.19f, 0.22f), 0.28f, 0.10f);
            r.act1Tile      = MakeLit("Mat_Cln_Act1Tile",      new Color(0.66f, 0.70f, 0.74f), 0.30f, 0f, t107, t107n, new Vector2(3f, 4f));
            r.act1Ceil      = MakeLit("Mat_Cln_Act1Ceil",      new Color(0.58f, 0.61f, 0.64f), 0.08f, 0f);
            r.act1Aero      = MakeLit("Mat_Cln_Act1Aero",      new Color(0.36f, 0.72f, 0.84f), 0.56f, 0.15f);
            r.act1Glass     = MakeLit("Mat_Cln_Act1Glass",     new Color(0.45f, 0.78f, 0.88f, 0.22f), 0.86f, 0f, transparent: true);
            r.act1Fluor     = MakeLit("Mat_Cln_Act1Fluor",     new Color(0.98f, 0.95f, 0.86f), 0.30f, 0f, emit: new Color(1.0f, 0.94f, 0.80f) * 2.6f);
            r.act1Moon      = MakeLit("Mat_Cln_Act1Moon",      new Color(0.48f, 0.72f, 0.96f), 0.40f, 0f, emit: new Color(0.46f, 0.72f, 0.98f) * 2.0f);
            r.act1Oak       = MakeLit("Mat_Cln_Act1Oak",       new Color(0.58f, 0.42f, 0.28f), 0.34f, 0f);
            r.act1Emerald   = MakeLit("Mat_Cln_Act1Emerald",   new Color(0.18f, 0.95f, 0.58f), 0.40f, 0f, emit: ArtPalette.SwitchLedGreen * 2.4f);
            r.act1Steel     = MakeLit("Mat_Cln_Act1Steel",     new Color(0.54f, 0.58f, 0.63f), 0.64f, 0.82f);
            r.act1Mug       = MakeLit("Mat_Cln_Act1Mug",       new Color(0.92f, 0.88f, 0.82f), 0.62f, 0f);

            // Act 2
            r.act2Plaster   = MakeLit("Mat_Cln_Act2Plaster",   new Color(0.55f, 0.54f, 0.50f), 0.12f, 0f, p003, p003n, new Vector2(2f, 2f));
            r.act2Concrete  = MakeLit("Mat_Cln_Act2Concrete",  new Color(0.32f, 0.34f, 0.36f), 0.28f, 0f, t141, t141n, new Vector2(3f, 4f));
            r.act2Brick     = MakeLit("Mat_Cln_Act2Brick",     new Color(0.42f, 0.17f, 0.13f), 0.12f, 0f, p003, p003n, new Vector2(3f, 3f));
            r.act2GreenGlow = MakeLit("Mat_Cln_Act2GreenGlow", new Color(0.52f, 0.95f, 0.58f), 0.30f, 0f, emit: new Color(0.48f, 0.95f, 0.56f) * 2.2f);
            r.act2DarkWood  = MakeLit("Mat_Cln_Act2DarkWood",  new Color(0.24f, 0.16f, 0.11f), 0.26f, 0f);
            r.act2CrimsonStain = MakeLit("Mat_Cln_Act2Stain",  new Color(0.28f, 0.04f, 0.04f), 0.45f, 0f);

            // Act 3
            r.act3Concrete  = MakeLit("Mat_Cln_Act3Concrete",  new Color(0.36f, 0.38f, 0.40f), 0.14f, 0f, c033, c033n, new Vector2(2f, 2f));
            r.act3Plank     = MakeLit("Mat_Cln_Act3Plank",     new Color(0.46f, 0.33f, 0.20f), 0.16f, 0f);
            r.act3Chain     = MakeLit("Mat_Cln_Act3Chain",     new Color(0.22f, 0.25f, 0.28f), 0.55f, 0.85f);
            r.act3Hazard    = MakeLit("Mat_Cln_Act3Hazard",    new Color(0.86f, 0.64f, 0.14f), 0.32f, 0f);
            r.act3CrimsonGlow = MakeLit("Mat_Cln_Act3Crimson", new Color(0.88f, 0.16f, 0.14f), 0.35f, 0f, emit: new Color(0.95f, 0.18f, 0.14f) * 2.6f);
            r.act3ColdLight = MakeLit("Mat_Cln_Act3ColdLight", new Color(0.80f, 0.88f, 0.98f), 0.30f, 0f, emit: new Color(0.80f, 0.90f, 1.0f) * 2.2f);

            // Act 4
            r.act4Limestone = MakeLit("Mat_Cln_Act4Limestone", new Color(0.84f, 0.79f, 0.70f), 0.22f, 0f, p003, p003n, new Vector2(2f, 2f));
            r.act4Brass     = MakeLit("Mat_Cln_Act4Brass",     new Color(0.80f, 0.62f, 0.28f), 0.74f, 0.88f);
            r.act4Grating   = MakeLit("Mat_Cln_Act4Grating",   new Color(0.26f, 0.29f, 0.33f), 0.54f, 0.78f, c033, c033n, new Vector2(4f, 4f));
            r.act4Vine      = MakeLit("Mat_Cln_Act4Vine",      new Color(0.18f, 0.40f, 0.20f), 0.18f, 0f);
            r.act4Glass     = MakeLit("Mat_Cln_Act4Glass",     new Color(0.74f, 0.88f, 0.96f, 0.22f), 0.90f, 0f, transparent: true);
            r.act4Tower     = MakeLit("Mat_Cln_Act4Tower",     new Color(0.56f, 0.53f, 0.50f), 0.22f, 0.10f);
            r.act4GoldGlow  = MakeLit("Mat_Cln_Act4GoldGlow",  new Color(1.00f, 0.86f, 0.56f), 0.30f, 0f, emit: new Color(1.00f, 0.84f, 0.54f) * 2.6f);
            r.act4PoolReflect = MakeLit("Mat_Cln_Act4Pool",    new Color(0.28f, 0.58f, 0.66f, 0.76f), 0.92f, 0.05f, transparent: true);
            r.act4Asphalt   = MakeLit("Mat_Cln_Act4Asphalt",   new Color(0.22f, 0.23f, 0.25f), 0.16f, 0f, c033, c033n, new Vector2(3f, 3f));
            r.act4HeliYellow = MakeLit("Mat_Cln_Act4HeliYel",  new Color(0.92f, 0.74f, 0.18f), 0.28f, 0f);

            // Act 5 (All 8 Unique Floors!)
            r.act5YellowWall   = MakeLit("Mat_Cln_Act5Yellow",   new Color(0.76f, 0.67f, 0.34f), 0.14f, 0f, p003, p003n, new Vector2(3f, 2f));
            r.act5YellowCarpet = MakeLit("Mat_Cln_Act5YCarpet",  new Color(0.48f, 0.42f, 0.26f), 0.06f, 0f);
            r.act5GreenTile    = MakeLit("Mat_Cln_Act5GreenBsm", new Color(0.18f, 0.34f, 0.25f), 0.34f, 0f, t141, t141n, new Vector2(3f, 3f));
            r.act5GreenPipe    = MakeLit("Mat_Cln_Act5Pipe",     new Color(0.22f, 0.34f, 0.28f), 0.60f, 0.78f);
            r.act5GalleryWall  = MakeLit("Mat_Cln_Act5Gallery",  new Color(0.84f, 0.86f, 0.88f), 0.26f, 0f);
            r.act5PoolTile     = MakeLit("Mat_Cln_Act5PoolTile", new Color(0.88f, 0.94f, 0.96f), 0.76f, 0f, t107, t107n, new Vector2(4f, 4f));
            r.act5PoolWater    = MakeLit("Mat_Cln_Act5PoolWtr",  new Color(0.20f, 0.76f, 0.80f, 0.62f), 0.94f, 0.04f, transparent: true);
            r.act5CaveRock     = MakeLit("Mat_Cln_Act5CaveRock", new Color(0.18f, 0.17f, 0.19f), 0.08f, 0f, c033, c033n, new Vector2(2f, 2f));
            r.act5PlayRed      = MakeLit("Mat_Cln_PlayRed",      new Color(0.88f, 0.20f, 0.22f), 0.56f, 0f);
            r.act5PlayBlue     = MakeLit("Mat_Cln_PlayBlue",     new Color(0.18f, 0.48f, 0.90f), 0.56f, 0f);
            r.act5PlayYellow   = MakeLit("Mat_Cln_PlayYellow",   new Color(0.95f, 0.78f, 0.18f), 0.56f, 0f);
            r.act5PlayGreen    = MakeLit("Mat_Cln_PlayGreen",    new Color(0.22f, 0.76f, 0.38f), 0.56f, 0f);
            r.act5CasinoCarpet = MakeLit("Mat_Cln_CasinoCarpet", new Color(0.46f, 0.08f, 0.11f), 0.08f, 0f);
            r.act5CasinoGold   = MakeLit("Mat_Cln_CasinoGold",   new Color(0.86f, 0.68f, 0.26f), 0.78f, 0.90f);
            r.act5CasinoNeon   = MakeLit("Mat_Cln_CasinoNeon",   new Color(1.00f, 0.78f, 0.24f), 0.35f, 0f, emit: new Color(1.00f, 0.74f, 0.18f) * 2.8f);
            r.act5RedVelvet    = MakeLit("Mat_Cln_RedVelvet",    new Color(0.56f, 0.06f, 0.08f), 0.14f, 0f);
            r.act5RedGlow      = MakeLit("Mat_Cln_RedGlow",      new Color(0.95f, 0.22f, 0.20f), 0.30f, 0f, emit: new Color(0.95f, 0.18f, 0.16f) * 2.4f);
            r.act5KeycardWall  = MakeLit("Mat_Cln_KeycardWall",  new Color(0.18f, 0.21f, 0.25f), 0.45f, 0.30f);
            r.act5KeycardCyan  = MakeLit("Mat_Cln_KeycardCyan",  new Color(0.26f, 0.88f, 1.00f), 0.35f, 0f, emit: new Color(0.24f, 0.88f, 1.00f) * 2.8f);

            // Load authentic game materials from Assets/_Project/Materials/ for 1:1 Batch 1 fidelity!
            r.realHotelSign    = LoadRealMat("Mat_HotelSignFace.mat", r.act4GoldGlow);
            r.realCarpetLobby  = LoadRealMat("Mat_CarpetLobby.mat", r.lobbyRug);
            r.realExitSign     = LoadRealMat("Mat_ExitSignFace.mat", r.act1Emerald);
            r.realStairsOpen   = LoadRealMat("Mat_StairsOpenFace.mat", r.act1Emerald);
            r.realStairsLocked = LoadRealMat("Mat_StairsLockedFace.mat", r.act3CrimsonGlow);
            r.realVentWarning  = LoadRealMat("Mat_VentWarning.mat", r.act3Hazard);
            r.realGlassMoon    = LoadRealMat("Mat_GlassMoonlight.mat", r.act1Glass);
            r.realNightSkyMoon = LoadRealMat("Mat_NightSky_MoonSide.mat", r.act1Moon);
            r.realWallAct1     = LoadRealMat("Mat_Wall.mat", r.act1Plaster);
            r.realFloorAct1    = LoadRealMat("Mat_Floor.mat", r.act1Tile);
            r.realCeilAct1     = LoadRealMat("Mat_Ceiling.mat", r.act1Ceil);
            r.realAeroStripe   = LoadRealMat("Mat_WallAccentAero.mat", r.act1Aero);
            r.realFloorAct2    = LoadRealMat("Mat_Floor_Act2.mat", r.act2Concrete);
            r.realWallAct2     = LoadRealMat("Mat_Wall_Act2.mat", r.act2Plaster);
            r.realCeilAct2     = LoadRealMat("Mat_Ceiling_Act2.mat", r.act2Plaster);
            r.realDoorAct2     = LoadRealMat("Mat_Door_Act2.mat", r.act2DarkWood);
            r.realDoorFrame    = LoadRealMat("Mat_DoorFrame.mat", r.act1Charcoal);
            r.realBrickWall    = LoadRealMat("Mat_BrickWall.mat", r.act2Brick);
            r.realBloodStain   = LoadRealMat("Mat_BloodStain.mat", r.act2CrimsonStain);
            r.realBloodPrints  = LoadRealMat("Mat_BloodPrints.mat", r.act2CrimsonStain);
            r.realBrutalistWall= LoadRealMat("Mat_BrutalistWall.mat", r.act3Concrete);
            r.realPlankWood    = LoadRealMat("Mat_PlankWood.mat", r.act3Plank);
            r.realChainLink    = LoadRealMat("Mat_ChainLink.mat", r.act3Chain);
            r.realElevMetal    = LoadRealMat("Mat_ElevatorMetal.mat", r.act1Steel);
            r.realElevBrass    = LoadRealMat("Mat_ElevatorBrassTrim.mat", r.act4Brass);
            r.realElevDark     = LoadRealMat("Mat_ElevatorDarkRecess.mat", r.act1Charcoal);

            // Batch 2 — Authentic Act 4 materials
            r.realA4FloorWarm     = LoadRealMat("Mat_Act4_FloorWarm.mat", r.act4Limestone);
            r.realA4ConcreteWarm  = LoadRealMat("Mat_Act4_ConcreteWarm.mat", r.act4Limestone);
            r.realA4FloorDark     = LoadRealMat("Mat_Act4_FloorDark.mat", r.act4Asphalt);
            r.realA4Moss          = LoadRealMat("Mat_Act4_Moss.mat", r.act4Vine);
            r.realA4MossDark      = LoadRealMat("Mat_Act4_MossDark.mat", r.act4Vine);
            r.realA4Grating       = LoadRealMat("Mat_Act4_Grating.mat", r.act4Grating);
            r.realA4Steel         = LoadRealMat("Mat_Act4_Steel.mat", r.act1Steel);
            r.realA4Brass         = LoadRealMat("Mat_Act4_Brass.mat", r.act4Brass);
            r.realA4Hazard        = LoadRealMat("Mat_Act4_Hazard.mat", r.act3Hazard);
            r.realA4CraneYellow   = LoadRealMat("Mat_Act4_CraneYellow.mat", r.act3Hazard);
            r.realA4Water         = LoadRealMat("Mat_Act4_Water.mat", r.act4PoolReflect);
            r.realA4Helipad       = LoadRealMat("Mat_Act4_Helipad.mat", r.act4Asphalt);
            r.realA4SkylineGolden = LoadRealMat("Mat_Act4_SkylineGolden.mat", r.act4Tower);
            r.realA4SkylineNear   = LoadRealMat("Mat_Act4_SkylineNear.mat", r.act4Tower);
            r.realA4CloudSea      = LoadRealMat("Mat_Act4_CloudSeaDay.mat", r.act4Limestone);

            // Batch 2 — Authentic Act 5 materials (F20–F27) & Act 6/7 Cleansing
            r.realF20Wallpaper = LoadRealMat("Act5/Mat_Act5_Wallpaper.mat", r.act5YellowWall);
            r.realF20Carpet    = LoadRealMat("Act5/Mat_Act5_Carpet.mat", r.act5YellowCarpet);
            r.realF20Ceiling   = LoadRealMat("Act5/Mat_Act5_Ceiling.mat", r.act1Ceil);
            r.realF20Skirting  = LoadRealMat("Act5/Mat_Act5_Skirting.mat", r.act2DarkWood);
            r.realF20Fluoro    = LoadRealMat("Act5/Mat_Act5_FluoroPanel.mat", r.act1Fluor);

            r.realF21Bunker    = LoadRealMat("Act5/Mat_Sub_BunkerConcrete.mat", r.act3Concrete);
            r.realF21Sky       = LoadRealMat("Act5/Mat_Sub_PaintedSky.mat", r.act1Ceil);
            r.realF21SkyPanel  = LoadRealMat("Act5/Mat_Sub_SkyPanel.mat", r.act1Fluor);
            r.realF21Sidewalk  = LoadRealMat("Act5/Mat_Sub_Sidewalk.mat", r.act1Tile);
            r.realF21Turf      = LoadRealMat("Act5/Mat_Sub_Astroturf.mat", r.act5GreenTile);
            r.realF21Hedge     = LoadRealMat("Act5/Mat_Sub_Hedge.mat", r.act4Vine);
            r.realF21HouseSage = LoadRealMat("Act5/Mat_Sub_HouseSage.mat", r.act5GreenTile);
            r.realF21HouseCream= LoadRealMat("Act5/Mat_Sub_HouseCream.mat", r.lobbyPlaster);
            r.realF21Roof      = LoadRealMat("Act5/Mat_Sub_Roof.mat", r.act2DarkWood);
            r.realF21WinWarm   = LoadRealMat("Act5/Mat_Sub_WindowWarm.mat", r.act1Fluor);
            r.realF21TrimWhite = LoadRealMat("Act5/Mat_Sub_TrimWhite.mat", r.pureWhite);

            r.realF22Concrete  = LoadRealMat("Act5_Realms/Mat_F22_Concrete.mat", r.act5GalleryWall);
            r.realF22Floor     = LoadRealMat("Act5_Realms/Mat_F22_Floor.mat", r.act1Tile);
            r.realF22DarkSteel = LoadRealMat("Act5_Realms/Mat_F22_DarkSteel.mat", r.act1Charcoal);
            r.realF22GreenLed  = LoadRealMat("Act5_Realms/Mat_F22_GreenLedBar.mat", r.act1Emerald);
            r.realF22AmberHum  = LoadRealMat("Act5_Realms/Mat_F22_AmberHum.mat", r.act4GoldGlow);
            r.realF22Chalk     = LoadRealMat("Act5_Realms/Mat_F22_ChalkMural.mat", r.act5GalleryWall);

            r.realF23PoolTile   = LoadRealMat("Act5/Poolrooms_V4/Mat_V4_PoolTile.mat", r.act5PoolTile);
            r.realF23FloorTile  = LoadRealMat("Act5/Poolrooms_V4/Mat_V4_FloorTile.mat", r.act5PoolTile);
            r.realF23Water      = LoadRealMat("Act5/Poolrooms_V4/Mat_V4_Water.mat", r.act5PoolWater);
            r.realF23SkyGlow    = LoadRealMat("Act5/Poolrooms_V4/Mat_V4_SkyGlow.mat", r.pureWhiteGlow);
            r.realF23Terracotta = LoadRealMat("Act5/Mat_Pool_Terracotta.mat", r.act4Brass);
            r.realF23Depth12M   = LoadRealMat("Act5_Details/Mat_Det_Pool_12M.mat", r.act5PoolTile);
            r.realF23NoDiving   = LoadRealMat("Act5_Details/Mat_Det_Pool_NoDiving.mat", r.act5PoolTile);

            r.realF24Basalt    = LoadRealMat("Act5_Realms/Mat_F24_BasaltRock.mat", r.act5CaveRock);
            r.realF24DampStone = LoadRealMat("Act5_Realms/Mat_F24_DampStone.mat", r.act5CaveRock);
            r.realF24Mulch     = LoadRealMat("Act5_Realms/Mat_F24_RubberMulch.mat", r.act2DarkWood);
            r.realF24Moss      = LoadRealMat("Act5_Realms/Mat_F24_CaveMoss.mat", r.act4Vine);
            r.realF24Red       = LoadRealMat("Act5_Realms/Mat_F24_PlasticRed.mat", r.act5PlayRed);
            r.realF24Blue      = LoadRealMat("Act5_Realms/Mat_F24_PlasticBlue.mat", r.act5PlayBlue);
            r.realF24Yellow    = LoadRealMat("Act5_Realms/Mat_F24_PlasticYellow.mat", r.act5PlayYellow);
            r.realF24Green     = LoadRealMat("Act5_Realms/Mat_F24_PlasticGreen.mat", r.act5PlayGreen);
            r.realF24WorkLamp  = LoadRealMat("Act5_Realms/Mat_F24_WorkLampGlow.mat", r.act1Fluor);
            r.realF24Hopscotch = LoadRealMat("Act5_Details/Mat_Det_F24_ChalkHopscotch.mat", r.act5CaveRock);

            r.realF25CarpetRed   = LoadRealMat("Casino777/Mat_C777_CarpetRed.mat", r.act5CasinoCarpet);
            r.realF25Mahogany    = LoadRealMat("Casino777/Mat_C777_Mahogany.mat", r.lobbyMahogany);
            r.realF25Gold        = LoadRealMat("Casino777/Mat_C777_Gold.mat", r.act5CasinoGold);
            r.realF25CeilIndigo  = LoadRealMat("Casino777/Mat_C777_CeilIndigo.mat", r.act1Charcoal);
            r.realF25CeilGold    = LoadRealMat("Casino777/Mat_C777_CeilGold.mat", r.act5CasinoGold);
            r.realF25SlotReels   = LoadRealMat("Casino777/Mat_C777_SlotReels.mat", r.act5CasinoNeon);
            r.realF25Sign777     = LoadRealMat("Casino777/Mat_C777_SignCasino777.mat", r.act5CasinoNeon);
            r.realF25SignWelcome = LoadRealMat("Casino777/Mat_C777_SignWelcome.mat", r.act5CasinoNeon);
            r.realF25Roulette    = LoadRealMat("Casino777/Mat_C777_RouletteWheel.mat", r.act5CasinoGold);
            r.realF25NeonMag     = LoadRealMat("Casino777/Mat_C777_NeonMagenta.mat", r.act5CasinoNeon);
            r.realF25NeonCyan    = LoadRealMat("Casino777/Mat_C777_NeonCyan.mat", r.act5KeycardCyan);
            r.realF25AmberLED    = LoadRealMat("Casino777/Mat_C777_AmberLED.mat", r.act5CasinoNeon);
            r.realF25WalkGlass   = LoadRealMat("Casino777/Mat_C777_WalkGlass.mat", r.act4Glass);

            r.realF26Wallpaper   = LoadRealMat("Act5_Realms/Mat_F26_CrimsonWallpaper.mat", r.act5RedVelvet);
            r.realF26Obsidian    = LoadRealMat("Act5_Realms/Mat_F26_ObsidianMarble.mat", r.darkObsidian);
            r.realF26Runner      = LoadRealMat("Act5_Realms/Mat_F26_RunnerCarpet.mat", r.act5RedVelvet);
            r.realF26Mahogany    = LoadRealMat("Act5_Realms/Mat_F26_DarkMahogany.mat", r.lobbyMahogany);
            r.realF26CeilWood    = LoadRealMat("Act5_Realms/Mat_F26_BlackenedWood.mat", r.act1Charcoal);
            r.realF26Brass       = LoadRealMat("Act5_Realms/Mat_F26_AntiqueBrass.mat", r.act4Brass);
            r.realF26CrimsonNeon = LoadRealMat("Act5_Realms/Mat_F26_CrimsonNeon.mat", r.act5RedGlow);
            r.realF26ClockDial   = LoadRealMat("Act5_Realms/Mat_F26_GiantClockDial.mat", r.pureWhite);

            r.realF27Marble       = LoadRealMat("Act5_Realms/Mat_F27_WhiteMarble.mat", r.pureWhite);
            r.realF27WhiteWall    = LoadRealMat("Act5_Realms/Mat_F27_PureWhiteWall.mat", r.pureWhite);
            r.realF27Chrome       = LoadRealMat("Act5_Realms/Mat_F27_SatinChrome.mat", r.satinPlatinum);
            r.realF27LightSlit    = LoadRealMat("Act5_Realms/Mat_F27_PureLightSlit.mat", r.pureWhiteGlow);
            r.realF27VitrineGlass = LoadRealMat("Act5_Realms/Mat_F27_VitrineGlass.mat", r.act4Glass);
            r.realF27WarnWall     = LoadRealMat("Act5_Realms/Mat_F27_WarningWall.mat", r.act5KeycardWall);
            r.realF27GuardBadge   = LoadRealMat("Act5_Realms/Mat_F27_GuardBadge.mat", r.act4GoldGlow);
            r.realF27Relic        = LoadRealMat("Act5_Realms/Mat_F27_Relic_0.mat", r.act5KeycardCyan);

            r.realA6Ceramic       = LoadRealMat("Act6_7/Mat_Act6_SeamlessCeramic.mat", r.pureWhite);
            r.realA6Platinum      = LoadRealMat("Act6_7/Mat_Light_SatinPlatinum.mat", r.satinPlatinum);

            return r;
        }

        // =====================================================================
        // 2. FLOOR PREFAB CONSTRUCTION (252m Straight Spine — All 28 Floors!)
        // =====================================================================
        private static FloorDefinitionSO BuildCleansingFloorPrefab(Mats m)
        {
            var root = new GameObject("Floor_Act6_Cleansing");
            var fir = root.AddComponent<FloorInstanceRoot>();

            // Patch #8/#9: 2-tier graphics profile (NEVER override ambient with dark Poolrooms teal!)
            var tierProf = root.AddComponent<FloorGraphicsTierProfile>();
            var soTier = new SerializedObject(tierProf);
            var pBoost = soTier.FindProperty("highTierSmoothnessBoost"); if (pBoost != null) pBoost.floatValue = 1.10f;
            var pOvr   = soTier.FindProperty("overrideAmbientOnHighTiers"); if (pOvr != null) pOvr.boolValue = false;
            soTier.ApplyModifiedPropertiesWithoutUndo();

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.localPosition = new Vector3(0f, 0.05f, -1.2f);
            spawn.localRotation = Quaternion.identity; // Faces straight down +Z!

            // 3 Non-Euclidean Dimension Groups for Uncanny Act 4 Swap!
            var grpPre  = U.MakeChild(root.transform, "GROUP_A_PreAct4_Indoor");
            var grpAct4 = U.MakeChild(root.transform, "GROUP_B_Act4_UncannyDimension");
            var grpPost = U.MakeChild(root.transform, "GROUP_C_PostAct4_Act5_And_Cleansing");

            var pEntry = U.MakeChild(grpPre,  "00_Entry_Threshold");
            var pAct1  = U.MakeChild(grpPre,  "01_Act1_Lobby_F1_to_F4");
            var pAct2  = U.MakeChild(grpPre,  "02_Act2_F5_to_F9_Brick");
            var pAct3  = U.MakeChild(grpPre,  "03_Act3_F10_to_F13");
            var pAct4  = U.MakeChild(grpAct4, "04_Act4_F14_to_F19");
            var pAct5  = U.MakeChild(grpPost, "05_Act5_F20_to_F27");
            var pClean = U.MakeChild(grpPost, "06_Cleansing_Chamber");

            // Load real 3D Prop Prefabs & V2 Blender Models (Patch #5)
            var pfDesk       = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/Prop_OfficeDesk_OakWhite.prefab");
            var pfChair      = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/Prop_OfficeChair.prefab");
            var pfWork       = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/Prop_Workstation_Full.prefab");
            var pfMan1       = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/Prop_Mannequin_01_TripodArms.prefab");
            var pfMan2       = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/Prop_Mannequin_02_HeadArmsPedestal.prefab");
            var pfMan3       = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/Prop_Mannequin_03_ArmlessSquareBase.prefab");
            var pfPoolLad    = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/Prop_PoolLadder_CC0.prefab");

            const string furnDir  = "Assets/_Project/Models/Furniture_V2";
            const string tier3Dir = "Assets/_Project/Models/Props_Tier3";
            const string detDir   = "Assets/_Project/Models/Act5_Details";
            var mdlRecep      = AssetDatabase.LoadAssetAtPath<GameObject>($"{furnDir}/Furn_ReceptionDesk_V2.fbx");
            var mdlRecepCmp   = AssetDatabase.LoadAssetAtPath<GameObject>($"{furnDir}/Furn_ReceptionDesk_Compact_V2.fbx");
            var mdlSofa       = AssetDatabase.LoadAssetAtPath<GameObject>($"{furnDir}/Furn_LoungeSofa_V2.fbx");
            var mdlArchShelf  = AssetDatabase.LoadAssetAtPath<GameObject>($"{furnDir}/Furn_ArchiveShelf_V2.fbx");
            var mdlCatDesk    = AssetDatabase.LoadAssetAtPath<GameObject>($"{furnDir}/Furn_CatalogDesk_V2.fbx");
            var mdlConfTable  = AssetDatabase.LoadAssetAtPath<GameObject>($"{furnDir}/Furn_ConferenceTable_V2.fbx");
            var mdlLocker     = AssetDatabase.LoadAssetAtPath<GameObject>($"{furnDir}/Furn_TallLocker_V2.fbx");
            var mdlServer     = AssetDatabase.LoadAssetAtPath<GameObject>($"{furnDir}/Furn_ServerRack_V2.fbx");
            var mdlCabinet    = AssetDatabase.LoadAssetAtPath<GameObject>($"{furnDir}/Furn_StorageCabinet_V2.fbx");
            var mdlPlanter    = AssetDatabase.LoadAssetAtPath<GameObject>($"{furnDir}/Furn_PlanterBox_V2.fbx");

            var mdlMug        = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_CoffeeMug_V2.fbx");
            var mdlLamp       = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_DeskLamp_V2.fbx");
            var mdlPhone      = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_DeskPhone_V2.fbx");
            var mdlKeyRack    = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_KeyRack_V2.fbx");
            var mdlCoffeeTbl  = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_CoffeeTable_V2.fbx");
            var mdlPlant      = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_PottedPlant_V2.fbx");
            var mdlCoatRack   = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_CoatRack_V2.fbx");
            var mdlClock      = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_WallClock_V2.fbx");
            var mdlIntercom   = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_IntercomSpeaker_V2.fbx");
            var mdlCooler     = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_WaterCooler_V2.fbx");
            var mdlTrash      = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_TrashBin_V2.fbx");
            var mdlWetSign    = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_WetFloorSign_V2.fbx");
            var mdlPapers     = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_PaperStack_V2.fbx");
            var mdlClipboard  = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_Clipboard_V2.fbx");
            var mdlPadlock    = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_Padlock_V2.fbx");
            var mdlPushBar    = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_PushBar_V2.fbx");
            var mdlAcUnit     = AssetDatabase.LoadAssetAtPath<GameObject>($"{tier3Dir}/Prop_ACUnit_V2.fbx");
            var mdlArchBoxes  = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_Act2_ArchiveBoxStack.fbx");
            var mdlCable      = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_Act2_CoiledFloorCable.fbx");
            var mdlPlaque     = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_Act2_FloorPlaque.fbx");
            var mdlVentGrille = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/FogVent/WallVent_PoisonGrille.obj");

            // Batch 2 — Authentic Act 4 Blender OBJ hero models & Act 4 industrial details
            const string a4Dir = "Assets/_Project/Models/Act4";
            var mdlA4Telescope  = AssetDatabase.LoadAssetAtPath<GameObject>($"{a4Dir}/Act4_Telescope.obj");
            var mdlA4TowerCrane = AssetDatabase.LoadAssetAtPath<GameObject>($"{a4Dir}/Act4_TowerCrane.obj");
            var mdlA4Turbine    = AssetDatabase.LoadAssetAtPath<GameObject>($"{a4Dir}/Act4_TurbineGenerator.obj");
            var mdlA4VineCurt   = AssetDatabase.LoadAssetAtPath<GameObject>($"{a4Dir}/Act4_VineCurtain.obj");
            var mdlA4Bench      = AssetDatabase.LoadAssetAtPath<GameObject>($"{a4Dir}/Act4_ConcourseBench.obj");
            var mdlA4CobraLamp  = AssetDatabase.LoadAssetAtPath<GameObject>($"{a4Dir}/Act4_CobraStreetLamp.obj");
            var mdlA4WaterTower = AssetDatabase.LoadAssetAtPath<GameObject>($"{a4Dir}/Act4_WaterTower.obj");
            var mdlA4Winch      = AssetDatabase.LoadAssetAtPath<GameObject>($"{a4Dir}/Act4_WinchMachine.obj");
            var mdlA4Cone       = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_Act4_SafetyCone.fbx");
            var mdlA4Ladder     = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_Act4_ServiceLadder.fbx");
            var mdlA4RoofVent   = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_Act4_RoofExhaustVent.fbx");

            // Batch 2 — Authentic Act 5 (F20–F27) & Act 6/7 Cleansing models
            var pfLockerBench   = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/Prop_LockerBench.prefab");
            var mdlLoungeBench  = AssetDatabase.LoadAssetAtPath<GameObject>($"{furnDir}/Furn_LoungeBench_V2.fbx");
            var mdlF20Mop       = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F20_MopBucket.fbx");
            var mdlF20Outlet    = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F20_WallOutlet.fbx");
            var mdlF21Fence     = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F21_PicketFence.fbx");
            var mdlF21Mailbox   = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F21_Mailbox.fbx");
            var mdlF21Bike      = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F21_ChildBike.fbx");
            var mdlF21Birdcage  = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F21_EmptyBirdcage.fbx");
            var mdlF21Hose      = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F21_GardenHose.fbx");
            var mdlF21Sprinkler = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F21_YardSprinkler.fbx");
            var mdlF21WelcMat   = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F21_WelcomeMat.fbx");
            var mdlF21Drain     = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F21_StormDrainGrate.fbx");
            var mdlF21Blinds    = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F21_WindowBlinds.fbx");
            var mdlF22Breaker   = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F22_BreakerPanelBox.fbx");
            var mdlF22Ramp      = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F22_FloorCableRamp.fbx");
            var mdlF22CableRun  = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F22_ThickCableRun.fbx");
            var mdlF22Debris    = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F22_BrokenSwitchDebris.fbx");
            var mdlF23LifeRing  = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F23_LifeRing.fbx");
            var mdlF23Kickboard = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F23_Kickboard.fbx");
            var mdlF23Drain     = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F23_PoolDrainGrate.fbx");
            var mdlF24Sign      = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F24_PlayAreaSign.fbx");
            var mdlF24Trike     = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F24_RustedTricycle.fbx");
            var mdlF24Spring    = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F24_SpringRider.fbx");
            var mdlF24Bucket    = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F24_BucketAndShovel.fbx");
            var mdlF24Backpack  = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F24_ChildBackpack.fbx");
            var mdlF24Lunchbox  = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F24_MetalLunchbox.fbx");
            var mdlF24FloodLamp = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F24_GroundFloodLamp.fbx");
            var mdlF24Roots     = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F24_CeilingRoots.fbx");
            var mdlF26NowServ   = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F26_NowServingDisplay.fbx");
            var mdlF26Ticket    = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F26_TicketDispenser.fbx");
            var mdlF26Stanchion = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F26_VelvetStanchion.fbx");
            var mdlF26Rope      = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F26_VelvetRope.fbx");
            var mdlF26MagRack   = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F26_MagazineRack.fbx");
            var mdlF26Ashtray   = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F26_BrassAshtray.fbx");
            var mdlF26Umbrella  = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F26_UmbrellaStand.fbx");
            var mdlF26Painting  = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F26_TiltedPainting.fbx");
            var mdlF27Turnstile = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F27_SecurityTurnstile.fbx");
            var mdlF27Reader    = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F27_KeycardReader.fbx");
            var mdlF27SecSign   = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F27_Sector000Sign.fbx");
            var mdlF27Logbook   = AssetDatabase.LoadAssetAtPath<GameObject>($"{detDir}/Prop_F27_DeskLogbookAndPlate.fbx");
            var pfA7PurgeEmit   = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Act6_7/Prop_Act7_CeilingPurgeEmitter.prefab");
            var pfA7RelayPrism  = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Act6_7/Prop_Act7_RelayPrism.prefab");

            // -----------------------------------------------------------------
            // SEGMENT 0: ENTRY THRESHOLD (Z = -4 .. +4)
            // -----------------------------------------------------------------
            BuildShell("Entry", pEntry, -4f, 4f, 2.3f, 3.3f, m.pureWhite, m.pureWhite, m.pureWhite);
            U.CreateBox("Wall_Entry_Back", pEntry, new Vector3(0f, 1.65f, -4.12f), new Vector3(4.92f, 3.36f, 0.24f), m.pureWhite, true, true);
            U.CreateBox("Entry_GlowStrip", pEntry, new Vector3(0f, 3.28f, 0f), new Vector3(0.32f, 0.02f, 6.8f), m.pureWhiteGlow, false, false);
            AddTransitionArch(pEntry, "Arch_Entry_Lobby", 4.0f, 2.30f, 3.30f, m.pureWhite, m.pureWhiteGlow, 2.40f, 3.30f);
            AddZeroLeakSpot(pEntry, "L_Entry", new Vector3(0f, 3.12f, 0f), new Color(0.96f, 0.98f, 1f), 11f, 11f);

            // -----------------------------------------------------------------
            // BATCH 1 — ACT 1 (ALL 5 FLOORS: Lobby + F1 + F2 + F3 + F4, Z = 4 .. 44m)
            // -----------------------------------------------------------------
            // L · Hotel Lobby (4..12) — Real Reception Desk, Hotel Sign, Carpet Runner, Lounge Sofa, Key Rack, Clock & Intercom!
            BuildShell("A1_Lobby", pAct1, 4f, 12f, 2.4f, 3.3f, m.realFloorAct1, m.lobbyPlaster, m.realCeilAct1);
            AddBaseCrown(pAct1, "A1_Lobby", 4.1f, 11.9f, 2.38f, 3.3f, m.act1Charcoal);
            U.CreateBox("A1_Lobby_Rug", pAct1, new Vector3(0f, 0.008f, 8f), new Vector3(1.85f, 0.014f, 7.4f), m.realCarpetLobby, false, false);
            // Left: Real Reception Desk V2 + Phone + Desk Lamp + Key Rack + glowing HOTEL LOBBY sign!
            SpawnProp(pAct1, mdlRecep, "A1_Lobby_ReceptionDesk", new Vector3(-1.55f, 0f, 7.8f), Quaternion.Euler(0f, 90f, 0f), 0.86f);
            SpawnProp(pAct1, mdlPhone, "A1_Lobby_Phone", new Vector3(-1.42f, 0.95f, 7.35f), Quaternion.Euler(0f, 72f, 0f));
            SpawnProp(pAct1, mdlLamp,  "A1_Lobby_Lamp",  new Vector3(-1.48f, 0.95f, 8.35f), Quaternion.Euler(0f, 110f, 0f));
            SpawnProp(pAct1, mdlKeyRack, "A1_Lobby_KeyRack", new Vector3(-2.35f, 1.65f, 7.8f), Quaternion.Euler(0f, 90f, 0f));
            AddSignPlate(pAct1, "A1_Lobby_HotelSign", new Vector3(-2.33f, 2.46f, 7.8f), Quaternion.Euler(0f, -90f, 0f), new Vector2(1.90f, 0.44f), m.realHotelSign, m.act1Charcoal);
            // Right: Real Lounge Sofa + Coffee Table + Potted Plants + Coat Rack + 2AM Wall Clock + Intercom!
            SpawnProp(pAct1, mdlSofa,      "A1_Lobby_Sofa",      new Vector3(1.78f, 0f, 8.0f), Quaternion.Euler(0f, -90f, 0f), 0.85f);
            SpawnProp(pAct1, mdlCoffeeTbl, "A1_Lobby_CoffeeTbl", new Vector3(1.08f, 0f, 8.0f), Quaternion.Euler(0f, 90f, 0f), 0.72f);
            SpawnProp(pAct1, mdlPlant,     "A1_Lobby_PlantL",    new Vector3(-1.92f, 0f, 5.2f), Quaternion.identity);
            SpawnProp(pAct1, mdlPlant,     "A1_Lobby_PlantR",    new Vector3( 1.92f, 0f, 5.2f), Quaternion.Euler(0f, 45f, 0f));
            SpawnProp(pAct1, mdlCoatRack,  "A1_Lobby_CoatRack",  new Vector3( 1.95f, 0f, 10.6f), Quaternion.identity);
            SpawnProp(pAct1, mdlClock,     "A1_Lobby_Clock",     new Vector3( 2.36f, 2.30f, 8.0f), Quaternion.Euler(0f, -90f, 0f));
            SpawnProp(pAct1, mdlIntercom,  "A1_Lobby_Intercom",  new Vector3( 2.35f, 1.95f, 10.8f), Quaternion.Euler(0f, -90f, 0f));
            U.CreateBox("A1_Lobby_CeilFix", pAct1, new Vector3(0f, 3.27f, 8f), new Vector3(1.6f, 0.04f, 0.9f), m.act1Fluor, false, false);
            AddZeroLeakSpot(pAct1, "L_A1_Lobby", new Vector3(0f, 3.12f, 8f), new Color(1.0f, 0.86f, 0.64f), 12.5f, 12f);

            // F1 · Clean Office Spine (12..20) — Real Frutiger Aero Stripe, Water Cooler, Wet Floor Sign, 3D Switch & EXIT Sign!
            AddTransitionArch(pAct1, "Arch_Lobby_F1", 12.0f, 2.30f, 3.20f, m.act1Charcoal, null, 2.40f, 3.30f);
            BuildShell("A1_F1", pAct1, 12f, 20f, 2.3f, 3.2f, m.realFloorAct1, m.realWallAct1, m.realCeilAct1);
            AddBaseCrown(pAct1, "A1_F1", 12.1f, 19.9f, 2.28f, 3.2f, m.act1Charcoal);
            foreach (float xs in new[] { -2.28f, 2.28f })
                U.CreateBox($"A1_F1_AeroStripe_{xs:F0}", pAct1, new Vector3(xs, 1.28f, 16f), new Vector3(0.02f, 0.09f, 7.8f), m.realAeroStripe, false, false);
            U.CreateBox("A1_F1_TrofferFrame", pAct1, new Vector3(0f, 3.17f, 16f), new Vector3(1.38f, 0.05f, 0.62f), m.act1Charcoal, false, false);
            U.CreateBox("A1_F1_TrofferGlow",  pAct1, new Vector3(0f, 3.14f, 16f), new Vector3(1.26f, 0.02f, 0.50f), m.act1Fluor, false, false);
            SpawnProp(pAct1, mdlCooler,   "A1_F1_WaterCooler", new Vector3(-1.90f, 0f, 14.5f), Quaternion.Euler(0f, 90f, 0f));
            SpawnProp(pAct1, mdlTrash,    "A1_F1_TrashBin",    new Vector3(-1.92f, 0f, 15.4f), Quaternion.identity);
            SpawnProp(pAct1, mdlWetSign,  "A1_F1_WetFloor",    new Vector3( 1.20f, 0f, 17.8f), Quaternion.Euler(0f, -28f, 0f));
            SpawnProp(pAct1, mdlPlant,    "A1_F1_Plant",       new Vector3( 1.90f, 0f, 13.6f), Quaternion.identity);
            SpawnProp(pAct1, mdlIntercom, "A1_F1_Intercom",    new Vector3(-2.26f, 2.05f, 17.6f), Quaternion.Euler(0f, 90f, 0f));
            AddDecorSwitch(pAct1, "A1_F1_Sw", new Vector3(2.26f, 1.45f, 16.2f), -1f, m);
            AddHangingExitSign(pAct1, "A1_F1_ExitSign", new Vector3(0f, 2.86f, 19.3f), m);
            AddZeroLeakSpot(pAct1, "L_A1_F1", new Vector3(0f, 3.04f, 16f), new Color(1.0f, 0.93f, 0.80f), 13f, 12f);

            // F2 · Glass Atrium Loop + Iconic Warm Coffee Mug & Desk Lamp (20..28)
            AddTransitionArch(pAct1, "Arch_F1_F2", 20.0f, 2.30f, 3.20f, m.act1Steel, null);
            BuildShell("A1_F2", pAct1, 20f, 28f, 2.3f, 3.2f, m.realFloorAct1, m.realWallAct1, m.realCeilAct1, leftWall: false);
            U.CreateBox("A1_F2_AeroStripeR", pAct1, new Vector3(2.28f, 1.28f, 24f), new Vector3(0.02f, 0.09f, 7.6f), m.realAeroStripe, false, false);
            U.CreateBox("FloorSlab_F2_Atr",   pAct1, new Vector3(-3.66f, -0.106f, 24f), new Vector3(2.68f, 0.20f, 7.96f), m.realFloorAct1, true, true);
            U.CreateBox("Wall_F2_AtrFarL",    pAct1, new Vector3(-5.00f, 1.60f, 24f), new Vector3(0.24f, 3.24f, 8.20f), m.realWallAct1, true, true);
            U.CreateBox("CeilingSlab_F2_Atr", pAct1, new Vector3(-3.66f, 3.308f, 24f), new Vector3(2.68f, 0.20f, 7.96f), m.realCeilAct1, true, true);
            U.CreateBox("Wall_F2_AtrS",       pAct1, new Vector3(-3.66f, 1.60f, 19.96f), new Vector3(2.62f, 3.28f, 0.24f), m.realWallAct1, true, true);
            U.CreateBox("Wall_F2_AtrN",       pAct1, new Vector3(-3.66f, 1.60f, 28.04f), new Vector3(2.62f, 3.28f, 0.24f), m.realWallAct1, true, true);
            U.CreateBox("A1_F2_Sill",         pAct1, new Vector3(-2.30f, 0.34f, 24f), new Vector3(0.18f, 0.72f, 7.56f), m.realWallAct1, true, true);
            U.CreateBox("Header_F2_Glass",    pAct1, new Vector3(-2.30f, 2.91f, 24f), new Vector3(0.18f, 0.62f, 7.56f), m.realWallAct1, true, true);
            U.CreateBox("A1_F2_Glass",        pAct1, new Vector3(-2.30f, 1.65f, 24f), new Vector3(0.04f, 1.92f, 7.56f), m.act1Glass, true, false);
            foreach (float pz in new[] { 20.24f, 24.0f, 27.76f })
                U.CreateBox($"A1_F2_Post_{pz:F0}", pAct1, new Vector3(-2.30f, 1.60f, pz), new Vector3(0.24f, 3.22f, 0.20f), m.act1Steel, true, true);
            // Iconic F2 Suite 202 Desk + Warm Coffee Mug V2 + Desk Lamp + Papers + Planter Box!
            SpawnProp(pAct1, pfWork,       "A1_F2_Workstation", new Vector3(-3.65f, 0f, 24.0f), Quaternion.Euler(0f, 90f, 0f));
            SpawnProp(pAct1, mdlMug,       "A1_F2_CoffeeMug",   new Vector3(-3.36f, 0.75f, 24.34f), Quaternion.Euler(0f, 32f, 0f));
            SpawnProp(pAct1, mdlLamp,      "A1_F2_DeskLamp",    new Vector3(-3.45f, 0.75f, 23.58f), Quaternion.Euler(0f, 120f, 0f));
            SpawnProp(pAct1, mdlPapers,    "A1_F2_Papers",      new Vector3(-3.34f, 0.75f, 23.96f), Quaternion.Euler(0f, 15f, 0f));
            SpawnProp(pAct1, mdlClipboard, "A1_F2_Clipboard",   new Vector3(-3.42f, 0.75f, 24.55f), Quaternion.Euler(0f, -18f, 0f));
            SpawnProp(pAct1, mdlPlanter,   "A1_F2_Planter",     new Vector3(-3.65f, 0f, 26.8f), Quaternion.identity);
            SpawnProp(pAct1, mdlClock,     "A1_F2_ClockR",      new Vector3( 2.26f, 2.25f, 24.0f), Quaternion.Euler(0f, -90f, 0f));
            U.CreateBox("A1_F2_Troffer",   pAct1, new Vector3(0f, 3.16f, 24f), new Vector3(1.25f, 0.03f, 0.50f), m.act1Fluor, false, false);
            AddZeroLeakSpot(pAct1, "L_A1_F2", new Vector3(0f, 3.04f, 24f), new Color(1.0f, 0.92f, 0.78f), 12f, 12f);
            AddZeroLeakSpot(pAct1, "L_A1_F2_Atr", new Vector3(-3.55f, 2.98f, 24f), new Color(1.0f, 0.88f, 0.68f), 9.5f, 8.5f);

            // F3 · Executive Bullpen + Silver Moonlight Window + REAL HD FogVent w/ Widened Hazard Warning (28..36)
            AddTransitionArch(pAct1, "Arch_F2_F3", 28.0f, 2.30f, 3.20f, m.act1Charcoal, null);
            BuildShell("A1_F3", pAct1, 28f, 36f, 2.3f, 3.2f, m.realFloorAct1, m.realWallAct1, m.realCeilAct1, rightWall: false);
            U.CreateBox("A1_F3_WinSill",    pAct1, new Vector3(2.38f, 0.47f, 32f), new Vector3(0.22f, 0.98f, 7.72f), m.realWallAct1, true, true);
            U.CreateBox("Header_F3_Win",    pAct1, new Vector3(2.38f, 2.91f, 32f), new Vector3(0.22f, 0.62f, 7.72f), m.realWallAct1, true, true);
            U.CreateBox("A1_F3_NightSky",   pAct1, new Vector3(2.50f, 1.78f, 32f), new Vector3(0.03f, 1.72f, 7.72f), m.realNightSkyMoon, false, false);
            U.CreateBox("A1_F3_Moon_Glass", pAct1, new Vector3(2.38f, 1.78f, 32f), new Vector3(0.03f, 1.64f, 7.70f), m.realGlassMoon, true, false);
            foreach (float wz in new[] { 28.24f, 30.8f, 33.4f, 35.76f })
                U.CreateBox($"A1_F3_Mull_{wz:F0}", pAct1, new Vector3(2.36f, 1.78f, wz), new Vector3(0.12f, 1.68f, 0.08f), m.act1Charcoal, false, true);
            SpawnProp(pAct1, pfWork,   "A1_F3_BullpenWork", new Vector3(-1.55f, 0f, 30.8f), Quaternion.Euler(0f, 90f, 0f));
            SpawnProp(pAct1, mdlPhone, "A1_F3_Phone",       new Vector3(-1.35f, 0.75f, 31.2f), Quaternion.Euler(0f, 65f, 0f));
            SpawnProp(pAct1, mdlTrash, "A1_F3_Trash",       new Vector3(-1.82f, 0f, 29.4f), Quaternion.identity);
            AddRealFogVent(pAct1, "A1_F3_FogVent", new Vector3(-2.24f, 2.28f, 34.0f), Quaternion.Euler(0f, 90f, 0f), mdlVentGrille, m, wideWarning: true);
            AddHangingExitSign(pAct1, "A1_F3_ExitSign", new Vector3(0f, 2.86f, 35.3f), m);
            AddZeroLeakSpot(pAct1, "L_A1_F3", new Vector3(0f, 3.04f, 32f), new Color(0.76f, 0.88f, 1.0f), 12f, 12f);

            // F4 · Records Library Archive Stacks + Catalog Desk + Solitary Chair Facing Player (36..44)
            AddTransitionArch(pAct1, "Arch_F3_F4", 36.0f, 2.30f, 3.20f, m.act1Charcoal, null, 2.40f, 3.20f);
            BuildShell("A1_F4", pAct1, 36f, 44f, 2.4f, 3.2f, m.realFloorAct1, m.realWallAct1, m.realCeilAct1);
            AddBaseCrown(pAct1, "A1_F4", 36.1f, 43.9f, 2.38f, 3.2f, m.act1Charcoal);
            foreach (float sz in new[] { 37.6f, 39.8f, 41.8f })
            {
                SpawnProp(pAct1, mdlArchShelf, $"A1_F4_ShelfL_{sz:F0}", new Vector3(-1.95f, 0f, sz), Quaternion.Euler(0f,  90f, 0f));
                SpawnProp(pAct1, mdlArchShelf, $"A1_F4_ShelfR_{sz:F0}", new Vector3( 1.95f, 0f, sz), Quaternion.Euler(0f, -90f, 0f));
            }
            SpawnProp(pAct1, mdlArchBoxes, "A1_F4_BoxStackR", new Vector3(1.55f, 0f, 43.1f), Quaternion.Euler(0f, -20f, 0f));
            SpawnProp(pAct1, mdlCatDesk,   "A1_F4_CatDeskL",  new Vector3(-1.68f, 0f, 36.6f), Quaternion.Euler(0f, 90f, 0f), 0.72f);
            // Iconic F4 closer: solitary office chair facing straight back toward the player!
            SpawnProp(pAct1, pfChair, "A1_F4_SoloChair", new Vector3(-0.78f, 0f, 42.9f), Quaternion.Euler(0f, 168f, 0f));
            U.CreateBox("A1_F4_Troffer", pAct1, new Vector3(0f, 3.16f, 40f), new Vector3(1.25f, 0.03f, 0.50f), m.act1Fluor, false, false);
            AddZeroLeakSpot(pAct1, "L_A1_F4", new Vector3(0f, 3.04f, 40f), new Color(0.98f, 0.90f, 0.74f), 11.5f, 12f);

            // -----------------------------------------------------------------
            // BATCH 1 — ACT 2 (ALL 5 FLOORS + BRICK LOBBY: F5..F9 + L?, Z = 44 .. 85m)
            // -----------------------------------------------------------------
            // F5 · Proportions (H = 4.1m, Oversized 2.8m Tall Doors, High Wall Clock, Wall-Facing Desk & Blood-Stained Switch, 44..52)
            AddTransitionArch(pAct2, "Arch_A1_A2", 44.0f, 2.10f, 3.20f, m.realDoorFrame, null, 2.40f, 4.10f);
            BuildShell("A2_F5", pAct2, 44f, 52f, 2.1f, 4.1f, m.realFloorAct2, m.realWallAct2, m.realCeilAct2);
            foreach (float sx in new[] { -2.06f, 2.06f })
            {
                U.CreateBox($"A2_F5_TallDoor_{sx:F0}",  pAct2, new Vector3(sx, 1.39f, 48f), new Vector3(0.08f, 2.80f, 1.24f), m.realDoorAct2, false, true);
                U.CreateBox($"A2_F5_FrameL_{sx:F0}",    pAct2, new Vector3(sx, 1.39f, 47.34f), new Vector3(0.14f, 2.80f, 0.10f), m.realDoorFrame, false, true);
                U.CreateBox($"A2_F5_FrameR_{sx:F0}",    pAct2, new Vector3(sx, 1.39f, 48.66f), new Vector3(0.14f, 2.80f, 0.10f), m.realDoorFrame, false, true);
                U.CreateBox($"A2_F5_FrameT_{sx:F0}",    pAct2, new Vector3(sx, 2.85f, 48.00f), new Vector3(0.16f, 0.12f, 1.44f), m.realDoorFrame, false, true);
            }
            // Wall-facing uncanny desk + impossibly high clock + crooked switch w/ blood stain!
            SpawnProp(pAct2, pfDesk,    "A2_F5_WallDesk",  new Vector3(-1.58f, 0f, 50.4f), Quaternion.Euler(0f, -90f, 0f));
            SpawnProp(pAct2, pfChair,   "A2_F5_WallChair", new Vector3(-1.05f, 0f, 50.4f), Quaternion.Euler(0f, -90f, 0f));
            SpawnProp(pAct2, mdlClock,  "A2_F5_HighClock", new Vector3( 2.06f, 3.35f, 46.2f), Quaternion.Euler(0f, -90f, 0f));
            SpawnProp(pAct2, mdlPlaque, "A2_F5_Plaque",    new Vector3(-2.06f, 1.85f, 45.6f), Quaternion.Euler(0f,  90f, 0f));
            AddDecorSwitch(pAct2, "A2_F5_StainSw", new Vector3(2.055f, 1.52f, 50.4f), -1f, m, crimson: true);
            AddDecalQuad(pAct2, "A2_F5_WallStain", new Vector3(2.088f, 1.42f, 50.4f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.75f, 0.75f), m.realBloodStain);
            AddZeroLeakSpot(pAct2, "L_A2_F5", new Vector3(0f, 3.92f, 48f), new Color(0.92f, 0.90f, 0.74f), 11.5f, 12.5f);

            // F6 · Uncanny Hall (3-Tier Stacked Chair Towers, Flickering Green Tubes, Blood Drag into Locker Closet, 52..60)
            AddTransitionArch(pAct2, "Arch_F5_F6", 52.0f, 2.10f, 3.90f, m.realDoorFrame, null, 2.30f, 4.10f);
            BuildShell("A2_F6", pAct2, 52f, 60f, 2.3f, 3.9f, m.realFloorAct2, m.realWallAct2, m.realCeilAct2);
            foreach (var sp in new[] { new Vector2(-1.62f, 54.8f), new Vector2(1.62f, 57.6f) })
                for (int lvl = 0; lvl < 3; lvl++)
                    SpawnProp(pAct2, pfChair, $"A2_F6_ChairStack_{sp.x:F0}_{lvl}", new Vector3(sp.x, lvl * 0.56f, sp.y), Quaternion.Euler(0f, lvl * 55f, 0f));
            SpawnProp(pAct2, mdlLocker, "A2_F6_ClosetLocker", new Vector3(-1.92f, 0f, 58.6f), Quaternion.Euler(0f, 90f, 0f));
            SpawnProp(pAct2, mdlCable,  "A2_F6_Cable",        new Vector3( 1.25f, 0.01f, 54.2f), Quaternion.Euler(0f, 30f, 0f));
            var gTube = U.CreateBox("A2_F6_GreenTube", pAct2, new Vector3(-0.2f, 3.84f, 56f), new Vector3(1.50f, 0.05f, 0.14f), m.act2GreenGlow, false, false);
            gTube.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            AddDecalQuad(pAct2, "A2_F6_BloodDrag", new Vector3(-0.85f, 0.012f, 57.8f), Quaternion.Euler(90f, 18f, 0f), new Vector2(0.85f, 2.80f), m.realBloodStain);
            AddZeroLeakSpot(pAct2, "L_A2_F6", new Vector3(0f, 3.72f, 56f), new Color(0.48f, 0.96f, 0.56f), 11f, 12.5f);

            // F7 · Staggered Concrete Pillar Shadow Hall + 3 Mannequin Silhouettes + Server Racks (60..68)
            AddTransitionArch(pAct2, "Arch_F6_F7", 60.0f, 2.30f, 3.90f, m.act1Charcoal, null, 3.20f, 3.90f);
            BuildShell("A2_F7", pAct2, 60f, 68f, 3.2f, 3.9f, m.realFloorAct2, m.realBrutalistWall, m.realCeilAct2);
            foreach (float pz in new[] { 61.8f, 64.2f, 66.6f })
            {
                U.CreateBox($"A2_F7_PilL_{pz:F0}", pAct2, new Vector3(-1.82f, 1.95f, pz), new Vector3(0.62f, 3.94f, 0.62f), m.realBrutalistWall, true, true);
                U.CreateBox($"A2_F7_PilR_{pz:F0}", pAct2, new Vector3( 1.82f, 1.95f, pz + 0.9f), new Vector3(0.62f, 3.94f, 0.62f), m.realBrutalistWall, true, true);
            }
            SpawnProp(pAct2, pfMan1,    "A2_F7_Mannequin1", new Vector3(-2.55f, 0f, 63.0f), Quaternion.Euler(0f,  72f, 0f));
            SpawnProp(pAct2, pfMan2,    "A2_F7_Mannequin2", new Vector3( 2.48f, 0f, 65.4f), Quaternion.Euler(0f, -78f, 0f));
            SpawnProp(pAct2, pfMan3,    "A2_F7_Mannequin3", new Vector3(-2.52f, 0f, 67.1f), Quaternion.Euler(0f, 110f, 0f));
            SpawnProp(pAct2, mdlServer, "A2_F7_ServerR",    new Vector3( 2.75f, 0f, 62.4f), Quaternion.Euler(0f, -90f, 0f));
            SpawnProp(pAct2, mdlCable,  "A2_F7_CableL",     new Vector3(-1.20f, 0.01f, 64.8f), Quaternion.Euler(0f, -40f, 0f));
            AddZeroLeakSpot(pAct2, "L_A2_F7", new Vector3(0f, 3.72f, 64f), new Color(0.66f, 0.74f, 0.90f), 10.5f, 12.5f);

            // F8 · Upside-Down Conference Pavilion (Real Conference Table V2, 4 Chairs, Lamp & Real Blood Prints on Ceiling!, 68..76)
            AddTransitionArch(pAct2, "Arch_F7_F8", 68.0f, 2.50f, 3.90f, m.realDoorFrame, null, 3.20f, 3.90f);
            BuildShell("A2_F8", pAct2, 68f, 76f, 2.5f, 3.9f, m.realFloorAct2, m.realWallAct2, m.realCeilAct2);
            SpawnProp(pAct2, mdlConfTable, "A2_F8_UpConfTable", new Vector3(0f, 3.89f, 72.0f), Quaternion.Euler(180f, 0f, 0f), 0.85f);
            SpawnProp(pAct2, pfChair,      "A2_F8_UpChair1",    new Vector3(-1.05f, 3.89f, 71.2f), Quaternion.Euler(180f,  75f, 0f));
            SpawnProp(pAct2, pfChair,      "A2_F8_UpChair2",    new Vector3(-1.05f, 3.89f, 72.8f), Quaternion.Euler(180f,  95f, 0f));
            SpawnProp(pAct2, pfChair,      "A2_F8_UpChair3",    new Vector3( 1.05f, 3.89f, 71.2f), Quaternion.Euler(180f, -85f, 0f));
            SpawnProp(pAct2, pfChair,      "A2_F8_UpChair4",    new Vector3( 1.05f, 3.89f, 72.8f), Quaternion.Euler(180f, -70f, 0f));
            SpawnProp(pAct2, mdlLamp,      "A2_F8_UpLamp",      new Vector3( 0.00f, 3.15f, 72.0f), Quaternion.Euler(180f,  25f, 0f));
            AddDecalQuad(pAct2, "A2_F8_CeilBloodPrints", new Vector3(-0.35f, 3.88f, 74.2f), Quaternion.Euler(-90f, 12f, 0f), new Vector2(1.4f, 2.4f), m.realBloodPrints);
            AddZeroLeakSpot(pAct2, "L_A2_F8", new Vector3(0f, 3.65f, 72f), new Color(0.76f, 0.90f, 0.72f), 10.5f, 12.5f);

            // F9 · 3-Stage Collapse + Fake-Return Brick Lobby Climax (L?, 76..85)
            AddTransitionArch(pAct2, "Arch_F8_F9", 76.0f, 2.30f, 3.70f, m.realDoorFrame, null, 2.50f, 3.90f);
            BuildShell("A2_F9_Decay", pAct2, 76f, 80.5f, 2.3f, 3.7f, m.realFloorAct2, m.realWallAct2, m.realCeilAct2);
            BuildShell("A2_F9_Brick", pAct2, 80.5f, 85f, 2.3f, 3.7f, m.realFloorAct2, m.realBrickWall, m.realBrickWall);
            // Decay collapse debris
            var beam = U.CreateBox("A2_F9_FallenBeam", pAct2, new Vector3(-1.35f, 0.16f, 78.0f), new Vector3(1.1f, 0.28f, 2.2f), m.realBrutalistWall, true, true);
            beam.transform.localRotation = Quaternion.Euler(0f, 14f, 7f);
            SpawnProp(pAct2, mdlCabinet,   "A2_F9_TiltedCab",  new Vector3( 1.75f, 0f, 78.6f), Quaternion.Euler(0f, -110f, 12f));
            SpawnProp(pAct2, mdlArchBoxes, "A2_F9_Boxes",      new Vector3(-1.55f, 0f, 79.6f), Quaternion.Euler(0f, 25f, 0f));
            // Fake-Return Brick Lobby: echoes Hotel Lobby reception & crooked HOTEL sign walled in raw red brick!
            SpawnProp(pAct2, mdlRecepCmp, "A2_F9_BrickRecep", new Vector3(1.58f, 0f, 82.8f), Quaternion.Euler(0f, -90f, 0f), 0.85f);
            AddSignPlate(pAct2, "A2_F9_CrookedHotelSign", new Vector3(2.24f, 2.42f, 82.8f), Quaternion.Euler(0f, 90f, -6f), new Vector2(1.80f, 0.42f), m.realHotelSign, m.act1Charcoal);
            AddDecorSwitch(pAct2, "A2_F9_CrimsonSw", new Vector3(-2.26f, 1.48f, 82.8f), 1f, m, crimson: true);
            AddZeroLeakSpot(pAct2, "L_A2_F9_Brick", new Vector3(0f, 3.50f, 82.8f), new Color(1.0f, 0.46f, 0.32f), 11.5f, 12f);

            // -----------------------------------------------------------------
            // BATCH 1 — ACT 3 (ALL 4 FLOORS: F10..F13, Z = 85 .. 117m)
            // -----------------------------------------------------------------
            // F10 · Barricade (Brutalist Walls + Real Mat_PlankWood Boarded Doorways + Padlocks + Toppled Wet Floor Sign, 85..93)
            AddTransitionArch(pAct3, "Arch_A2_A3", 85.0f, 2.20f, 3.45f, m.realBrutalistWall, null, 2.30f, 3.70f);
            BuildShell("A3_F10", pAct3, 85f, 93f, 2.2f, 3.45f, m.realFloorAct2, m.realBrutalistWall, m.realBrutalistWall);
            foreach (var dp in new[] { new Vector2(-2.16f, 87.6f), new Vector2(2.16f, 90.6f) })
            {
                U.CreateBox($"A3_F10_Door_{dp.y:F0}", pAct3, new Vector3(dp.x, 1.15f, dp.y), new Vector3(0.08f, 2.30f, 1.32f), m.realDoorAct2, false, true);
                U.CreateBox($"A3_F10_FrmT_{dp.y:F0}", pAct3, new Vector3(dp.x, 2.34f, dp.y), new Vector3(0.14f, 0.10f, 1.44f), m.realDoorFrame, false, true);
                float[] pzs = { 0.58f, 1.04f, 1.50f, 1.94f };
                float[] angs = { 9f, -7f, 11f, -8f };
                for (int k = 0; k < 4; k++)
                {
                    var pl = U.CreateBox($"A3_F10_Pl_{dp.y:F0}_{k}", pAct3, new Vector3(dp.x + (dp.x < 0 ? 0.08f : -0.08f), pzs[k], dp.y), new Vector3(0.055f, 0.17f, 1.62f), m.realPlankWood, false, true);
                    pl.transform.localRotation = Quaternion.Euler(angs[k], 0f, 0f);
                }
                SpawnProp(pAct3, mdlPadlock, $"A3_F10_Padlock_{dp.y:F0}", new Vector3(dp.x + (dp.x < 0 ? 0.10f : -0.10f), 1.10f, dp.y + 0.52f), Quaternion.Euler(0f, dp.x < 0 ? 90f : -90f, 0f), 1.4f);
            }
            SpawnProp(pAct3, mdlWetSign, "A3_F10_FallenSign", new Vector3(-1.35f, 0.08f, 91.2f), Quaternion.Euler(84f, 35f, 0f));
            SpawnProp(pAct3, mdlCable,   "A3_F10_Cable",      new Vector3( 1.20f, 0.01f, 87.2f), Quaternion.Euler(0f, -20f, 0f));
            AddZeroLeakSpot(pAct3, "L_A3_F10", new Vector3(0f, 3.28f, 89f), new Color(0.76f, 0.88f, 1.0f), 11.5f, 12f);

            // F11 · Chain-Link Labyrinth (REAL Alpha-Cutout Mat_ChainLink Mesh + Padlocks + Mannequin & Switches Behind Fence!, 93..101)
            AddTransitionArch(pAct3, "Arch_F10_F11", 93.0f, 2.20f, 3.45f, m.realBrutalistWall, null);
            BuildShell("A3_F11", pAct3, 93f, 101f, 2.2f, 3.45f, m.realFloorAct2, m.realBrutalistWall, m.realBrutalistWall, leftWall: false, rightWall: false);
            foreach (int side in new[] { -1, 1 })
            {
                U.CreateBox($"Wall_F11_Back_{side}",      pAct3, new Vector3(side * 4.2f, 1.725f, 97f), new Vector3(0.24f, 3.49f, 8.16f), m.realBrutalistWall, true, true);
                U.CreateBox($"FloorSlab_F11_Cage_{side}", pAct3, new Vector3(side * 3.22f, -0.106f, 97f), new Vector3(1.96f, 0.20f, 7.96f), m.realFloorAct2, true, true);
                U.CreateBox($"CeilingSlab_F11_{side}",    pAct3, new Vector3(side * 3.22f, 3.558f, 97f), new Vector3(1.96f, 0.20f, 7.96f), m.realBrutalistWall, true, true);
                U.CreateBox($"Wall_F11_EndS_{side}",      pAct3, new Vector3(side * 3.24f, 1.725f, 92.96f), new Vector3(1.96f, 3.53f, 0.24f), m.realBrutalistWall, true, true);
                U.CreateBox($"Wall_F11_EndN_{side}",      pAct3, new Vector3(side * 3.24f, 1.725f, 101.08f), new Vector3(1.96f, 3.53f, 0.24f), m.realBrutalistWall, true, true);
                AddGuardCollider(pAct3, $"CageGuard_{side}", new Vector3(side * 2.16f, 1.72f, 97f), new Vector3(0.12f, 3.45f, 8f));
                // Authentic see-through Chain-Link Mesh Panels framed by steel posts & rails!
                var fence = U.CreateBox($"A3_F11_ChainMesh_{side}", pAct3, new Vector3(side * 2.16f, 1.72f, 97f), new Vector3(0.02f, 3.32f, 7.85f), m.realChainLink, false, false);
                foreach (float fz in new[] { 93.2f, 95.7f, 98.3f, 100.8f })
                    U.CreateCylinder($"A3_F11_Post_{side}_{fz:F0}", pAct3, new Vector3(side * 2.16f, 1.72f, fz), 0.036f, 3.44f, m.act3Chain, false, true);
                foreach (float fy in new[] { 0.12f, 1.72f, 3.32f })
                    U.CreateBox($"A3_F11_Rail_{side}_{fy:F1}", pAct3, new Vector3(side * 2.16f, fy, 97f), new Vector3(0.055f, 0.055f, 7.9f), m.act3Chain, false, true);
                SpawnProp(pAct3, mdlPadlock, $"A3_F11_GateLock_{side}", new Vector3(side * 2.10f, 1.28f, 95.7f), Quaternion.Euler(0f, side > 0 ? -90f : 90f, 0f), 1.4f);
            }
            // Unreachable glowing switches + eerie mannequin & locker peeking from behind the chain-link mesh!
            AddDecorSwitch(pAct3, "A3_F11_CageSwR", new Vector3( 4.06f, 1.45f, 96.8f), -1f, m);
            AddDecorSwitch(pAct3, "A3_F11_CageSwL", new Vector3(-4.06f, 1.45f, 98.2f),  1f, m);
            SpawnProp(pAct3, pfMan1,    "A3_F11_CagedMan",    new Vector3(-3.35f, 0f, 95.6f), Quaternion.Euler(0f, 82f, 0f));
            SpawnProp(pAct3, mdlLocker, "A3_F11_CagedLocker", new Vector3( 3.65f, 0f, 98.8f), Quaternion.Euler(0f, -90f, 0f));
            AddZeroLeakSpot(pAct3, "L_A3_F11", new Vector3(0f, 3.28f, 97f), new Color(0.74f, 0.88f, 1.0f), 12f, 12f);

            // F12 · No-Exit Concentric Concrete Spiral + Dual Real HD FogVents + Industrial AC Unit (101..109)
            AddTransitionArch(pAct3, "Arch_F11_F12", 101.0f, 2.00f, 3.35f, m.realBrutalistWall, null, 2.20f, 3.45f);
            BuildShell("A3_F12", pAct3, 101f, 109f, 2.0f, 3.35f, m.realFloorAct2, m.realBrutalistWall, m.realBrutalistWall);
            foreach (float rz in new[] { 102.2f, 104.2f, 106.2f, 108.2f })
            {
                U.CreateBox($"A3_F12_RibL_{rz:F0}", pAct3, new Vector3(-1.82f, 1.54f, rz), new Vector3(0.34f, 3.12f, 0.22f), m.realBrutalistWall, true, true);
                U.CreateBox($"A3_F12_RibR_{rz:F0}", pAct3, new Vector3( 1.82f, 1.54f, rz), new Vector3(0.34f, 3.12f, 0.22f), m.realBrutalistWall, true, true);
                U.CreateBox($"A3_F12_Beam_{rz:F0}", pAct3, new Vector3( 0.00f, 3.22f, rz), new Vector3(4.06f, 0.24f, 0.26f), m.realBrutalistWall, false, true);
            }
            AddRealFogVent(pAct3, "A3_F12_VentL", new Vector3(-1.94f, 2.28f, 105.2f), Quaternion.Euler(0f,  90f, 0f), mdlVentGrille, m, wideWarning: true);
            AddRealFogVent(pAct3, "A3_F12_VentR", new Vector3( 1.94f, 2.28f, 105.2f), Quaternion.Euler(0f, -90f, 0f), mdlVentGrille, m, wideWarning: true);
            SpawnProp(pAct3, mdlAcUnit, "A3_F12_AcUnit", new Vector3(1.55f, 2.48f, 103.2f), Quaternion.Euler(0f, -90f, 0f), 0.75f);
            AddZeroLeakSpot(pAct3, "L_A3_F12", new Vector3(0f, 3.05f, 105f), new Color(0.74f, 0.84f, 0.96f), 11f, 12f);

            // F13 · Broken Jammed Elevator + Kicked-Open Exit Stairs Door (w/ Real PushBar + STAIRS Sign!) (109..117)
            AddTransitionArch(pAct3, "Arch_F12_F13", 109.0f, 2.00f, 3.35f, m.realBrutalistWall, null, 2.20f, 3.45f);
            BuildShell("A3_F13", pAct3, 109f, 117f, 2.2f, 3.45f, m.realFloorAct2, m.realBrutalistWall, m.realBrutalistWall);
            // Left wall: Authentic Jammed Persistent Elevator Facade (brushed steel + brass trim + red error lantern!)
            U.CreateBox("A3_F13_ElevFrameL",  pAct3, new Vector3(-2.14f, 1.22f, 111.40f), new Vector3(0.16f, 2.46f, 0.14f), m.realElevMetal, true, true);
            U.CreateBox("A3_F13_ElevFrameR",  pAct3, new Vector3(-2.14f, 1.22f, 113.60f), new Vector3(0.16f, 2.46f, 0.14f), m.realElevMetal, true, true);
            U.CreateBox("A3_F13_ElevFrameT",  pAct3, new Vector3(-2.14f, 2.53f, 112.50f), new Vector3(0.20f, 0.16f, 2.38f), m.realElevMetal, false, true);
            U.CreateBox("A3_F13_ElevBrass",   pAct3, new Vector3(-2.03f, 2.44f, 112.50f), new Vector3(0.03f, 0.04f, 2.22f), m.realElevBrass, false, false);
            U.CreateBox("A3_F13_ElevDoorL",   pAct3, new Vector3(-2.16f, 1.22f, 111.98f), new Vector3(0.06f, 2.42f, 1.00f), m.realElevDark, true, true);
            U.CreateBox("A3_F13_ElevDoorR",   pAct3, new Vector3(-2.16f, 1.22f, 113.02f), new Vector3(0.06f, 2.42f, 1.00f), m.realElevDark, true, true);
            U.CreateBox("A3_F13_JammedRed",   pAct3, new Vector3(-2.04f, 2.68f, 112.50f), new Vector3(0.05f, 0.10f, 0.56f), m.act3CrimsonGlow, false, false);
            // Ahead (Z=117): Kicked-Open Steel Exit Stairs Doorway bursting into Act 4 Golden Sunlight!
            U.CreateBox("Wall_F13_EndL",      pAct3, new Vector3(-1.55f, 1.725f, 117f), new Vector3(1.32f, 3.51f, 0.28f), m.realBrutalistWall, true, true);
            U.CreateBox("Wall_F13_EndR",      pAct3, new Vector3( 1.55f, 1.725f, 117f), new Vector3(1.32f, 3.51f, 0.28f), m.realBrutalistWall, true, true);
            U.CreateBox("Header_F13_End",     pAct3, new Vector3( 0.00f, 2.95f,  117f), new Vector3(2.24f, 1.02f, 0.268f), m.realBrutalistWall, true, true);
            AddSignPlate(pAct3, "A3_F13_StairsOpenSign", new Vector3(0f, 2.64f, 116.82f), Quaternion.identity, new Vector2(1.12f, 0.28f), m.realStairsOpen, m.act1Charcoal);
            // Kicked-open steel door leaf + real PushBar V2 swung open against the left cheek!
            var kickedDoor = U.CreateBox("A3_F13_KickedDoorLeaf", pAct3, new Vector3(-1.02f, 1.22f, 116.22f), new Vector3(0.08f, 2.42f, 1.32f), m.realDoorAct2, false, true);
            kickedDoor.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
            SpawnProp(pAct3, mdlPushBar, "A3_F13_PushBar", new Vector3(-0.96f, 1.05f, 116.22f), Quaternion.Euler(0f, 112f, 0f));
            U.CreateBox("A3_F13_DawnPortal", pAct3, new Vector3(0f, 1.25f, 117.16f), new Vector3(1.92f, 2.50f, 0.04f), m.act4GoldGlow, false, false);
            AddZeroLeakSpot(pAct3, "L_A3_F13", new Vector3(0f, 3.25f, 113f), new Color(0.95f, 0.88f, 0.78f), 12f, 12f);

            // -----------------------------------------------------------------
            // BATCH 2 — ACT 4 UNCANNY POCKET DIMENSION (ALL 6 FLOORS F14..F19, Z = 117 .. 171m)
            // ZERO back wall at Z=117, ZERO Act 5 wall at Z=171! Real Blender Act4 OBJs + Skyline + Cloud Sea!
            // -----------------------------------------------------------------
            // F14 · The Great Reveal (Overgrown Sunlit Canyon Atrium + Reflecting Pools + Real Vine Curtains, 117..126)
            U.CreateBox("FloorSlab_A4_F14", pAct4, new Vector3(0f, -0.10f, 121.5f), new Vector3(3.8f, 0.20f, 9.0f), m.realA4FloorWarm, true, true);
            U.CreateBox("A4_F14_CurbL",     pAct4, new Vector3(-1.84f, 0.06f, 121.5f), new Vector3(0.14f, 0.12f, 9.0f), m.realA4ConcreteWarm, true, true);
            U.CreateBox("A4_F14_CurbR",     pAct4, new Vector3( 1.84f, 0.06f, 121.5f), new Vector3(0.14f, 0.12f, 9.0f), m.realA4ConcreteWarm, true, true);
            // Invisible edge safety guard behind Z=117 so player can look back at infinite golden sky without falling!
            AddGuardCollider(pAct4, "Guard_A4_BackEdge", new Vector3(0f, 1.5f, 116.8f), new Vector3(5.0f, 3.0f, 0.2f));
            foreach (float sx in new[] { -3.3f, 3.3f })
            {
                U.CreateBox($"A4_F14_PoolBasin_{sx:F0}", pAct4, new Vector3(sx, -0.24f, 121.5f), new Vector3(2.8f, 0.16f, 8.8f), m.realA4FloorDark, true, true);
                U.CreateBox($"A4_F14_PoolWater_{sx:F0}", pAct4, new Vector3(sx, -0.09f, 121.5f), new Vector3(2.6f, 0.04f, 8.6f), m.realA4Water, false, false);
                U.CreateBox($"Wall_A4_F14_{sx:F0}",      pAct4, new Vector3(sx + (sx > 0 ? 1.5f : -1.5f), 2.5f, 121.5f), new Vector3(0.36f, 5.2f, 8.8f), m.realA4ConcreteWarm, true, true);
                U.CreateBox($"A4_F14_MossLedge_{sx:F0}", pAct4, new Vector3(sx + (sx > 0 ? 1.25f : -1.25f), 5.05f, 121.5f), new Vector3(0.45f, 0.22f, 8.6f), m.realA4Moss, false, true);
                foreach (float vz in new[] { 118.8f, 121.8f, 124.4f })
                    SpawnProp(pAct4, mdlA4VineCurt, $"A4_F14_VineCurt_{sx:F0}_{vz:F0}", new Vector3(sx + (sx > 0 ? 1.24f : -1.24f), 4.95f, vz), Quaternion.Euler(0f, sx > 0 ? -90f : 90f, 0f), 0.72f);
            }
            SpawnProp(pAct4, mdlA4Bench, "A4_F14_Bench", new Vector3(1.38f, 0f, 123.6f), Quaternion.Euler(0f, -90f, 0f), 0.85f);
            SpawnProp(pAct4, mdlA4Cone,  "A4_F14_Cone",  new Vector3(-1.35f, 0f, 119.2f), Quaternion.Euler(0f, 20f, 0f), 1.0f);

            // F15 · Shattered Observatory (Octagonal Glass Rotunda + Real Hero Blender Telescope + Draped Vines, 126..135)
            U.CreateBox("FloorSlab_A4_F15", pAct4, new Vector3(0f, -0.10f, 130.5f), new Vector3(9.2f, 0.20f, 9.0f), m.realA4FloorWarm, true, true);
            U.CreateCylinder("A4_F15_RotundaRing", pAct4, new Vector3(0f, 0.006f, 130.5f), 3.65f, 0.012f, m.realA4Brass, false, false);
            U.CreateCylinder("A4_F15_RotundaInner", pAct4, new Vector3(0f, 0.015f, 130.5f), 3.45f, 0.010f, m.realA4FloorWarm, false, false);
            for (int k = 0; k < 8; k++)
            {
                float ang = k * Mathf.PI * 0.25f + Mathf.PI * 0.125f;
                if (Mathf.Abs(Mathf.Cos(ang)) < 0.45f) continue;
                float px = Mathf.Cos(ang) * 4.50f;
                float pz = 130.5f + Mathf.Sin(ang) * 4.50f;
                U.CreateBox($"A4_F15_Rib_{k}", pAct4, new Vector3(px, 3.6f, pz), new Vector3(0.28f, 7.2f, 0.28f), m.realA4Steel, true, true);
                var gl = U.CreateBox($"A4_F15_Glass_{k}", pAct4, new Vector3(px * 0.98f, 2.8f, pz), new Vector3(0.05f, 5.2f, 2.7f), m.act4Glass, true, false);
                gl.transform.localRotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
                SpawnProp(pAct4, mdlA4VineCurt, $"A4_F15_Vine_{k}", new Vector3(px * 0.92f, 6.4f, pz), Quaternion.Euler(0f, -ang * Mathf.Rad2Deg + 90f, 0f), 0.78f);
            }
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI * 2f / 12f;
                var oc = U.CreateBox($"A4_F15_Oculus_{k}", pAct4, new Vector3(Mathf.Cos(a) * 2.4f, 7.15f, 130.5f + Mathf.Sin(a) * 2.4f), new Vector3(1.36f, 0.22f, 0.22f), m.realA4Brass, false, true);
                oc.transform.localRotation = Quaternion.Euler(0f, -(a + Mathf.PI * 0.5f) * Mathf.Rad2Deg, 0f);
            }
            // Real Hero Blender Observatory Telescope on the left rotunda deck + Concourse Bench on the right!
            SpawnProp(pAct4, mdlA4Telescope, "A4_F15_HeroTelescope", new Vector3(-2.55f, 0f, 130.8f), Quaternion.Euler(0f, 24f, 0f), 0.46f);
            SpawnProp(pAct4, mdlA4Bench,     "A4_F15_Bench",         new Vector3( 2.95f, 0f, 130.5f), Quaternion.Euler(0f, -90f, 0f), 0.90f);

            // F16 · Vertigo Scaffolding Skybridge + Real Yellow Tower Crane + Winch Machine + Service Ladder (135..144)
            U.CreateBox("FloorSlab_A4_F16", pAct4, new Vector3(0f, -0.09f, 139.5f), new Vector3(3.6f, 0.18f, 9.0f), m.realA4Grating, true, true);
            U.CreateBox("A4_F16_GirderL",   pAct4, new Vector3(-1.72f, -0.32f, 139.5f), new Vector3(0.22f, 0.36f, 8.92f), m.realA4Steel, false, true);
            U.CreateBox("A4_F16_GirderR",   pAct4, new Vector3( 1.72f, -0.32f, 139.5f), new Vector3(0.22f, 0.36f, 8.92f), m.realA4Steel, false, true);
            U.CreateBox("A4_F16_HazL",      pAct4, new Vector3(-1.62f, 0.014f, 139.5f), new Vector3(0.16f, 0.014f, 8.9f), m.realA4Hazard, false, false);
            U.CreateBox("A4_F16_HazR",      pAct4, new Vector3( 1.62f, 0.014f, 139.5f), new Vector3(0.16f, 0.014f, 8.9f), m.realA4Hazard, false, false);
            foreach (float rx in new[] { -1.74f, 1.74f })
            {
                U.CreateBox($"A4_F16_RailT_{rx:F0}", pAct4, new Vector3(rx, 1.06f, 139.5f), new Vector3(0.056f, 0.048f, 8.9f), m.realA4Steel, true, true);
                U.CreateBox($"A4_F16_RailM_{rx:F0}", pAct4, new Vector3(rx, 0.56f, 139.5f), new Vector3(0.030f, 0.030f, 8.9f), m.realA4Steel, false, true);
                AddGuardCollider(pAct4, $"Guard_F16_{rx:F0}", new Vector3(rx, 1.2f, 139.5f), new Vector3(0.14f, 2.4f, 9.0f));
                foreach (float pz in new[] { 135.5f, 137.5f, 139.5f, 141.5f, 143.5f })
                    U.CreateBox($"A4_F16_Post_{rx:F0}_{pz:F0}", pAct4, new Vector3(rx, 0.515f, pz), new Vector3(0.042f, 1.03f, 0.042f), m.realA4Steel, false, true);
            }
            // Real Blender Tower Crane towering overhead + Winch Machine platform on the left + safety cones & ladder!
            SpawnProp(pAct4, mdlA4TowerCrane, "A4_F16_HeroTowerCrane", new Vector3( 6.6f, -9.5f, 140.2f), Quaternion.Euler(0f, -155f, 0f), 0.78f);
            U.CreateBox("A4_F16_WinchDeck", pAct4, new Vector3(-3.4f, -0.10f, 139.5f), new Vector3(2.8f, 0.18f, 3.6f), m.realA4Grating, false, true);
            SpawnProp(pAct4, mdlA4Winch,  "A4_F16_HeroWinch",     new Vector3(-3.4f, 0f, 139.5f), Quaternion.Euler(0f, 90f, 0f), 0.72f);
            SpawnProp(pAct4, mdlA4Cone,   "A4_F16_ConeL",         new Vector3(-1.25f, 0f, 136.4f), Quaternion.identity, 1.0f);
            SpawnProp(pAct4, mdlA4Cone,   "A4_F16_ConeR",         new Vector3( 1.25f, 0f, 142.2f), Quaternion.Euler(0f, 45f, 0f), 1.0f);
            SpawnProp(pAct4, mdlA4Ladder, "A4_F16_ServiceLadder", new Vector3( 1.66f, 0f, 137.8f), Quaternion.Euler(0f, -90f, 0f), 0.90f);

            // F17 · The Turbine Hall (4 Real Blender Turbine Generators + Yellow Overhead Gantry, 144..153)
            U.CreateBox("FloorSlab_A4_F17", pAct4, new Vector3(0f, -0.09f, 148.5f), new Vector3(3.8f, 0.18f, 9.0f), m.realA4Grating, true, true);
            foreach (float rx in new[] { -1.84f, 1.84f })
            {
                U.CreateBox($"A4_F17_Rail_{rx:F0}", pAct4, new Vector3(rx, 1.06f, 148.5f), new Vector3(0.045f, 0.045f, 8.9f), m.realA4Steel, true, true);
                U.CreateBox($"A4_F17_MidR_{rx:F0}", pAct4, new Vector3(rx, 0.54f, 148.5f), new Vector3(0.030f, 0.030f, 8.9f), m.realA4Steel, false, true);
                AddGuardCollider(pAct4, $"Guard_F17_{rx:F0}", new Vector3(rx, 1.2f, 148.5f), new Vector3(0.14f, 2.4f, 9.0f));
            }
            // Side turbine cradles + 4 REAL Act4_TurbineGenerator.obj units!
            foreach (float sx in new[] { -5.0f, 5.0f })
            {
                U.CreateBox($"A4_F17_TurbDeck_{sx:F0}", pAct4, new Vector3(sx, -0.35f, 148.5f), new Vector3(4.2f, 0.40f, 9.0f), m.realA4FloorDark, false, true);
                foreach (float tz in new[] { 146.4f, 150.6f })
                    SpawnProp(pAct4, mdlA4Turbine, $"A4_F17_HeroTurbine_{sx:F0}_{tz:F0}", new Vector3(sx, -0.15f, tz), Quaternion.Euler(0f, sx < 0 ? 90f : -90f, 0f), 0.52f);
            }
            U.CreateBox("A4_F17_GantryL",    pAct4, new Vector3(-6.4f, 4.4f, 148.5f), new Vector3(0.52f, 9.6f, 0.52f), m.realA4Steel, false, true);
            U.CreateBox("A4_F17_GantryR",    pAct4, new Vector3( 6.4f, 4.4f, 148.5f), new Vector3(0.52f, 9.6f, 0.52f), m.realA4Steel, false, true);
            U.CreateBox("A4_F17_GantryBeam", pAct4, new Vector3( 0.0f, 8.9f, 148.5f), new Vector3(13.6f, 0.78f, 0.90f), m.realA4CraneYellow, false, true);
            U.CreateBox("A4_F17_GantryHaz",  pAct4, new Vector3( 0.0f, 8.48f, 148.5f), new Vector3(13.2f, 0.14f, 0.94f), m.realA4Hazard, false, false);

            // F18 · The Outer Lobby (Golden-Dawn Paired Limestone Colonnade + Cobra Lamps + Benches + Planters, 153..162)
            U.CreateBox("FloorSlab_A4_F18", pAct4, new Vector3(0f, -0.10f, 157.5f), new Vector3(8.2f, 0.20f, 9.0f), m.realA4FloorWarm, true, true);
            foreach (float sx in new[] { -3.5f, 3.5f })
            {
                foreach (float cz in new[] { 154.2f, 157.5f, 160.8f })
                {
                    U.CreateBox($"A4_F18_Plinth_{sx:F0}_{cz:F0}", pAct4, new Vector3(sx, 0.42f, cz), new Vector3(1.16f, 0.84f, 1.16f), m.realA4Brass, true, true);
                    U.CreateBox($"A4_F18_Pier_{sx:F0}_{cz:F0}",   pAct4, new Vector3(sx, 4.40f, cz), new Vector3(0.90f, 7.60f, 0.90f), m.realA4ConcreteWarm, true, true);
                }
                U.CreateBox($"A4_F18_Beam_{sx:F0}", pAct4, new Vector3(sx, 8.35f, 157.5f), new Vector3(1.08f, 0.56f, 8.8f), m.realA4ConcreteWarm, false, true);
                SpawnProp(pAct4, mdlA4Bench,     $"A4_F18_Bench_{sx:F0}",     new Vector3(sx * 0.72f, 0f, 156.0f), Quaternion.Euler(0f, sx < 0 ? 90f : -90f, 0f), 0.95f);
                SpawnProp(pAct4, mdlA4CobraLamp, $"A4_F18_CobraLamp_{sx:F0}", new Vector3(sx * 0.82f, 0f, 159.4f), Quaternion.Euler(0f, sx < 0 ? 90f : -90f, 0f), 0.72f);
                SpawnProp(pAct4, mdlPlanter,     $"A4_F18_Planter_{sx:F0}",   new Vector3(sx * 0.78f, 0f, 154.2f), Quaternion.identity, 0.95f);
                AddGuardCollider(pAct4, $"Guard_F18_{sx:F0}", new Vector3(sx * 1.12f, 1.5f, 157.5f), new Vector3(0.2f, 3.0f, 9.0f));
            }

            // F19 · False Ground Floor — Dusk Rooftop Helipad (Real Act4_Helipad Tex + Water Tower + Cobra Lamp + Lone Brass Portal, 162..171)
            U.CreateBox("FloorSlab_A4_F19", pAct4, new Vector3(0f, -0.12f, 166.5f), new Vector3(9.6f, 0.24f, 9.0f), m.realA4FloorDark, true, true);
            // Authentic high-res Act4_Helipad.png painted H-pad decal (+8mm above deck, zero Z-fighting!)
            AddDecalQuad(pAct4, "A4_F19_RealHelipad", new Vector3(0f, 0.012f, 166.2f), Quaternion.Euler(90f, 0f, 0f), new Vector2(6.8f, 6.8f), m.realA4Helipad);
            foreach (float sx in new[] { -4.4f, 4.4f })
            {
                foreach (float bz in new[] { 163.0f, 166.2f, 169.4f })
                    U.CreateCylinder($"A4_F19_Bol_{sx:F0}_{bz:F0}", pAct4, new Vector3(sx, 0.45f, bz), 0.14f, 0.90f, m.realA4CraneYellow, true, true);
                AddGuardCollider(pAct4, $"Guard_F19_{sx:F0}", new Vector3(sx * 1.06f, 1.5f, 166.5f), new Vector3(0.2f, 3.0f, 9.0f));
            }
            // Iconic F19 Rooftop Landmarks: Water Tower perched off left edge + Cobra Street Lamp + Exhaust Vent + Cones
            SpawnProp(pAct4, mdlA4WaterTower, "A4_F19_WaterTower", new Vector3(-7.8f, -1.8f, 166.5f), Quaternion.Euler(0f, 28f, 0f), 0.72f);
            SpawnProp(pAct4, mdlA4CobraLamp,  "A4_F19_CobraLamp",  new Vector3( 3.9f,  0.0f, 164.2f), Quaternion.Euler(0f, -110f, 0f), 0.78f);
            SpawnProp(pAct4, mdlA4RoofVent,   "A4_F19_RoofVent",   new Vector3( 3.5f,  0.0f, 168.4f), Quaternion.Euler(0f, -90f, 0f), 1.0f);
            SpawnProp(pAct4, mdlA4Cone,       "A4_F19_ConeL",      new Vector3(-3.6f,  0.0f, 164.5f), Quaternion.identity, 1.0f);
            // Lone Freestanding Brass Portal Frame at Z = 170.85 (NO Act 5 walls visible!)
            U.CreateBox("A4_F19_PortalL",   pAct4, new Vector3(-1.14f, 1.48f, 170.85f), new Vector3(0.18f, 2.96f, 0.24f), m.realA4Brass, true, true);
            U.CreateBox("A4_F19_PortalR",   pAct4, new Vector3( 1.14f, 1.48f, 170.85f), new Vector3(0.18f, 2.96f, 0.24f), m.realA4Brass, true, true);
            U.CreateBox("A4_F19_PortalT",   pAct4, new Vector3( 0.00f, 3.00f, 170.85f), new Vector3(2.48f, 0.20f, 0.26f), m.realA4Brass, false, true);
            U.CreateBox("A4_F19_Shimmer",   pAct4, new Vector3( 0.00f, 1.45f, 170.88f), new Vector3(2.08f, 2.86f, 0.03f), m.act4GoldGlow, false, false);

            // Surrounding Real Act 4 3D Tall Kenney Skyscraper Skyline (same meshes & golden PBR facades as Floor 14-19!)
            // Placed in near + far multi-layer rings plunging deep into the golden abyss fog below (zero floating bottoms!)
            const string kenneyMeshDir = "Assets/_Project/ThirdParty/Tier1_Skyline/Kenney_Retextured/Meshes";
            const string kenneyMatDir  = "Assets/_Project/ThirdParty/Tier1_Skyline/Kenney_Retextured/Materials";
            string[] kenneyMeshNames =
            {
                "Baked_building-skyscraper-a",
                "Baked_building-skyscraper-b",
                "Baked_building-skyscraper-c",
                "Baked_building-skyscraper-d",
                "Baked_building-skyscraper-e",
                "Baked_building-j",
                "Baked_building-k",
                "Baked_building-l",
                "Baked_building-n",
            };
            var kenneyMeshes = new List<Mesh>();
            foreach (string mn in kenneyMeshNames)
            {
                var km = AssetDatabase.LoadAssetAtPath<Mesh>($"{kenneyMeshDir}/{mn}.asset");
                if (km != null) kenneyMeshes.Add(km);
            }
            var kenneyGoldenMats = new List<Material>();
            foreach (string matName in new[] { "Mat_Skyline_Facade001_Golden", "Mat_Skyline_Facade006_Golden", "Mat_Skyline_Facade015_Day_Golden" })
            {
                var km = AssetDatabase.LoadAssetAtPath<Material>($"{kenneyMatDir}/{matName}.mat");
                if (km != null) kenneyGoldenMats.Add(km);
            }

            if (kenneyMeshes.Count > 0 && kenneyGoldenMats.Count > 0)
            {
                var skyRoot = U.MakeChild(pAct4, "A4_KenneySkyline_Real");
                // (x, z, yBase, widthScale, heightScale, meshIdx, matIdx, yawDeg)
                // Each Baked_building mesh is 88m tall natively -> heightScale 1.20..1.65 = 106m..145m tall,
                // plunging deep past Y = -75m into golden fog below and soaring +35..+65m above the player!
                (float x, float z, float y, float ws, float hs, int mi, int mati, float yaw)[] towerSpecs =
                {
                    // Near flanking downtown canyon (crisp architectural silhouettes framing F14..F19)
                    (-26f, 122f, -72f, 0.95f, 1.32f, 0, 1,   0f),
                    ( 27f, 125f, -76f, 1.02f, 1.42f, 2, 2,  90f),
                    (-29f, 138f, -74f, 1.08f, 1.38f, 4, 0, 180f),
                    ( 28f, 141f, -70f, 0.96f, 1.28f, 1, 1, 270f),
                    (-27f, 155f, -78f, 1.05f, 1.48f, 3, 2,  90f),
                    ( 26f, 158f, -72f, 0.98f, 1.34f, 0, 0, 180f),
                    (-25f, 172f, -74f, 1.02f, 1.36f, 2, 1,   0f),
                    ( 27f, 174f, -76f, 1.10f, 1.44f, 4, 2, 270f),

                    // Mid/Far hazy perimeter towers (dissolving atmospherically into golden ExponentialSquared fog!)
                    (-54f, 118f, -80f, 1.22f, 1.54f, 5, 1,  90f),
                    ( 56f, 122f, -82f, 1.18f, 1.58f, 6, 2,   0f),
                    (-58f, 144f, -78f, 1.25f, 1.52f, 7, 0, 180f),
                    ( 55f, 148f, -84f, 1.20f, 1.62f, 8, 1, 270f),
                    (-52f, 168f, -80f, 1.15f, 1.50f, 1, 2,  90f),
                    ( 54f, 172f, -82f, 1.24f, 1.56f, 3, 0,   0f),

                    // Deep backdrop towers behind F14 (visible when looking back into the uncanny void!)
                    (-20f,  88f, -78f, 1.12f, 1.45f, 2, 1,   0f),
                    ( 22f,  84f, -80f, 1.16f, 1.50f, 4, 2,  90f),
                    (  0f,  74f, -82f, 1.22f, 1.52f, 0, 0, 180f),

                    // Deep horizon towers ahead of F19 Helipad (silhouetted in golden mist past the brass portal!)
                    (-22f, 202f, -78f, 1.14f, 1.46f, 3, 2, 270f),
                    ( 24f, 206f, -80f, 1.18f, 1.52f, 1, 1,  90f),
                    (-44f, 198f, -84f, 1.26f, 1.60f, 5, 0,   0f),
                    ( 46f, 200f, -84f, 1.24f, 1.58f, 7, 2, 180f),
                };

                for (int i = 0; i < towerSpecs.Length; i++)
                {
                    var s = towerSpecs[i];
                    var tGo = new GameObject($"A4_KenneyTower_{i:00}");
                    tGo.transform.SetParent(skyRoot, false);
                    tGo.transform.localPosition = new Vector3(s.x, s.y, s.z);
                    tGo.transform.localRotation = Quaternion.Euler(0f, s.yaw, 0f);
                    tGo.transform.localScale = new Vector3(s.ws, s.hs, s.ws);

                    var mf = tGo.AddComponent<MeshFilter>();
                    mf.sharedMesh = kenneyMeshes[s.mi % kenneyMeshes.Count];
                    var mr = tGo.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = kenneyGoldenMats[s.mati % kenneyGoldenMats.Count];
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
            }

            // Soft golden atmospheric sun-glow halo high on the horizon behind the skyscrapers (same as Floor 18!)
            var matSunGlow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Act4_SunGlow.mat");
            if (matSunGlow != null)
            {
                AddDecalQuad(pAct4, "A4_HorizonSunGlow", new Vector3(22f, 28f, 224f), Quaternion.Euler(0f, 180f, 0f), new Vector2(54f, 54f), matSunGlow);
            }

            // Seamless golden abyss haze plane far below (dissolves cleanly into ExponentialSquared golden fog so zero void shows!)
            var matGoldenMistFloor = MakeLit("Mat_Act6_A4GoldenMistFloor", new Color(0.8431f, 0.7255f, 0.5255f), 0.0f, 0f,
                emit: new Color(0.8431f, 0.7255f, 0.5255f) * 0.45f);
            AddDecalQuad(pAct4, "A4_AbyssMist_Upper", new Vector3(0f, -44f, 144f), Quaternion.Euler(90f, 0f, 0f), new Vector2(360f, 360f), matGoldenMistFloor);
            AddDecalQuad(pAct4, "A4_CloudSea_Layer", new Vector3(0f, -34f, 144f), Quaternion.Euler(90f, 18f, 0f), new Vector2(280f, 280f), m.realA4CloudSea);

            // 1 Compliant Golden-Dawn Directional Sun inside GROUP_B_Act4 (auto-toggles with Act 4 dimension!)
            U.AddAct5DirectionalSun(pAct4, "Act6_Cleansing_Act4Sun", Quaternion.Euler(46f, 38f, 0f), new Color(1.00f, 0.84f, 0.60f), 2.35f, 0.65f);

            // -----------------------------------------------------------------
            // BATCH 2 — ACT 5 ALL 8 UNIQUE FLOORS (F20..F27, Z = 171 .. 235m)
            // Every single floor uses its REAL in-game PBR materials, signage & Blender props!
            // -----------------------------------------------------------------
            U.CreateBox("Wall_A5_BackSeal", pAct5, new Vector3(0f, 1.65f, 170.88f), new Vector3(5.0f, 3.40f, 0.24f), m.realF20Wallpaper, true, true);

            // F20 · Yellow Corridor (999 — Authentic Backrooms Wallpaper, Damp Carpet, Mop Bucket & Wall Outlets!, 171..179)
            BuildShell("A5_F20", pAct5, 171f, 179f, 2.3f, 3.2f, m.realF20Carpet, m.realF20Wallpaper, m.realF20Ceiling);
            AddBaseCrown(pAct5, "A5_F20", 171.1f, 178.9f, 2.28f, 3.2f, m.realF20Skirting);
            foreach (float fz in new[] { 173.2f, 176.8f })
                U.CreateBox($"A5_F20_Panel_{fz:F0}", pAct5, new Vector3(0f, 3.17f, fz), new Vector3(1.25f, 0.04f, 1.25f), m.realF20Fluoro, false, false);
            SpawnProp(pAct5, mdlF20Mop,    "A5_F20_MopBucket", new Vector3(-1.55f, 0f, 174.6f), Quaternion.Euler(0f, 32f, 0f));
            SpawnProp(pAct5, mdlWetSign,   "A5_F20_WetSign",   new Vector3(-1.15f, 0f, 176.2f), Quaternion.Euler(0f, 18f, 0f));
            SpawnProp(pAct5, mdlF20Outlet, "A5_F20_OutletL",   new Vector3(-2.27f, 0.38f, 173.5f), Quaternion.Euler(0f,  90f, 0f));
            SpawnProp(pAct5, mdlF20Outlet, "A5_F20_OutletR",   new Vector3( 2.27f, 0.38f, 176.4f), Quaternion.Euler(0f, -90f, 0f));
            AddZeroLeakSpot(pAct5, "L_A5_F20", new Vector3(0f, 3.04f, 175f), new Color(1.00f, 0.90f, 0.56f), 11.5f, 11f);

            // F21 · Green Suburban Basement (404 — REAL Indoor Warehouse Suburbia: Astroturf, Sidewalk, Hedges, House Facade, Picket Fence, Mailbox, Child Bike, Birdcage!, 179..187)
            AddTransitionArch(pAct5, "Arch_F20_F21", 179.0f, 2.30f, 3.20f, m.realF21Bunker, null, 2.80f, 3.60f);
            BuildShell("A5_F21", pAct5, 179f, 187f, 2.8f, 3.6f, m.realF21Turf, m.realF21Bunker, m.realF21Sky);
            // Center concrete sidewalk + storm drain grate + welcome mat
            U.CreateBox("A5_F21_Sidewalk", pAct5, new Vector3(0f, 0.010f, 183f), new Vector3(1.90f, 0.014f, 7.98f), m.realF21Sidewalk, false, false);
            SpawnProp(pAct5, mdlF21Drain,   "A5_F21_DrainGrate", new Vector3( 0.82f, 0.004f, 180.6f), Quaternion.identity);
            SpawnProp(pAct5, mdlF21WelcMat, "A5_F21_WelcomeMat", new Vector3(-1.35f, 0.018f, 183.0f), Quaternion.Euler(0f, 90f, 0f));
            // Left: Fake Suburban House Facade (Sage siding + white trim + warm glowing window + blinds) + Mailbox + Picket Fence!
            U.CreateBox("A5_F21_HouseWall",  pAct5, new Vector3(-2.62f, 1.55f, 183.0f), new Vector3(0.30f, 3.10f, 5.2f), m.realF21HouseSage, true, true);
            U.CreateBox("A5_F21_HouseEave",  pAct5, new Vector3(-2.46f, 3.12f, 183.0f), new Vector3(0.56f, 0.16f, 5.5f), m.realF21Roof, false, true);
            U.CreateBox("A5_F21_HouseWin",   pAct5, new Vector3(-2.45f, 1.72f, 183.0f), new Vector3(0.05f, 1.15f, 1.45f), m.realF21WinWarm, false, false);
            U.CreateBox("A5_F21_HouseTrim",  pAct5, new Vector3(-2.44f, 1.12f, 183.0f), new Vector3(0.09f, 0.08f, 1.62f), m.realF21TrimWhite, false, false);
            SpawnProp(pAct5, mdlF21Blinds,   "A5_F21_Blinds",    new Vector3(-2.42f, 1.72f, 183.0f), Quaternion.Euler(0f, 90f, 0f), 0.90f);
            SpawnProp(pAct5, mdlF21Mailbox,  "A5_F21_Mailbox",   new Vector3(-1.32f, 0f, 180.8f), Quaternion.Euler(0f, 90f, 0f));
            SpawnProp(pAct5, mdlF21Fence,    "A5_F21_FenceL",    new Vector3(-1.45f, 0f, 185.4f), Quaternion.Euler(0f, 90f, 0f), 0.92f);
            // Right: Trimmed Hedge Wall + Child's Bike + Empty Birdcage + Garden Hose + Yard Sprinkler!
            U.CreateBox("A5_F21_HedgeR",     pAct5, new Vector3( 2.42f, 0.95f, 183.0f), new Vector3(0.66f, 1.90f, 7.6f), m.realF21Hedge, true, true);
            SpawnProp(pAct5, mdlF21Bike,     "A5_F21_ChildBike", new Vector3( 1.52f, 0f, 182.2f), Quaternion.Euler(0f, -62f, 0f));
            SpawnProp(pAct5, mdlF21Birdcage, "A5_F21_Birdcage",  new Vector3( 1.65f, 0f, 184.6f), Quaternion.Euler(0f, -35f, 0f));
            SpawnProp(pAct5, mdlF21Hose,     "A5_F21_Hose",      new Vector3( 1.68f, 0.01f, 180.7f), Quaternion.Euler(0f, 20f, 0f));
            SpawnProp(pAct5, mdlF21Sprinkler,"A5_F21_Sprinkler", new Vector3( 1.48f, 0.01f, 185.8f), Quaternion.identity);
            // Overhead Warehouse Strip Lights on Painted Sky Ceiling
            foreach (float sz in new[] { 181.2f, 184.8f })
                U.CreateBox($"A5_F21_SkyStrip_{sz:F0}", pAct5, new Vector3(0f, 3.55f, sz), new Vector3(3.4f, 0.06f, 0.28f), m.realF21SkyPanel, false, false);
            AddZeroLeakSpot(pAct5, "L_A5_F21", new Vector3(0f, 3.36f, 183f), new Color(0.88f, 0.98f, 0.82f), 12.5f, 12f);

            // F22 · Switch Gallery (1000 — 36 Glowing Switches + Breaker Panel + Floor Cable Ramp + Thick Cables + Debris + Upside-Down Chair, 187..195)
            AddTransitionArch(pAct5, "Arch_F21_F22", 187.0f, 2.30f, 3.40f, m.realF22DarkSteel, m.realF22GreenLed, 2.80f, 3.60f);
            BuildShell("A5_F22", pAct5, 187f, 195f, 2.3f, 3.4f, m.realF22Floor, m.realF22Concrete, m.realF22Concrete);
            foreach (float sx in new[] { -2.27f, 2.27f })
            {
                float fx = sx < 0 ? 1f : -1f;
                float[] rowYs = { 1.05f, 1.48f, 1.92f };
                for (int ri = 0; ri < 3; ri++)
                    for (int ci = 0; ci < 6; ci++)
                        AddDecorSwitch(pAct5, $"A5_F22_Sw_{sx:F0}_{ri}_{ci}", new Vector3(sx, rowYs[ri], 188.2f + ci * 1.12f), fx, m, whiteGlow: (ri + ci) % 2 == 1);
            }
            SpawnProp(pAct5, mdlF22Breaker,  "A5_F22_BreakerPanel", new Vector3(-2.16f, 1.42f, 187.6f), Quaternion.Euler(0f, 90f, 0f));
            SpawnProp(pAct5, mdlF22Ramp,     "A5_F22_CableRamp",    new Vector3( 0.00f, 0.01f, 190.4f), Quaternion.identity);
            SpawnProp(pAct5, mdlF22CableRun, "A5_F22_CableRunL",    new Vector3(-1.85f, 0.01f, 191.0f), Quaternion.identity);
            SpawnProp(pAct5, mdlF22Debris,   "A5_F22_SwitchDebris", new Vector3( 1.55f, 0.01f, 193.0f), Quaternion.Euler(0f, 40f, 0f));
            SpawnProp(pAct5, pfChair,        "A5_F22_CeilChair",    new Vector3( 0.35f, 3.36f, 191.8f), Quaternion.Euler(180f, 30f, 0f));
            U.CreateBox("A5_F22_LightBar", pAct5, new Vector3(0f, 3.36f, 191f), new Vector3(0.28f, 0.04f, 6.8f), m.realF22GreenLed, false, false);
            AddZeroLeakSpot(pAct5, "L_A5_F22", new Vector3(0f, 3.20f, 191f), new Color(0.84f, 0.98f, 0.92f), 12f, 12f);

            // F23 · Poolrooms (B-∞ — Authentic V4 Ceramic Pool Tiles, Translucent Teal Water, Pool Ladder, Life Ring, Kickboard, Depth Markers & Locker Bench!, 195..203)
            AddTransitionArch(pAct5, "Arch_F22_F23", 195.0f, 2.30f, 3.40f, m.realF23PoolTile, null, 2.60f, 3.70f);
            BuildShell("A5_F23", pAct5, 195f, 203f, 2.6f, 3.7f, m.realF23FloorTile, m.realF23PoolTile, m.realF23PoolTile);
            U.CreateBox("A5_F23_Water", pAct5, new Vector3(0f, 0.06f, 199f), new Vector3(5.16f, 0.04f, 7.96f), m.realF23Water, false, false);
            foreach (float pz in new[] { 196.4f, 199.0f, 201.6f })
            {
                U.CreateBox($"A5_F23_PierL_{pz:F0}", pAct5, new Vector3(-2.15f, 1.85f, pz), new Vector3(0.62f, 3.74f, 0.62f), m.realF23PoolTile, true, true);
                U.CreateBox($"A5_F23_PierR_{pz:F0}", pAct5, new Vector3( 2.15f, 1.85f, pz), new Vector3(0.62f, 3.74f, 0.62f), m.realF23PoolTile, true, true);
                U.CreateBox($"A5_F23_Beam_{pz:F0}",  pAct5, new Vector3( 0.00f, 3.40f, pz), new Vector3(5.10f, 0.52f, 0.56f), m.realF23PoolTile, false, true);
                U.CreateBox($"A5_F23_TrimL_{pz:F0}", pAct5, new Vector3(-2.15f, 0.24f, pz), new Vector3(0.66f, 0.14f, 0.66f), m.realF23Terracotta, false, false);
                U.CreateBox($"A5_F23_TrimR_{pz:F0}", pAct5, new Vector3( 2.15f, 0.24f, pz), new Vector3(0.66f, 0.14f, 0.66f), m.realF23Terracotta, false, false);
            }
            // Iconic Poolrooms props: Ladder + Life Ring + Floating Kickboard + Drain Grate + Locker Bench + Depth Plaques
            SpawnProp(pAct5, pfPoolLad,      "A5_F23_PoolLadder",  new Vector3(-2.25f, 0f, 197.7f), Quaternion.Euler(0f, 90f, 0f));
            SpawnProp(pAct5, mdlF23LifeRing, "A5_F23_LifeRing",    new Vector3( 1.82f, 1.55f, 199.0f), Quaternion.Euler(0f, -90f, 0f));
            SpawnProp(pAct5, mdlF23Kickboard,"A5_F23_Kickboard",   new Vector3(-0.75f, 0.085f, 200.2f), Quaternion.Euler(0f, 28f, 0f));
            SpawnProp(pAct5, mdlF23Drain,    "A5_F23_DrainGrate",  new Vector3( 0.55f, 0.01f, 197.4f), Quaternion.identity);
            SpawnProp(pAct5, pfLockerBench,  "A5_F23_LockerBench", new Vector3( 2.10f, 0.06f, 200.3f), Quaternion.Euler(0f, -90f, 0f), 0.78f);
            AddDecalQuad(pAct5, "A5_F23_Depth12M",   new Vector3(-1.82f, 1.25f, 196.4f), Quaternion.Euler(0f, -90f, 0f), new Vector2(0.48f, 0.24f), m.realF23Depth12M);
            AddDecalQuad(pAct5, "A5_F23_NoDiving",   new Vector3( 1.82f, 1.25f, 201.6f), Quaternion.Euler(0f,  90f, 0f), new Vector2(0.48f, 0.24f), m.realF23NoDiving);
            U.CreateBox("A5_F23_Skylight", pAct5, new Vector3(0f, 3.68f, 199f), new Vector3(2.2f, 0.04f, 4.8f), m.realF23SkyGlow, false, false);
            AddZeroLeakSpot(pAct5, "L_A5_F23", new Vector3(0f, 3.50f, 199f), new Color(0.68f, 0.96f, 1.0f), 13.5f, 12f);

            // F24 · Cave Playground (??? — Basalt Cavern, Rubber Mulch, Slide, Rusted Tricycle, Spring Rider, Play Area Sign, Hopscotch, Ceiling Roots & Work Floodlamp!, 203..211)
            AddTransitionArch(pAct5, "Arch_F23_F24", 203.0f, 2.60f, 3.70f, m.realF24Basalt, null, 2.80f, 4.00f);
            BuildShell("A5_F24", pAct5, 203f, 211f, 2.8f, 4.0f, m.realF24DampStone, m.realF24Basalt, m.realF24Basalt);
            U.CreateBox("A5_F24_MulchPad", pAct5, new Vector3(0f, 0.008f, 207.2f), new Vector3(4.2f, 0.014f, 6.4f), m.realF24Mulch, false, false);
            AddDecalQuad(pAct5, "A5_F24_Hopscotch", new Vector3(0.05f, 0.024f, 205.4f), Quaternion.Euler(90f, 0f, 0f), new Vector2(1.1f, 2.4f), m.realF24Hopscotch);
            foreach (float cz in new[] { 204.4f, 207.0f, 209.6f })
            {
                var rl = U.CreateBox($"A5_F24_RockL_{cz:F0}", pAct5, new Vector3(-2.45f, 1.9f, cz), new Vector3(1.1f, 4.1f, 1.5f), m.realF24Basalt, true, true);
                rl.transform.localRotation = Quaternion.Euler(4f, 10f, 8f);
                var rr = U.CreateBox($"A5_F24_RockR_{cz:F0}", pAct5, new Vector3( 2.45f, 1.9f, cz), new Vector3(1.1f, 4.1f, 1.5f), m.realF24Basalt, true, true);
                rr.transform.localRotation = Quaternion.Euler(-4f, -8f, -9f);
            }
            // Slide + Monkey Bars using authentic weathered F24 plastic materials!
            U.CreateBox("A5_F24_SlideDeck", pAct5, new Vector3(-1.70f, 1.55f, 205.8f), new Vector3(0.95f, 0.12f, 0.95f), m.realF24Yellow, true, true);
            foreach (float dx in new[] { -0.42f, 0.42f })
                foreach (float dz in new[] { -0.42f, 0.42f })
                    U.CreateCylinder($"A5_F24_SPost_{dx:F1}_{dz:F1}", pAct5, new Vector3(-1.70f + dx, 0.94f, 205.8f + dz), 0.04f, 1.92f, m.realF24Blue, false, true);
            var chute = U.CreateBox("A5_F24_SlideChute", pAct5, new Vector3(-1.60f, 0.85f, 207.5f), new Vector3(0.62f, 0.08f, 2.45f), m.realF24Red, true, true);
            chute.transform.localRotation = Quaternion.Euler(34f, 0f, 0f);
            foreach (float rz in new[] { 205.4f, 206.8f, 208.2f })
                U.CreateCylinder($"A5_F24_MBar_{rz:F0}", pAct5, new Vector3(1.70f, 1.14f, rz), 0.04f, 2.32f, m.realF24Green, false, true);
            var topRail = U.CreateCylinder("A5_F24_TopRail", pAct5, new Vector3(1.70f, 2.25f, 206.8f), 0.045f, 3.0f, m.realF24Yellow, false, true);
            topRail.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Iconic F24 childhood relics & cave roots!
            SpawnProp(pAct5, mdlF24Sign,      "A5_F24_PlayAreaSign", new Vector3(-1.82f, 0f, 204.0f), Quaternion.Euler(0f, 35f, 0f));
            SpawnProp(pAct5, mdlF24Trike,     "A5_F24_Tricycle",     new Vector3( 1.25f, 0.015f, 209.2f), Quaternion.Euler(0f, -130f, 0f));
            SpawnProp(pAct5, mdlF24Spring,    "A5_F24_SpringRider",  new Vector3(-1.45f, 0.015f, 209.6f), Quaternion.Euler(0f, 48f, 0f));
            SpawnProp(pAct5, mdlF24Bucket,    "A5_F24_BucketShovel", new Vector3( 1.15f, 0.015f, 205.2f), Quaternion.Euler(0f, 20f, 0f));
            SpawnProp(pAct5, mdlF24Backpack,  "A5_F24_Backpack",     new Vector3(-1.12f, 0.015f, 208.5f), Quaternion.Euler(0f, 65f, 0f));
            SpawnProp(pAct5, mdlF24Lunchbox,  "A5_F24_Lunchbox",     new Vector3( 1.48f, 0.015f, 207.2f), Quaternion.Euler(0f, -18f, 0f));
            SpawnProp(pAct5, mdlF24FloodLamp, "A5_F24_FloodLamp",    new Vector3(-1.60f, 0.015f, 204.8f), Quaternion.Euler(0f, 40f, 0f));
            SpawnProp(pAct5, mdlF24Roots,     "A5_F24_CeilingRoots", new Vector3( 0.00f, 3.92f,  207.0f), Quaternion.identity, 1.1f);
            AddZeroLeakSpot(pAct5, "L_A5_F24", new Vector3(0f, 3.72f, 207f), new Color(1.00f, 0.92f, 0.78f), 12.5f, 12f);

            // F25 · Grand Casino (777 — Authentic Casino777 Carpet, Mahogany & Gold Slot Machines w/ Real Reels, Glowing CASINO 777 Marquee, Sunken Roulette Medallion & Neon!, 211..219)
            AddTransitionArch(pAct5, "Arch_F24_F25", 211.0f, 2.60f, 3.80f, m.realF25Mahogany, m.realF25AmberLED, 2.80f, 4.00f);
            BuildShell("A5_F25", pAct5, 211f, 219f, 2.6f, 3.8f, m.realF25CarpetRed, m.realF25Mahogany, m.realF25CeilIndigo);
            U.CreateBox("A5_F25_TrimL", pAct5, new Vector3(-1.58f, 0.008f, 215f), new Vector3(0.12f, 0.014f, 7.7f), m.realF25Gold, false, false);
            U.CreateBox("A5_F25_TrimR", pAct5, new Vector3( 1.58f, 0.008f, 215f), new Vector3(0.12f, 0.014f, 7.7f), m.realF25Gold, false, false);
            // Center floor sunken Roulette Wheel Medallion (real Mat_C777_RouletteWheel framed cleanly in mahogany & gold with >= 7mm vertical step separation!)
            U.CreateBox("A5_F25_RouletteFrame", pAct5, new Vector3(0f, 0.007f, 215.0f), new Vector3(2.68f, 0.014f, 2.68f), m.realF25Gold, false, false);
            U.CreateBox("A5_F25_RouletteInlay", pAct5, new Vector3(0f, 0.017f, 215.0f), new Vector3(2.54f, 0.010f, 2.54f), m.realF25Mahogany, false, false);
            AddDecalQuad(pAct5, "A5_F25_RouletteWheel", new Vector3(0f, 0.029f, 215.0f), Quaternion.Euler(90f, 0f, 0f), new Vector2(2.44f, 2.44f), m.realF25Roulette);
            // Overhead glowing CASINO 777 & WELCOME marquees!
            AddSignPlate(pAct5, "A5_F25_SignCasino777", new Vector3(0f, 3.22f, 212.4f), Quaternion.identity, new Vector2(2.60f, 0.64f), m.realF25Sign777, m.realF25Gold);
            AddSignPlate(pAct5, "A5_F25_SignWelcome",   new Vector3(0f, 3.22f, 217.6f), Quaternion.identity, new Vector2(2.20f, 0.56f), m.realF25SignWelcome, m.realF25Gold);
            // Gold-ribbed arches + Magenta/Cyan casino neon vertical strips (zero coplanar overlap between pillars, ceiling beam & slot machines!)
            foreach (float gz in new[] { 212.2f, 215.0f, 217.8f })
            {
                U.CreateBox($"A5_F25_GoldL_{gz:F0}", pAct5, new Vector3(-2.48f, 1.78f, gz), new Vector3(0.18f, 3.58f, 0.16f), m.realF25Gold, false, true);
                U.CreateBox($"A5_F25_GoldR_{gz:F0}", pAct5, new Vector3( 2.48f, 1.78f, gz), new Vector3(0.18f, 3.58f, 0.16f), m.realF25Gold, false, true);
                U.CreateBox($"A5_F25_GoldT_{gz:F0}", pAct5, new Vector3( 0.00f, 3.68f, gz), new Vector3(5.18f, 0.22f, 0.20f), m.realF25CeilGold, false, true);
                U.CreateBox($"A5_F25_NeonL_{gz:F0}", pAct5, new Vector3(-2.37f, 1.78f, gz), new Vector3(0.03f, 3.40f, 0.05f), m.realF25NeonMag, false, false);
                U.CreateBox($"A5_F25_NeonR_{gz:F0}", pAct5, new Vector3( 2.37f, 1.78f, gz), new Vector3(0.03f, 3.40f, 0.05f), m.realF25NeonCyan, false, false);
            }
            // Flanking Slot Machine Banks displaying REAL Mat_C777_SlotReels reels + gold canopies!
            foreach (float sx in new[] { -2.02f, 2.02f })
                foreach (float sz in new[] { 213.4f, 215.0f, 216.6f })
                {
                    float faceDir = sx < 0 ? 1f : -1f;
                    U.CreateBox($"A5_F25_Slot_{sx:F0}_{sz:F0}",    pAct5, new Vector3(sx, 0.90f, sz), new Vector3(0.68f, 1.80f, 0.78f), m.realF25Mahogany, true, true);
                    U.CreateBox($"A5_F25_SlotCap_{sx:F0}_{sz:F0}", pAct5, new Vector3(sx, 1.85f, sz), new Vector3(0.74f, 0.10f, 0.84f), m.realF25Gold, false, true);
                    AddDecalQuad(pAct5, $"A5_F25_Reels_{sx:F0}_{sz:F0}", new Vector3(sx + faceDir * 0.355f, 1.24f, sz), Quaternion.Euler(0f, faceDir > 0 ? -90f : 90f, 0f), new Vector2(0.62f, 0.44f), m.realF25SlotReels);
                    U.CreateBox($"A5_F25_Marq_{sx:F0}_{sz:F0}",    pAct5, new Vector3(sx + faceDir * 0.35f, 1.66f, sz), new Vector3(0.03f, 0.14f, 0.60f), m.realF25AmberLED, false, false);
                }
            AddZeroLeakSpot(pAct5, "L_A5_F25", new Vector3(0f, 3.55f, 215f), new Color(1.00f, 0.82f, 0.44f), 13.5f, 12f);

            // F26 · Red Waiting Room (666 — Authentic Crimson Wallpaper, Obsidian Marble, Velvet Benches, NOW SERVING Sign, Ticket Dispenser, Velvet Stanchions, Tilted Painting & Backward Clock!, 219..227)
            AddTransitionArch(pAct5, "Arch_F25_F26", 219.0f, 2.50f, 3.60f, m.realF26Mahogany, m.realF26CrimsonNeon, 2.60f, 3.80f);
            BuildShell("A5_F26", pAct5, 219f, 227f, 2.5f, 3.6f, m.realF26Obsidian, m.realF26Wallpaper, m.realF26CeilWood);
            AddBaseCrown(pAct5, "A5_F26", 219.1f, 226.9f, 2.48f, 3.6f, m.realF26Mahogany);
            U.CreateBox("A5_F26_Runner", pAct5, new Vector3(0f, 0.008f, 223f), new Vector3(1.65f, 0.014f, 7.8f), m.realF26Runner, false, false);
            // Velvet Lounge Benches + Brass Ashtray + Magazine Rack + Umbrella Stand + Ticket Dispenser + Velvet Stanchions!
            SpawnProp(pAct5, mdlLoungeBench, "A5_F26_BenchL1",    new Vector3(-1.88f, 0f, 221.2f), Quaternion.Euler(0f,  90f, 0f));
            SpawnProp(pAct5, mdlLoungeBench, "A5_F26_BenchL2",    new Vector3(-1.88f, 0f, 224.6f), Quaternion.Euler(0f,  90f, 0f));
            SpawnProp(pAct5, mdlLoungeBench, "A5_F26_BenchR1",    new Vector3( 1.88f, 0f, 221.2f), Quaternion.Euler(0f, -90f, 0f));
            SpawnProp(pAct5, mdlLoungeBench, "A5_F26_BenchR2",    new Vector3( 1.88f, 0f, 224.6f), Quaternion.Euler(0f, -90f, 0f));
            SpawnProp(pAct5, mdlF26NowServ,  "A5_F26_NowServing", new Vector3( 0.00f, 2.92f, 223.0f), Quaternion.Euler(0f, 180f, 0f), 1.15f);
            SpawnProp(pAct5, mdlF26Ticket,   "A5_F26_TicketDisp", new Vector3(-1.55f, 0f, 223.0f), Quaternion.Euler(0f,  90f, 0f));
            SpawnProp(pAct5, mdlF26MagRack,  "A5_F26_MagRack",    new Vector3( 1.98f, 0f, 223.0f), Quaternion.Euler(0f, -90f, 0f));
            SpawnProp(pAct5, mdlF26Ashtray,  "A5_F26_Ashtray",    new Vector3(-1.58f, 0f, 225.8f), Quaternion.identity);
            SpawnProp(pAct5, mdlF26Umbrella, "A5_F26_Umbrella",   new Vector3( 1.85f, 0f, 220.0f), Quaternion.identity);
            SpawnProp(pAct5, mdlF26Stanchion,"A5_F26_StanL1",     new Vector3(-1.12f, 0f, 220.2f), Quaternion.identity);
            SpawnProp(pAct5, mdlF26Stanchion,"A5_F26_StanL2",     new Vector3(-1.12f, 0f, 222.0f), Quaternion.identity);
            SpawnProp(pAct5, mdlF26Rope,     "A5_F26_VelvetRope", new Vector3(-1.12f, 0.72f, 221.1f), Quaternion.Euler(0f, 90f, 0f));
            SpawnProp(pAct5, mdlF26Painting, "A5_F26_TiltedArt",  new Vector3(-2.46f, 1.95f, 223.0f), Quaternion.Euler(0f,  90f, 0f));
            // Iconic Giant Backward Clock Dial mounted on right wall!
            U.CreateCylinder("A5_F26_ClockBezel", pAct5, new Vector3(2.44f, 2.02f, 223.0f), 0.66f, 0.08f, m.realF26Brass, false, false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            AddDecalQuad(pAct5, "A5_F26_BackwardClock", new Vector3(2.39f, 2.02f, 223.0f), Quaternion.Euler(0f, 90f, 0f), new Vector2(1.18f, 1.18f), m.realF26ClockDial);
            U.CreateBox("A5_F26_RedStrip", pAct5, new Vector3(0f, 3.54f, 223f), new Vector3(1.8f, 0.04f, 5.8f), m.realF26CrimsonNeon, false, false);
            AddZeroLeakSpot(pAct5, "L_A5_F26", new Vector3(0f, 3.36f, 223f), new Color(1.00f, 0.28f, 0.22f), 12.5f, 12f);

            // F27 · Keycard Hall (000 — Turnstile, Sector 000 Sign, Dual Keycard Readers, Glass Guard-Badge Vitrine & Pure-White Bleaching Seam!, 227..235)
            AddTransitionArch(pAct5, "Arch_F26_F27", 227.0f, 2.30f, 3.50f, m.realF27Chrome, m.act5KeycardCyan, 2.50f, 3.60f);
            BuildShell("A5_F27_Dark",  pAct5, 227f, 231.5f, 2.3f, 3.5f, m.realF27Marble, m.realF27WarnWall, m.act5KeycardWall);
            BuildShell("A5_F27_White", pAct5, 231.5f, 235f, 2.3f, 3.5f, m.realA6Ceramic, m.realF27WhiteWall, m.realF27WhiteWall);
            // Security Turnstile + Sector 000 Archway Sign (floor-standing at Z=227.35!) + Dual Keycard Readers + Relic Display Vitrine!
            SpawnProp(pAct5, mdlF27Turnstile, "A5_F27_TurnstileL", new Vector3(-1.46f, 0f, 228.5f), Quaternion.identity);
            SpawnProp(pAct5, mdlF27Turnstile, "A5_F27_TurnstileR", new Vector3( 1.46f, 0f, 228.5f), Quaternion.identity);
            SpawnProp(pAct5, mdlF27SecSign,   "A5_F27_SectorSign", new Vector3( 0.00f, 0.0f, 227.35f), Quaternion.Euler(0f, 180f, 0f), 0.95f);
            SpawnProp(pAct5, mdlF27Reader,    "A5_F27_ReaderL",    new Vector3(-2.22f, 1.32f, 229.8f), Quaternion.Euler(0f,  90f, 0f));
            SpawnProp(pAct5, mdlF27Reader,    "A5_F27_ReaderR",    new Vector3( 2.22f, 1.32f, 229.8f), Quaternion.Euler(0f, -90f, 0f));
            // Minimal marble pedestal + glass vitrine holding Guard Badge + Desk Logbook right at the bleaching transition!
            U.CreateBox("A5_F27_VitrinePlinth", pAct5, new Vector3(-1.55f, 0.50f, 230.6f), new Vector3(0.68f, 1.00f, 0.68f), m.realF27Marble, true, true);
            U.CreateBox("A5_F27_VitrineGlass",  pAct5, new Vector3(-1.55f, 1.34f, 230.6f), new Vector3(0.62f, 0.68f, 0.62f), m.realF27VitrineGlass, false, false);
            U.CreateBox("A5_F27_VitrineBadge",  pAct5, new Vector3(-1.55f, 1.16f, 230.6f), new Vector3(0.24f, 0.04f, 0.34f), m.realF27GuardBadge, false, false);
            U.CreateBox("A5_F27_LogPedestal",   pAct5, new Vector3( 1.55f, 0.45f, 230.6f), new Vector3(0.72f, 0.90f, 0.56f), m.realF27Marble, true, true);
            SpawnProp(pAct5, mdlF27Logbook, "A5_F27_DeskLogbook", new Vector3(1.55f, 0.91f, 230.6f), Quaternion.Euler(0f, -35f, 0f));
            foreach (float sx in new[] { -2.26f, 2.26f })
                U.CreateBox($"A5_F27_Seam_{sx:F0}", pAct5, new Vector3(sx, 1.75f, 231.5f), new Vector3(0.05f, 3.45f, 0.16f), m.realF27LightSlit, false, false);
            U.CreateBox("A5_F27_CeilSlit", pAct5, new Vector3(0f, 3.46f, 233.2f), new Vector3(0.24f, 0.04f, 3.2f), m.realF27LightSlit, false, false);
            AddZeroLeakSpot(pAct5, "L_A5_F27_Cyan",  new Vector3(0f, 3.30f, 229.5f), new Color(0.50f, 0.92f, 1.0f), 11f, 10f);
            AddZeroLeakSpot(pAct5, "L_A5_F27_White", new Vector3(0f, 3.30f, 233.2f), new Color(0.97f, 0.99f, 1.0f), 12.5f, 10f);

            // -----------------------------------------------------------------
            // SEGMENT 6: THE CLEANSING CHAMBER (Z = 235 .. 248m) — LIM-05 FINALE
            // Upgraded with Real Act 6/7 Wave-1 Ceramic Surfaces, Ceiling Purge Emitter & Relay Prisms!
            // Zero-Z-Fight structural tolerances across every wall, header, ceiling corner, ring & frame!
            // -----------------------------------------------------------------
            U.CreateBox("FloorSlab_Clean",  pClean, new Vector3(0f, -0.10f, 241.5f), new Vector3(10.2f, 0.20f, 13.0f), m.realA6Ceramic, true, true);
            U.CreateBox("Wall_Clean_L",     pClean, new Vector3(-5.10f, 3.00f, 241.5f), new Vector3(0.28f, 6.04f, 13.12f), m.realA6Ceramic, true, true);
            U.CreateBox("Wall_Clean_R",     pClean, new Vector3( 5.10f, 3.00f, 241.5f), new Vector3(0.28f, 6.04f, 13.12f), m.realA6Ceramic, true, true);
            U.CreateBox("Wall_Clean_ChL",   pClean, new Vector3(-3.68f, 3.00f, 235.0f), new Vector3(2.72f, 6.08f, 0.28f), m.realA6Ceramic, true, true);
            U.CreateBox("Wall_Clean_ChR",   pClean, new Vector3( 3.68f, 3.00f, 235.0f), new Vector3(2.72f, 6.08f, 0.28f), m.realA6Ceramic, true, true);
            U.CreateBox("Header_Clean_In",  pClean, new Vector3( 0.00f, 4.768f, 235.0f), new Vector3(4.80f, 2.504f, 0.268f), m.realA6Ceramic, true, true);
            // Non-overlapping 4-piece Oculus ceiling slabs (zero corner Z-fighting!)
            U.CreateBox("CeilingSlab_ClnS", pClean, new Vector3( 0.00f, 6.06f, 237.10f), new Vector3(10.20f, 0.24f, 4.20f), m.realA6Ceramic, true, true);
            U.CreateBox("CeilingSlab_ClnN", pClean, new Vector3( 0.00f, 6.06f, 245.90f), new Vector3(10.20f, 0.24f, 4.20f), m.realA6Ceramic, true, true);
            U.CreateBox("CeilingSlab_ClnW", pClean, new Vector3(-3.60f, 6.06f, 241.50f), new Vector3( 3.00f, 0.24f, 4.60f), m.realA6Ceramic, true, true);
            U.CreateBox("CeilingSlab_ClnE", pClean, new Vector3( 3.60f, 6.06f, 241.50f), new Vector3( 3.00f, 0.24f, 4.60f), m.realA6Ceramic, true, true);
            U.CreateBox("Clean_OculusGlow", pClean, new Vector3( 0.00f, 6.24f, 241.50f), new Vector3( 4.20f, 0.08f, 4.60f), m.pureWhiteGlow, false, false);

            // Real Act 6/7 Wave-1 Blender Hero Props: Central Ceiling Purge Emitter & 4 Column Relay Prisms!
            SpawnProp(pClean, pfA7PurgeEmit, "Clean_HeroPurgeEmitter", new Vector3(0f, 5.98f, 241.5f), Quaternion.identity, 1.35f);

            // Cleansing floor concentric rings with >= 8mm vertical separation (zero Z-fighting!)
            U.CreateCylinder("Clean_OuterRing", pClean, new Vector3(0f, 0.006f, 241.5f), 2.25f, 0.012f, m.realA6Platinum, false, false);
            U.CreateCylinder("Clean_DarkDrain", pClean, new Vector3(0f, 0.016f, 241.5f), 2.00f, 0.010f, m.darkObsidian, false, false);
            U.CreateCylinder("Clean_CenterPad", pClean, new Vector3(0f, 0.026f, 241.5f), 1.80f, 0.010f, m.realA6Ceramic, false, false);
            foreach (float cx in new[] { -3.3f, 3.3f })
                foreach (float cz in new[] { 238.2f, 244.8f })
                {
                    U.CreateBox($"Clean_Col_{cx:F0}_{cz:F0}",  pClean, new Vector3(cx, 2.98f, cz), new Vector3(0.44f, 6.00f, 0.44f), m.realA6Ceramic, true, true);
                    U.CreateBox($"Clean_Trim_{cx:F0}_{cz:F0}", pClean, new Vector3(cx, 0.145f, cz), new Vector3(0.50f, 0.27f, 0.50f), m.realA6Platinum, false, true);
                    float yaw = (cx < 0 ? 90f : -90f) + (cz < 241.5f ? 28f : -28f);
                    SpawnProp(pClean, pfA7RelayPrism, $"Clean_RelayPrism_{cx:F0}_{cz:F0}", new Vector3(cx * 0.78f, 0f, cz), Quaternion.Euler(0f, yaw, 0f), 0.92f);
                }

            U.CreateBox("Wall_Clean_BackL", pClean, new Vector3(-3.16f, 3.00f, 248.0f), new Vector3(3.84f, 6.08f, 0.28f), m.realA6Ceramic, true, true);
            U.CreateBox("Wall_Clean_BackR", pClean, new Vector3( 3.16f, 3.00f, 248.0f), new Vector3(3.84f, 6.08f, 0.28f), m.realA6Ceramic, true, true);
            U.CreateBox("Header_Clean_Back",pClean, new Vector3( 0.00f, 4.86f, 248.0f), new Vector3(2.68f, 2.34f, 0.268f), m.realA6Ceramic, true, true);
            U.CreateBox("Clean_FrameL",     pClean, new Vector3(-1.22f, 1.83f, 247.84f), new Vector3(0.12f, 3.68f, 0.16f), m.realA6Platinum, true, true);
            U.CreateBox("Clean_FrameR",     pClean, new Vector3( 1.22f, 1.83f, 247.84f), new Vector3(0.12f, 3.68f, 0.16f), m.realA6Platinum, true, true);
            U.CreateBox("Clean_FrameT",     pClean, new Vector3( 0.00f, 3.74f, 247.84f), new Vector3(2.60f, 0.14f, 0.20f), m.realA6Platinum, false, true);
            U.CreateBox("Clean_PortalGlow", pClean, new Vector3( 0.00f, 1.85f, 248.10f), new Vector3(2.36f, 3.68f, 0.06f), m.pureWhiteGlow, true, false);
            AddZeroLeakSpot(pClean, "L_Clean_Oculus", new Vector3(0f, 5.75f, 241.5f), new Color(0.97f, 0.99f, 1.0f), 19f, 18f);

            // Custom Pure-White Studio ReflectionProbe covering Cleansing Sanctuary (zero frame-0 glitches!)
            var studioCm = AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/_Project/Textures/Act6_7/Cubemap_Act6_PureWhiteStudio.asset");
            if (studioCm != null)
            {
                var rpGo = new GameObject("Clean_Sanctuary_ReflectionProbe");
                rpGo.transform.SetParent(pClean, false);
                rpGo.transform.localPosition = new Vector3(0f, 3.0f, 241.5f);
                var rp = rpGo.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Custom;
                rp.customBakedTexture = studioCm;
                rp.boxProjection = true;
                rp.size = new Vector3(12f, 7f, 15f);
                rp.intensity = 0.92f;
            }

            // Quiet dreamy nostalgic ambience + Wire Act6CleansingCorridorController
            U.AddFloorAmbienceAudio(root.transform, "Act6_CleansingAmbience", "Assets/_Project/Audio/SFX/SFX_Act5_FluorescentHum_119838.mp3", 0.06f);
            var ctrl = root.AddComponent<Act6CleansingCorridorController>();
            var shiftClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_Act4to5_FallWhoosh_730959.mp3");
            var chimeClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_ElevatorDing.wav");
            ctrl.Configure(grpPre.gameObject, grpAct4.gameObject, grpPost.gameObject, shiftClip, chimeClip);

            // Cleansing Beam Cutscene FX (4 Prism Relay Lasers + Core/SHD-04A Beam + 4 Ascending Halo Rings + Zero-Leak Beam Spot)
            BuildCleansingCutsceneFx(root, pClean, m, shiftClip, chimeClip);

            // Default prefab active states (Act 4 & Post-Act 4 start hidden until reached!)
            grpPre.gameObject.SetActive(true);
            grpAct4.gameObject.SetActive(false);
            grpPost.gameObject.SetActive(false);

            fir.SetReferences(new List<LightSwitch>(), new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn);

            string prefabPath = $"{FloorDir}/Floor_Act6_Cleansing.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            // FloorConfigSO
            string cfgPath = $"{CfgDir}/FloorConfig_Act6_Cleansing.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(cfgPath) ?? ScriptableObject.CreateInstance<FloorConfigSO>();
            cfg.presetName = "Act6_Cleansing (Nostalgic Act 1–5 Memory Corridor)";
            cfg.description = "252m straight nostalgic walkthrough covering all 28 floors of Acts 1–5 + Uncanny Act 4 Pocket Dimension + Cleansing Chamber.";
            cfg.walkSpeed = 4.2f; cfg.sprintSpeed = 7.2f; cfg.crouchSpeed = 2.0f;
            cfg.standHeight = 1.8f; cfg.standCameraY = 1.62f;
            cfg.ambientLitSky     = new Color(0.46f, 0.48f, 0.52f);
            cfg.ambientLitEquator = new Color(0.36f, 0.37f, 0.40f);
            cfg.ambientLitGround  = new Color(0.24f, 0.25f, 0.28f);
            cfg.ambientDarkSky     = cfg.ambientLitSky;
            cfg.ambientDarkEquator = cfg.ambientLitEquator;
            cfg.ambientDarkGround  = cfg.ambientLitGround;
            cfg.moonlightIntensity = 0f; cfg.flashlightIntensity = 36f; cfg.flashlightRange = 24f; cfg.flashlightSpotAngle = 55f;
            if (!AssetDatabase.Contains(cfg)) AssetDatabase.CreateAsset(cfg, cfgPath);
            EditorUtility.SetDirty(cfg);

            // FloorDefinitionSO
            string defPath = $"{DefDir}/FloorDef_30_Act6_Cleansing.asset";
            var def = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(defPath) ?? ScriptableObject.CreateInstance<FloorDefinitionSO>();
            def.floorId = "act6_cleansing";
            def.floorDisplayCode = "CLN";
            def.floorTitle = "Act 6 · Cleansing Memory Corridor";
            def.description = "Flashback corridor uniting every floor from Acts 1–5 with the Uncanny Act 4 pocket dimension and Cleansing Chamber.";
            def.isSafeLobby = true;
            def.enableFog = false;
            def.preserveDaylightOnEscape = true;
            def.useFloorFogMode = false;
            def.useIndoorDistanceFog = false;
            def.hidePersistentElevator = true;
            def.useRelocatingElevator = false;
            def.elevatorHasEntryAnchor = false;
            def.floorConfig = cfg;
            def.layoutPrefab = prefab;
            def.panelButtonLabel = "CLN";
            def.hiddenUntilUnlocked = true;
            def.overrideSpawnPoint = true;
            def.spawnWorldPosition = new Vector3(0f, 0.05f, -1.2f);
            def.spawnYaw = 0f;
            def.watcherMode = WatcherMode.None;
            if (!AssetDatabase.Contains(def)) AssetDatabase.CreateAsset(def, defPath);
            EditorUtility.SetDirty(def);

            return def;
        }

        // =====================================================================
        // 3. HELPERS (Compliant with Patches #1, #2, #5)
        // =====================================================================
        private static void BuildShell(string prefix, Transform parent, float z0, float z1, float halfW, float h,
            Material floorM, Material wallM, Material ceilM, bool leftWall = true, bool rightWall = true)
        {
            float zc = 0.5f * (z0 + z1);
            float len = z1 - z0;
            U.CreateBox($"FloorSlab_{prefix}",   parent, new Vector3(0f, -0.10f, zc), new Vector3(halfW * 2f, 0.20f, len), floorM, true, true);
            U.CreateBox($"CeilingSlab_{prefix}", parent, new Vector3(0f, h + 0.10f, zc), new Vector3(halfW * 2f, 0.20f, len), ceilM, true, true);
            // Embed walls 2cm into floor & ceiling slabs so there are ZERO light cracks AND ZERO Y=0/Y=h coplanar Z-fighting!
            if (leftWall)  U.CreateBox($"Wall_{prefix}_L", parent, new Vector3(-halfW - 0.12f, h * 0.5f, zc), new Vector3(0.24f, h + 0.04f, len), wallM, true, true);
            if (rightWall) U.CreateBox($"Wall_{prefix}_R", parent, new Vector3( halfW + 0.12f, h * 0.5f, zc), new Vector3(0.24f, h + 0.04f, len), wallM, true, true);
        }

        private static void AddZeroLeakSpot(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var l = go.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                l, color, intensity, range,
                152f, 92f,
                LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
        }

        private static void AddDecorSwitch(Transform parent, string name, Vector3 pos, float faceX, Mats m, bool crimson = false, bool whiteGlow = false)
        {
            U.CreateBox($"{name}_Pl",  parent, pos, new Vector3(0.026f, 0.20f, 0.13f), m.pureWhite, false, false);
            U.CreateBox($"{name}_Tg",  parent, pos + new Vector3(faceX * 0.02f, -0.01f, 0f), new Vector3(0.03f, 0.06f, 0.04f), m.act1Charcoal, false, false);
            Material ledM = crimson ? m.act3CrimsonGlow : (whiteGlow ? m.pureWhiteGlow : m.act1Emerald);
            U.CreateBox($"{name}_Led", parent, pos + new Vector3(faceX * 0.016f, 0.055f, 0f), new Vector3(0.012f, 0.02f, 0.045f), ledM, false, false);
        }

        private static void SpawnProp(Transform parent, GameObject prefab, string name, Vector3 pos, Quaternion rot, float uniformScale = 1f)
        {
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            if (!Mathf.Approximately(uniformScale, 1f))
                go.transform.localScale = Vector3.one * uniformScale;
        }

        private static void AddBaseCrown(Transform parent, string prefix, float z0, float z1, float halfW, float h, Material trimMat)
        {
            // Inset ends cleanly clear of transition arches (z +- 0.12) and embed back/top/bottom 1cm into walls/slabs -> ZERO Z-fighting!
            float zStart = z0 + 0.08f;
            float zEnd = z1 - 0.08f;
            float zc = 0.5f * (zStart + zEnd);
            float len = Mathf.Max(0.2f, zEnd - zStart);
            foreach (int side in new[] { -1, 1 })
            {
                U.CreateBox($"{prefix}_Base_{side}",  parent, new Vector3(side * (halfW - 0.008f), 0.055f, zc), new Vector3(0.036f, 0.130f, len), trimMat, false, false);
                U.CreateBox($"{prefix}_Crown_{side}", parent, new Vector3(side * (halfW - 0.010f), h - 0.035f, zc), new Vector3(0.044f, 0.090f, len), trimMat, false, false);
            }
        }

        private static void AddTransitionArch(Transform parent, string name, float z, float halfW, float h, Material frameMat, Material glowMat, float outerHalfW = -1f, float outerH = -1f)
        {
            // Zero-Z-Fight Airtight Transition Arch (Patches #1 & #2):
            //   - Pillars protrude cleanly inward (outer X inside wall core, NEVER coplanar with wall inner/outer X!)
            //   - Pillars run from y=-0.01 to h-0.21 (strictly below Top beam, NEVER coplanar with Floor Y=0 or Ceiling Y=h!)
            //   - Top beam sits strictly above Pillars, +4cm prouder in Z than Pillars, spanning wider -> ZERO coplanar faces!
            //   - When adjacent floors differ in width or height, recessed step cheeks (d=0.18) & header bulkhead (d=0.16)
            //     seal the transition 100% airtight with ZERO light cracks and ZERO Z-fighting!
            float topBottom = h - 0.21f;
            float pilH = topBottom + 0.01f;
            float pilY = -0.01f + pilH * 0.5f;
            U.CreateBox($"{name}_PilL", parent, new Vector3(-halfW + 0.03f, pilY, z), new Vector3(0.22f, pilH, 0.22f), frameMat, false, true);
            U.CreateBox($"{name}_PilR", parent, new Vector3( halfW - 0.03f, pilY, z), new Vector3(0.22f, pilH, 0.22f), frameMat, false, true);
            U.CreateBox($"{name}_Top",  parent, new Vector3(0f, h - 0.10f, z), new Vector3(halfW * 2f + 0.14f, 0.22f, 0.26f), frameMat, false, true);
            if (glowMat != null)
                U.CreateBox($"{name}_Glow", parent, new Vector3(0f, topBottom - 0.015f, z), new Vector3(halfW * 2f - 0.32f, 0.024f, 0.05f), glowMat, false, false);

            float maxW = Mathf.Max(halfW, outerHalfW);
            float maxH = Mathf.Max(h, outerH);
            if (maxW > halfW + 0.02f)
            {
                // Airtight side step cheeks (strictly recessed in Z=0.18 vs Pil=0.22, spanning outside Pil outer X!)
                float xInner = halfW + 0.04f;
                float xOuter = maxW + 0.16f;
                float cw = xOuter - xInner;
                float cx = 0.5f * (xInner + xOuter);
                float ch = maxH + 0.06f;
                U.CreateBox($"{name}_StepL", parent, new Vector3(-cx, maxH * 0.5f, z), new Vector3(cw, ch, 0.18f), frameMat, true, true);
                U.CreateBox($"{name}_StepR", parent, new Vector3( cx, maxH * 0.5f, z), new Vector3(cw, ch, 0.18f), frameMat, true, true);
            }
            if (maxH > h + 0.02f)
            {
                // Airtight upper height bulkhead (strictly recessed in Z=0.16 vs Step=0.18 & Top=0.26!)
                float yBot = h - 0.02f;
                float yTop = maxH + 0.05f;
                float bh = yTop - yBot;
                U.CreateBox($"{name}_StepTop", parent, new Vector3(0f, 0.5f * (yBot + yTop), z), new Vector3(maxW * 2f + 0.30f, bh, 0.16f), frameMat, true, true);
            }
        }

        private static void AddSignPlate(Transform parent, string name, Vector3 pos, Quaternion rot, Vector2 size, Material faceMat, Material frameMat)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            g.localRotation = rot;
            U.CreateBox($"{name}_Back", g, new Vector3(0f, 0f, 0.025f), new Vector3(size.x + 0.08f, size.y + 0.08f, 0.04f), frameMat, false, false);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = $"{name}_Face";
            q.transform.SetParent(g, false);
            q.transform.localPosition = Vector3.zero;
            q.transform.localRotation = Quaternion.identity;
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = faceMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void AddHangingExitSign(Transform parent, string name, Vector3 pos, Mats m)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            U.CreateBox($"{name}_Housing", g, Vector3.zero, new Vector3(0.92f, 0.28f, 0.10f), m.act1Charcoal, false, false);
            U.CreateBox($"{name}_RodL",    g, new Vector3(-0.34f, 0.26f, 0f), new Vector3(0.03f, 0.30f, 0.03f), m.act1Steel, false, false);
            U.CreateBox($"{name}_RodR",    g, new Vector3( 0.34f, 0.26f, 0f), new Vector3(0.03f, 0.30f, 0.03f), m.act1Steel, false, false);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = $"{name}_Face";
            q.transform.SetParent(g, false);
            q.transform.localPosition = new Vector3(0f, 0f, -0.056f);
            q.transform.localScale = new Vector3(0.84f, 0.22f, 1f);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = m.realExitSign;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void AddRealFogVent(Transform parent, string name, Vector3 pos, Quaternion rot, GameObject ventGrille, Mats m, bool wideWarning)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            g.localRotation = rot;
            float w = wideWarning ? 1.56f : 1.18f;
            U.CreateBox($"{name}_WarningCollar", g, new Vector3(0f, 0f, 0.01f), new Vector3(w, 1.16f, 0.03f), m.realVentWarning, false, false);
            if (ventGrille != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(ventGrille, g);
                inst.name = $"{name}_HDGrille";
                inst.transform.localPosition = new Vector3(0f, 0f, 0.04f);
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 3.1f;
            }
            else
            {
                U.CreateBox($"{name}_Core", g, new Vector3(0f, 0f, 0.04f), new Vector3(0.92f, 0.88f, 0.05f), m.act1Charcoal, false, false);
            }
            U.CreateBox($"{name}_Strobe", g, new Vector3(0f, 0.64f, 0.04f), new Vector3(0.18f, 0.09f, 0.07f), m.act3CrimsonGlow, false, false);
        }

        private static void AddDecalQuad(Transform parent, string name, Vector3 pos, Quaternion rot, Vector2 size, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = rot;
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void BuildCleansingCutsceneFx(
            GameObject root, Transform pClean, Mats m, AudioClip shiftClip, AudioClip chimeClip)
        {
            var fxRoot = U.MakeChild(pClean, "FX_CleansingCutscene");
            Vector3 emitterTarget = new Vector3(0f, 5.60f, 241.5f);

            var matBeamCore = MakeLit("Mat_Act6_CleanBeamCore", new Color(0.92f, 0.995f, 1.0f), 0.1f, 0f,
                emit: new Color(0.85f, 0.98f, 1.0f) * 6.5f);
            var matLaser = MakeLit("Mat_Act6_CleanRelayLaser", new Color(0.75f, 0.98f, 1.0f), 0.1f, 0f,
                emit: new Color(0.55f, 0.96f, 1.0f) * 5.8f);
            var matPurgeSheath = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Act6_7/Mat_SHD04_PurgeBeam.mat")
                              ?? matLaser;

            // 1) 4 Relay Prism Laser Beams connecting each prism crystal (Y=0.72) straight into overhead Purge Emitter (Y=5.60)!
            Vector3[] prismOrigins =
            {
                new Vector3(-3.3f * 0.78f, 0.72f, 238.2f),
                new Vector3( 3.3f * 0.78f, 0.72f, 238.2f),
                new Vector3(-3.3f * 0.78f, 0.72f, 244.8f),
                new Vector3( 3.3f * 0.78f, 0.72f, 244.8f),
            };
            var lasers = new Transform[prismOrigins.Length];
            for (int i = 0; i < prismOrigins.Length; i++)
            {
                Vector3 a = prismOrigins[i];
                Vector3 b = emitterTarget;
                Vector3 delta = b - a;
                float len = delta.magnitude;

                var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cyl.name = $"Clean_RelayLaser_{i}";
                cyl.transform.SetParent(fxRoot, false);
                cyl.transform.localPosition = 0.5f * (a + b);
                cyl.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
                cyl.transform.localScale = new Vector3(0.025f, len * 0.5f, 0.025f);
                Object.DestroyImmediate(cyl.GetComponent<Collider>());
                var r = cyl.GetComponent<Renderer>();
                r.sharedMaterial = matLaser;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                cyl.SetActive(false);
                lasers[i] = cyl.transform;
            }

            // 2) Vertical Purge Beam Core + Volumetric SHD-04A Outer Sheath (both Cull Off so player standing dead-center INSIDE the beam sees roaring walls of light!)
            var core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            core.name = "Clean_PurgeBeam_Core";
            core.transform.SetParent(fxRoot, false);
            core.transform.localPosition = new Vector3(0f, 3.0f, 241.5f);
            core.transform.localScale = new Vector3(1.15f, 3.05f, 1.15f);
            Object.DestroyImmediate(core.GetComponent<Collider>());
            var coreR = core.GetComponent<Renderer>();
            coreR.sharedMaterial = matPurgeSheath;
            coreR.shadowCastingMode = ShadowCastingMode.Off;
            coreR.receiveShadows = false;
            core.SetActive(false);

            var sheath = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            sheath.name = "Clean_PurgeBeam_Sheath";
            sheath.transform.SetParent(fxRoot, false);
            sheath.transform.localPosition = new Vector3(0f, 3.0f, 241.5f);
            sheath.transform.localScale = new Vector3(1.10f, 3.05f, 1.10f);
            Object.DestroyImmediate(sheath.GetComponent<Collider>());
            var sheathR = sheath.GetComponent<Renderer>();
            sheathR.sharedMaterial = matPurgeSheath;
            sheathR.shadowCastingMode = ShadowCastingMode.Off;
            sheathR.receiveShadows = false;
            sheath.SetActive(false);

            // 3) 4 Hollow Radiant Energy Halo Rings (custom saved mesh asset so rings are open-centered around player!)
            Mesh ringMesh = BuildOrLoadHollowHaloRingMesh();
            var rings = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var rGo = new GameObject($"Clean_PurgeRing_{i}");
                rGo.transform.SetParent(fxRoot, false);
                rGo.transform.localPosition = new Vector3(0f, 0.6f + i * 1.1f, 241.5f);
                rGo.transform.localScale = new Vector3(1.4f, 0.065f, 1.4f);
                var mf = rGo.AddComponent<MeshFilter>();
                mf.sharedMesh = ringMesh;
                var mr = rGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = matPurgeSheath;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                rGo.SetActive(false);
                rings[i] = rGo.transform;
            }

            // 4) Zero-Leak Downward Cleansing Beam Spot (unscaled parent, shadows Soft, usePipelineSettings=false per Patch #1!)
            var spotGo = new GameObject("L_Clean_BeamSpot");
            spotGo.transform.SetParent(fxRoot, false);
            spotGo.transform.localPosition = new Vector3(0f, 5.55f, 241.5f);
            spotGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var spot = spotGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                spot, new Color(0.76f, 0.98f, 1.0f), 0f, 16f,
                148f, 88f,
                LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
            spot.enabled = false;

            // 5) Wire Act6CleansingCutsceneController onto Floor Root
            var cutCtrl = root.AddComponent<Act6CleansingCutsceneController>();
            var impactClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_Act4_HeavyStomp_667181.wav")
                          ?? shiftClip;
            cutCtrl.Configure(lasers, core.transform, sheath.transform, rings, spot, shiftClip, impactClip, chimeClip);
        }

        private static Mesh BuildOrLoadHollowHaloRingMesh()
        {
            const string meshPath = "Assets/_Project/Models/Act6_7/Mesh_Act6_PurgeHaloRing.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null) return existing;

            var mesh = new Mesh { name = "Mesh_Act6_PurgeHaloRing" };
            int segs = 48;
            float outerR = 1.0f;
            float innerR = 0.88f;
            float halfH = 0.5f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Build outer wall + inner wall (visible from inside & outside around player!)
            for (int side = 0; side < 2; side++)
            {
                float r = side == 0 ? outerR : innerR;
                int baseIdx = verts.Count;
                for (int i = 0; i <= segs; i++)
                {
                    float u = (float)i / segs;
                    float ang = u * Mathf.PI * 2f;
                    float cx = Mathf.Cos(ang) * r;
                    float cz = Mathf.Sin(ang) * r;
                    verts.Add(new Vector3(cx, -halfH, cz));
                    uvs.Add(new Vector2(u, 0f));
                    verts.Add(new Vector3(cx,  halfH, cz));
                    uvs.Add(new Vector2(u, 1f));
                }
                for (int i = 0; i < segs; i++)
                {
                    int i0 = baseIdx + i * 2;
                    int i1 = i0 + 1;
                    int i2 = i0 + 2;
                    int i3 = i0 + 3;
                    if (side == 0)
                    {
                        tris.Add(i0); tris.Add(i1); tris.Add(i2);
                        tris.Add(i2); tris.Add(i1); tris.Add(i3);
                    }
                    else
                    {
                        tris.Add(i0); tris.Add(i2); tris.Add(i1);
                        tris.Add(i2); tris.Add(i3); tris.Add(i1);
                    }
                }
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void AddGuardCollider(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        private static void WireIntoSequence(FloorDefinitionSO def)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var glm = Object.FindFirstObjectByType<GameLoopManager>();
            if (glm == null) return;

            var so = new SerializedObject(glm);
            var seq = so.FindProperty("floorSequence");
            int existingIdx = -1;
            for (int i = 0; i < seq.arraySize; i++)
            {
                var d = seq.GetArrayElementAtIndex(i).objectReferenceValue as FloorDefinitionSO;
                if (d != null && d.floorId == def.floorId) { existingIdx = i; break; }
            }
            if (existingIdx >= 0) seq.GetArrayElementAtIndex(existingIdx).objectReferenceValue = def;
            else
            {
                seq.arraySize++;
                seq.GetArrayElementAtIndex(seq.arraySize - 1).objectReferenceValue = def;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Completely bespoke, dramatically varied floor builders for Act 4 ("The Reveal", Floors 14–19):
    ///   - Zero reused 28x22 box shells! Every floor has its own footprint, silhouette, height, sky mood & landmarks.
    ///   - Zero floating ceiling fluorescent panels hung from empty sky! Uses real grounded Light Poles, Wall Sconces, and Truss-mounted High-Bay Pendants.
    ///   - Procedural sky gradients (Day, Golden Dawn, Storm Dusk), lit-window skyscraper facade texture, industrial steel grating, mottled moss & hazard stripes.
    ///   - Strictly obeys AGENTS.md Patches #1–#5 (TwoSided structural shadow casters, glass shadow Off, unscaled Spot parents, tight thin-wall biases, ArtPalette colors).
    /// </summary>
    public static partial class GreyboxCoreLoopBuilder
    {
        private const string Act4TexDir = "Assets/_Project/Textures/Act4";

        private enum Act4MountStyle
        {
            LightPole,      // Grounded galvanized steel stanchion mast rising from floor/deck
            WallSconce,     // Armored industrial bulkhead sconce bolted to a wall or pier
            HighBayPendant  // Real industrial high-bay fixture bolted to an overhead steel truss or coffered ceiling
        }

        // Act 4 Materials
        private static Material _matAct4Floor;
        private static Material _matAct4FloorWarm;
        private static Material _matAct4FloorDark;
        private static Material _matAct4Concrete;
        private static Material _matAct4ConcreteDark;
        private static Material _matAct4ConcreteWarm;
        private static Material _matAct4Moss;
        private static Material _matAct4MossDark;
        private static Material _matAct4Steel;
        private static Material _matAct4Grating;
        private static Material _matAct4Rust;
        private static Material _matAct4Hazard;
        private static Material _matAct4Brass;
        private static Material _matAct4Dark;
        private static Material _matAct4Helipad;
        private static Material _matAct4Water;
        private static Material _matAct4SkylineDayNear;
        private static Material _matAct4SkylineDayFar;
        private static Material _matAct4SkylineGolden;
        private static Material _matAct4SkylineDusk;
        private static Material _matAct4SkyDay;
        private static Material _matAct4SkyGolden;
        private static Material _matAct4SkyDusk;
        private static Material _matAct4Sun;
        private static Material _matAct4BeaconRed;
        private static Material _matAct4BeaconAmber;
        private static Material _matAct4DomeGlass;
        private static Material _matAct4ExitGlow;
        private static Material _matAct4FixtureHousing;
        private static Material _matAct4FixtureLens;
        private static Material _matAct4CraneYellow;
        private static Material _matAct4TarpOrange;

        private static void UseAct4Theme(float wallHeight = 7f)
        {
            _activeWallMat = _matAct4Concrete;
            _activeDoorMat = _matAct4Steel;
            _activeAccentMat = _matAct4Moss;
            _activeWallH = wallHeight;
        }

        private static Texture2D SaveAct4Texture(string fileName, Texture2D tex, bool srgb = true, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            Directory.CreateDirectory(Act4TexDir);
            string path = $"{Act4TexDir}/{fileName}";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.sRGBTexture = srgb;
                imp.wrapMode = wrap;
                imp.filterMode = FilterMode.Bilinear;
                imp.mipmapEnabled = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D GenerateSkyGradientTex(string fileName, Color top, Color mid, Color horizon, Color hazeBottom, bool stars = false)
        {
            const int w = 64, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                Color c;
                if (v < 0.28f) c = Color.Lerp(hazeBottom, horizon, v / 0.28f);
                else if (v < 0.56f) c = Color.Lerp(horizon, mid, (v - 0.28f) / 0.28f);
                else c = Color.Lerp(mid, top, (v - 0.56f) / 0.44f);
                for (int x = 0; x < w; x++)
                {
                    float n = Mathf.Clamp01(Mathf.PerlinNoise(x * 0.14f + 3.1f, y * 0.08f + 7.4f));
                    Color px = c;
                    if (v > 0.35f && v < 0.78f)
                        px = Color.Lerp(px, Color.Lerp(horizon, Color.white, 0.35f), Mathf.Pow(n, 2.2f) * 0.16f);
                    if (stars && v > 0.62f)
                    {
                        float hval = Mathf.Repeat(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f, 1f);
                        if (hval > 0.996f) px = Color.Lerp(px, new Color(0.95f, 0.97f, 1f, 1f), (v - 0.62f) * 2.2f);
                    }
                    px.a = 1f;
                    tex.SetPixel(x, y, px);
                }
            }
            tex.Apply();
            return SaveAct4Texture(fileName, tex, srgb: true, wrap: TextureWrapMode.Clamp);
        }

        private static Texture2D GenerateSkyscraperFacadeTex(string fileName, Color wallBase, Color glassDark, Color litWarm, Color litCool, float litChance, bool glassCurtain = false)
        {
            const int w = 256, h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float vy = y / (float)(h - 1);
                int row = y / (glassCurtain ? 20 : 18);
                int ry = y % (glassCurtain ? 20 : 18);
                bool isBand = (ry < (glassCurtain ? 4 : 7));
                for (int x = 0; x < w; x++)
                {
                    int col = x / (glassCurtain ? 24 : 18);
                    int rx = x % (glassCurtain ? 24 : 18);
                    bool isMullion = (rx < (glassCurtain ? 3 : 5));
                    Color c;
                    if (isBand || isMullion)
                    {
                        float shade = 0.94f + 0.10f * Mathf.Clamp01(Mathf.PerlinNoise(col * 0.25f, row * 0.15f));
                        c = wallBase * shade;
                    }
                    else if (glassCurtain)
                    {
                        float vGrad = Mathf.Lerp(0.86f, 1.16f, vy);
                        float panelJitter = 0.93f + 0.14f * Mathf.Repeat(Mathf.Sin(col * 12.9898f + row * 78.233f) * 43758.5453f, 1f);
                        c = glassDark * vGrad * panelJitter;
                        float glint = Mathf.Repeat(Mathf.Sin(col * 31.7f + row * 17.3f) * 9123.13f, 1f);
                        if (glint < litChance)
                            c = Color.Lerp(c, litCool, 0.45f);
                    }
                    else
                    {
                        float rnd = Mathf.Repeat(Mathf.Sin(col * 12.9898f + row * 78.233f + litChance * 100f) * 43758.5453f, 1f);
                        if (rnd < litChance)
                        {
                            float wRnd = Mathf.Repeat(Mathf.Sin(col * 39.1f + row * 17.7f) * 9123.13f, 1f);
                            c = wRnd > 0.32f ? litWarm : litCool;
                        }
                        else
                        {
                            c = glassDark * (0.88f + 0.20f * Mathf.Repeat(Mathf.Sin(col * 7.3f + row * 19.1f) * 512.3f, 1f));
                        }
                    }
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return SaveAct4Texture(fileName, tex, srgb: true, wrap: TextureWrapMode.Repeat);
        }

        private static Texture2D GenerateMossTex()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color cDark = ArtPalette.Hex("#26381D");
            Color cMid = ArtPalette.Hex("#4B6B36");
            Color cBright = ArtPalette.Hex("#6C8E4B");
            Color cSoil = ArtPalette.Hex("#3D372B");
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float n1 = Mathf.Clamp01(Mathf.PerlinNoise(x * 0.055f + 2f, y * 0.055f + 5f));
                float n2 = Mathf.Clamp01(Mathf.PerlinNoise(x * 0.18f + 11f, y * 0.18f + 3f));
                Color c = Color.Lerp(cDark, cMid, n1);
                if (n2 > 0.62f) c = Color.Lerp(c, cBright, (n2 - 0.62f) / 0.38f * 0.7f);
                else if (n1 < 0.25f) c = Color.Lerp(c, cSoil, (0.25f - n1) / 0.25f * 0.45f);
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return SaveAct4Texture("Act4_OvergrownMoss.png", tex);
        }

        private static Texture2D GenerateGratingTex()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color metal = ArtPalette.Hex("#58636E");
            Color metalHi = ArtPalette.Hex("#788592");
            Color hole = ArtPalette.Hex("#1A1F25");
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int gx = x % 16, gy = y % 16;
                bool rib = gx < 3 || gy < 3 || (Mathf.Abs(gx - gy) <= 1);
                bool frame = x % 64 < 4 || y % 64 < 4;
                Color c = frame ? metalHi : (rib ? metal : hole);
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return SaveAct4Texture("Act4_Grating.png", tex);
        }

        private static Texture2D GenerateHazardTex()
        {
            const int w = 256, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color yel = ArtPalette.Act4HazardYellow;
            Color blk = ArtPalette.Hex("#1D2126");
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool stripe = ((x + y) / 24) % 2 == 0;
                tex.SetPixel(x, y, stripe ? yel : blk);
            }
            tex.Apply();
            return SaveAct4Texture("Act4_HazardStrip.png", tex);
        }

        private static Texture2D GenerateHelipadTex()
        {
            const int s = 512;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color baseCol = ArtPalette.Hex("#393F46");
            Color paint = ArtPalette.Hex("#E3E7EA");
            Color amber = ArtPalette.Act4HazardYellow;
            float cx = s * 0.5f, cy = s * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float n = Mathf.Clamp01(Mathf.PerlinNoise(x * 0.04f, y * 0.04f));
                Color c = baseCol * (0.90f + 0.16f * n);
                float dx = x - cx, dy = y - cy;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 210f && r < 230f) c = amber;
                else if (r > 180f && r < 194f) c = paint;
                // Crisp painted 'H'
                bool leftBar = Mathf.Abs(dx + 62f) < 19f && Mathf.Abs(dy) < 95f;
                bool rightBar = Mathf.Abs(dx - 62f) < 19f && Mathf.Abs(dy) < 95f;
                bool midBar = Mathf.Abs(dx) < 62f && Mathf.Abs(dy) < 18f;
                if (leftBar || rightBar || midBar) c = paint;
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return SaveAct4Texture("Act4_Helipad.png", tex, srgb: true, wrap: TextureWrapMode.Clamp);
        }

        private static Material CreateOrUpdateUnlitTexMat(string path, Shader shader, Texture2D tex, Color tint, Vector2 tiling, bool emissive = false)
        {
            var mat = CreateOrUpdateCustomMat(path, shader);
            mat.SetColor("_BaseColor", tint);
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_ZWrite", 1f);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", tint);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateUnlitMat(string path, Shader shader, Color color)
        {
            var mat = CreateOrUpdateCustomMat(path, shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_ZWrite", 1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateAct4Materials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (urpUnlit == null) urpUnlit = urpLit;

            var skyDayTex = GenerateSkyGradientTex("Act4_SkyDay_Grad.png",
                ArtPalette.Hex("#3E70A6"), ArtPalette.Hex("#7EAAC9"), ArtPalette.Hex("#CFE0E8"), ArtPalette.Hex("#A2B7C4"));
            var skyGoldenTex = GenerateSkyGradientTex("Act4_SkyGolden_Grad.png",
                ArtPalette.Hex("#315482"), ArtPalette.Hex("#9EA6B2"), ArtPalette.Hex("#F7C888"), ArtPalette.Hex("#AE8868"));
            var skyDuskTex = GenerateSkyGradientTex("Act4_SkyDusk_Grad.png",
                ArtPalette.Hex("#070D1B"), ArtPalette.Hex("#162847"), ArtPalette.Hex("#5E484B"), ArtPalette.Hex("#162030"), stars: true);

            // Mirror's Edge crisp daylight glass curtain towers (near = sleek slate blue-grey, far = airy aerial haze!)
            var facadeDayNear = GenerateSkyscraperFacadeTex("Act4_Facade_DayNear.png",
                ArtPalette.Hex("#94A4B3"), ArtPalette.Hex("#587086"), ArtPalette.Hex("#D4E2ED"), ArtPalette.Hex("#B8CFE0"), 0.12f, glassCurtain: true);
            var facadeDayFar = GenerateSkyscraperFacadeTex("Act4_Facade_DayFar.png",
                ArtPalette.Hex("#B4C6D4"), ArtPalette.Hex("#8FA9BE"), ArtPalette.Hex("#DCE8F0"), ArtPalette.Hex("#C5D7E4"), 0.08f, glassCurtain: true);
            var facadeGolden = GenerateSkyscraperFacadeTex("Act4_Facade_Golden.png",
                ArtPalette.Hex("#9A8F8C"), ArtPalette.Hex("#63626C"), ArtPalette.Hex("#FFD99D"), ArtPalette.Hex("#D7DEE5"), 0.08f, glassCurtain: true);
            var facadeDusk = GenerateSkyscraperFacadeTex("Act4_Facade_Dusk.png",
                ArtPalette.Hex("#1B2433"), ArtPalette.Hex("#0E141E"), ArtPalette.Hex("#FFCE80"), ArtPalette.Hex("#9BC4F5"), 0.09f, glassCurtain: false);

            var mossTex = GenerateMossTex();
            var gratingTex = GenerateGratingTex();
            var hazardTex = GenerateHazardTex();
            var helipadTex = GenerateHelipadTex();

            _matAct4Floor = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Floor.mat", urpLit, ArtPalette.Act4ConcreteSunlit, 0.08f, 0f,
                baseMap: _tex.PbrAct1Floor.Albedo, normalMap: _tex.PbrAct1Floor.Normal, bumpScale: 0.35f, tiling: new Vector2(12f, 10f), matteDiffuse: true);
            _matAct4FloorWarm = CreateOrUpdateMat($"{MatDir}/Mat_Act4_FloorWarm.mat", urpLit, ArtPalette.Act4ConcreteWarm, 0.10f, 0f,
                baseMap: _tex.PbrAct1Floor.Albedo, normalMap: _tex.PbrAct1Floor.Normal, bumpScale: 0.28f, tiling: new Vector2(18f, 6f), matteDiffuse: true);
            // Concrete033 is already damp dark slate — keep tint bright (#C4CCD0) so shadows reveal real concrete detail instead of pure black!
            _matAct4FloorDark = CreateOrUpdateMat($"{MatDir}/Mat_Act4_FloorDark.mat", urpLit, ArtPalette.Hex("#C4CCD0"), 0.08f, 0f,
                baseMap: _tex.PbrAct2Floor.Albedo, normalMap: _tex.PbrAct2Floor.Normal, bumpScale: 0.45f, tiling: new Vector2(10f, 8f), matteDiffuse: true);

            _matAct4Concrete = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Concrete.mat", urpLit, ArtPalette.Act4ConcreteSunlit, 0.06f, 0f,
                baseMap: _tex.PbrAct2Wall.Albedo, normalMap: _tex.PbrAct2Wall.Normal, bumpScale: 0.42f, tiling: new Vector2(3.5f, 1.8f), matteDiffuse: true);
            _matAct4ConcreteDark = CreateOrUpdateMat($"{MatDir}/Mat_Act4_ConcreteDark.mat", urpLit, ArtPalette.Hex("#CED4D8"), 0.08f, 0f,
                baseMap: _tex.PbrAct2Floor.Albedo, normalMap: _tex.PbrAct2Floor.Normal, bumpScale: 0.45f, tiling: new Vector2(3f, 2f), matteDiffuse: true);
            _matAct4ConcreteWarm = CreateOrUpdateMat($"{MatDir}/Mat_Act4_ConcreteWarm.mat", urpLit, ArtPalette.Act4ConcreteWarm, 0.06f, 0f,
                baseMap: _tex.PbrAct1Wall.Albedo, normalMap: _tex.PbrAct1Wall.Normal, bumpScale: 0.25f, tiling: new Vector2(4f, 2f), matteDiffuse: true);

            _matAct4Moss = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Moss.mat", urpLit, new Color(1.08f, 1.12f, 1.0f, 1f), 0.05f, 0f,
                baseMap: mossTex, normalMap: _tex.PbrAct2Wall.Normal, bumpScale: 0.68f, tiling: new Vector2(3f, 3f), matteDiffuse: true);
            _matAct4MossDark = CreateOrUpdateMat($"{MatDir}/Mat_Act4_MossDark.mat", urpLit, new Color(0.86f, 0.94f, 0.80f, 1f), 0.05f, 0f,
                baseMap: mossTex, normalMap: _tex.PbrAct2Wall.Normal, bumpScale: 0.72f, tiling: new Vector2(4f, 4f), matteDiffuse: true);

            _matAct4Steel = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Steel.mat", urpLit, ArtPalette.MetalBrushed, 0.34f, 0.62f,
                baseMap: _tex.PbrAct1Steel.Albedo, normalMap: _tex.PbrAct1Steel.Normal, bumpScale: 0.30f, tiling: new Vector2(1.5f, 1.5f));
            _matAct4Grating = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Grating.mat", urpLit, Color.white, 0.24f, 0.55f,
                baseMap: gratingTex, normalMap: _tex.PbrAct1Steel.Normal, bumpScale: 0.45f, tiling: new Vector2(4f, 2f));
            _matAct4Rust = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Rust.mat", urpLit, ArtPalette.RustUncannyTint, 0.08f, 0.24f,
                baseMap: _tex.PbrAct2Rust.Albedo, normalMap: _tex.PbrAct2Rust.Normal, bumpScale: 0.62f, tiling: new Vector2(2.5f, 1.0f), matteDiffuse: true);
            _matAct4Hazard = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Hazard.mat", urpLit, Color.white, 0.14f, 0f,
                baseMap: hazardTex, tiling: new Vector2(6f, 1f), matteDiffuse: true);
            _matAct4Brass = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Brass.mat", urpLit, ArtPalette.Act4BrassAccent, 0.42f, 0.72f,
                baseMap: _tex.PbrAct1Steel.Albedo, normalMap: _tex.PbrAct1Steel.Normal, bumpScale: 0.20f, tiling: new Vector2(1f, 1f));
            _matAct4CraneYellow = CreateOrUpdateMat($"{MatDir}/Mat_Act4_CraneYellow.mat", urpLit, ArtPalette.Act4HazardYellow, 0.22f, 0.25f, matteDiffuse: true);
            _matAct4TarpOrange = CreateOrUpdateMat($"{MatDir}/Mat_Act4_TarpOrange.mat", urpLit, ArtPalette.Hex("#C46338"), 0.06f, 0f,
                baseMap: _tex.PbrAct2Wall.Albedo, bumpScale: 0.22f, tiling: new Vector2(2f, 2f), matteDiffuse: true);

            _matAct4Dark = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Dark.mat", urpLit, new Color(0.06f, 0.08f, 0.11f, 1f), 0.04f, 0f, matteDiffuse: true);
            _matAct4Water = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Water.mat", urpLit, ArtPalette.Hex("#356173", 0.92f), 0.85f, 0.15f);
            _matAct4Helipad = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Helipad.mat", urpLit, Color.white, 0.08f, 0f,
                baseMap: helipadTex, normalMap: _tex.PbrAct2Floor.Normal, bumpScale: 0.25f, tiling: Vector2.one, matteDiffuse: true);

            _matAct4SkylineDayNear = CreateOrUpdateUnlitTexMat($"{MatDir}/Mat_Act4_SkylineNear.mat", urpUnlit, facadeDayNear, Color.white, new Vector2(2f, 2.5f));
            _matAct4SkylineDayFar = CreateOrUpdateUnlitTexMat($"{MatDir}/Mat_Act4_SkylineFar.mat", urpUnlit, facadeDayFar, Color.white, new Vector2(2f, 3.0f));
            _matAct4SkylineGolden = CreateOrUpdateUnlitTexMat($"{MatDir}/Mat_Act4_SkylineGolden.mat", urpUnlit, facadeGolden, Color.white, new Vector2(2f, 2.5f));
            _matAct4SkylineDusk = CreateOrUpdateUnlitTexMat($"{MatDir}/Mat_Act4_SkylineDusk.mat", urpUnlit, facadeDusk, Color.white, new Vector2(2f, 2.5f));

            _matAct4SkyDay = CreateOrUpdateUnlitTexMat($"{MatDir}/Mat_Act4_Sky.mat", urpUnlit, skyDayTex, Color.white, Vector2.one);
            _matAct4SkyGolden = CreateOrUpdateUnlitTexMat($"{MatDir}/Mat_Act4_SkyGolden.mat", urpUnlit, skyGoldenTex, Color.white, Vector2.one);
            _matAct4SkyDusk = CreateOrUpdateUnlitTexMat($"{MatDir}/Mat_Act4_SkyDusk.mat", urpUnlit, skyDuskTex, Color.white, Vector2.one);

            _matAct4Sun = CreateOrUpdateUnlitMat($"{MatDir}/Mat_Act4_Sun.mat", urpUnlit, ArtPalette.Hex("#FFF4D6"));
            _matAct4BeaconRed = CreateOrUpdateUnlitMat($"{MatDir}/Mat_Act4_BeaconRed.mat", urpUnlit, ArtPalette.SignalDanger * 1.4f);
            _matAct4BeaconAmber = CreateOrUpdateUnlitMat($"{MatDir}/Mat_Act4_BeaconAmber.mat", urpUnlit, ArtPalette.ElevatorButtonAmber * 1.25f);
            _matAct4FixtureHousing = CreateOrUpdateMat($"{MatDir}/Mat_Act4_FixtureHousing.mat", urpLit, ArtPalette.Hex("#363E47"), 0.25f, 0.55f);
            _matAct4FixtureLens = CreateOrUpdateMat($"{MatDir}/Mat_Act4_FixtureLens.mat", urpLit, ArtPalette.Act4LightDaylight, 0.1f, 0f, enableEmission: true, matteDiffuse: true);
            _matAct4FixtureLens.SetColor("_EmissionColor", ArtPalette.Act4LightDaylight * 1.55f);
            EditorUtility.SetDirty(_matAct4FixtureLens);

            // Crystal-clear lighting-accurate glass (Patch #5: zero emission, ultra-clean alpha so stacked rotunda bays stay transparent!)
            _matAct4DomeGlass = CreateOrUpdateMat($"{MatDir}/Mat_Act4_DomeGlass.mat", urpLit, ArtPalette.Hex("#B8DCF0", 0.038f), 0.12f, 0.0f,
                transparent: true, enableEmission: false, matteDiffuse: true);
            _matAct4DomeGlass.SetFloat("_Cull", 0f);
            _matAct4DomeGlass.DisableKeyword("_EMISSION");
            _matAct4DomeGlass.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(_matAct4DomeGlass);

            _matAct4ExitGlow = CreateOrUpdateMat($"{MatDir}/Mat_Act4_ExitGlow.mat", urpLit, ArtPalette.Act4ExitGlow, 0.12f, 0f,
                enableEmission: true, matteDiffuse: true);
            _matAct4ExitGlow.SetColor("_EmissionColor", ArtPalette.Act4ExitGlow * 1.25f);
            EditorUtility.SetDirty(_matAct4ExitGlow);
        }

        // =========================================================================
        // SHARED CONTEXT & PHYSICAL ENVIRONMENT HELPERS
        // =========================================================================
        private sealed class FloorBuildCtx
        {
            public GameObject root;
            public Transform env, doors, zones, switches, vents, signs, props;
            public Transform spawn;
            public readonly List<DoorController> allDoors = new List<DoorController>();
            public readonly List<LightSwitch> allSwitches = new List<LightSwitch>();
            public readonly List<FogVent> allVents = new List<FogVent>();
            public readonly List<ExitSignController> allExitSigns = new List<ExitSignController>();
            public readonly List<Light> allMoonLights = new List<Light>();

            public GameObject Finish(string prefabPath)
            {
                var fir = root.AddComponent<FloorInstanceRoot>();
                fir.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights, spawn);
                return SaveAndDestroyPrefab(root, prefabPath);
            }
        }

        private static FloorBuildCtx CreateFloorCtx(string rootName)
        {
            var ctx = new FloorBuildCtx { root = new GameObject(rootName) };
            Transform Make(string n)
            {
                var g = new GameObject(n);
                g.transform.SetParent(ctx.root.transform, false);
                return g.transform;
            }
            ctx.env = Make("Environment");
            ctx.doors = Make("Doors");
            ctx.zones = Make("LightZones");
            ctx.switches = Make("LightSwitches");
            ctx.vents = Make("FogVents");
            ctx.signs = Make("ExitSigns");
            ctx.props = Make("Props");
            return ctx;
        }

        private static void AddAct4SkyDomeAndCity(Transform env, string skyMood, Vector3 center, float innerR, float outerR, int seed)
        {
            Material skyMat = skyMood == "dusk" ? _matAct4SkyDusk : (skyMood == "golden" ? _matAct4SkyGolden : _matAct4SkyDay);
            Material nearMat = skyMood == "dusk" ? _matAct4SkylineDusk : (skyMood == "golden" ? _matAct4SkylineGolden : _matAct4SkylineDayNear);
            Material farMat = skyMood == "dusk" ? _matAct4SkylineDusk : (skyMood == "golden" ? _matAct4SkylineGolden : _matAct4SkylineDayFar);

            // Open-top inward-facing Sky Hemisphere dome (persisted as real Asset so Prefabs never lose sharedMesh!)
            float domeR = outerR + 40f;
            var dome = new GameObject("Deco_SkyDome");
            dome.transform.SetParent(env, false);
            dome.transform.position = center + new Vector3(0f, -22f, 0f);
            dome.transform.localScale = Vector3.one * domeR;
            var dmf = dome.AddComponent<MeshFilter>();
            dmf.sharedMesh = GetOrCreateSkyDomeMeshAsset(32, 14);
            var dr = dome.AddComponent<MeshRenderer>();
            dr.sharedMaterial = skyMat;
            dr.shadowCastingMode = ShadowCastingMode.Off;
            dr.receiveShadows = false;

            // Sun / Horizon disc for Day & Golden skies
            if (skyMood != "dusk")
            {
                var sun = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sun.name = "Deco_SunDisc";
                sun.transform.SetParent(env, false);
                sun.transform.position = center + (skyMood == "golden" ? new Vector3(domeR * 0.78f, 18f, 2f) : new Vector3(domeR * 0.62f, 44f, 16f));
                sun.transform.localScale = Vector3.one * (skyMood == "golden" ? 13f : 9.5f);
                var sr = sun.GetComponent<Renderer>();
                sr.sharedMaterial = _matAct4Sun;
                sr.shadowCastingMode = ShadowCastingMode.Off;
                Object.DestroyImmediate(sun.GetComponent<Collider>());
            }

            // Two dramatic concentric rings of textured, multi-tier skyscrapers + rooftop spires & blinking beacons!
            bool isDusk = skyMood == "dusk";
            var rng = new System.Random(seed);
            int nearCount = 15;
            for (int i = 0; i < nearCount; i++)
            {
                float a = (i / (float)nearCount) * Mathf.PI * 2f + (float)(rng.NextDouble() - 0.5) * 0.16f;
                float r = innerR + (float)rng.NextDouble() * 14f;
                float tx = center.x + Mathf.Cos(a) * r;
                float tz = center.z + Mathf.Sin(a) * r;
                // Don't block West elevator side directly within 12m of X=-14
                if (tx < -10f && tx > -28f && Mathf.Abs(tz + 5f) < 10f) continue;

                float w = 7f + (float)rng.NextDouble() * 8f;
                float d = 7f + (float)rng.NextDouble() * 8f;
                float h = isDusk ? (26f + (float)rng.NextDouble() * 24f) : (36f + (float)rng.NextDouble() * 44f);
                float baseY = isDusk ? -30f : -28f;
                var tower = CreateBox($"Deco_CityNear_{i:00}", env, new Vector3(tx, baseY + h * 0.5f, tz), new Vector3(w, h, d), nearMat, collider: false, castShadows: false);
                tower.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 35f, 0f);

                // Stepped setback crown for real architectural silhouette
                if (rng.NextDouble() > 0.35)
                {
                    float ch = isDusk ? (4f + (float)rng.NextDouble() * 7f) : (6f + (float)rng.NextDouble() * 10f);
                    var crown = CreateBox($"Deco_CityCrown_{i:00}", env, new Vector3(tx, baseY + h + ch * 0.5f, tz), new Vector3(w * 0.62f, ch, d * 0.62f), nearMat, collider: false, castShadows: false);
                    crown.transform.rotation = tower.transform.rotation;
                    if (rng.NextDouble() > 0.45)
                    {
                        float sh = 5f + (float)rng.NextDouble() * 9f;
                        CreateBox($"Deco_CitySpire_{i:00}", env, new Vector3(tx, baseY + h + ch + sh * 0.5f, tz), new Vector3(0.28f, sh, 0.28f), _matAct4Steel, collider: false, castShadows: false);
                        CreateBox($"Deco_CityBeacon_{i:00}", env, new Vector3(tx, baseY + h + ch + sh + 0.3f, tz), new Vector3(0.65f, 0.65f, 0.65f), _matAct4BeaconRed, collider: false, castShadows: false);
                    }
                }
            }

            int farCount = 20;
            for (int i = 0; i < farCount; i++)
            {
                float a = (i / (float)farCount) * Mathf.PI * 2f + 0.14f + (float)(rng.NextDouble() - 0.5) * 0.12f;
                float r = outerR + (float)rng.NextDouble() * 18f;
                float tx = center.x + Mathf.Cos(a) * r;
                float tz = center.z + Mathf.Sin(a) * r;
                float w = 9f + (float)rng.NextDouble() * 12f;
                float d = 9f + (float)rng.NextDouble() * 12f;
                float h = isDusk ? (36f + (float)rng.NextDouble() * 28f) : (52f + (float)rng.NextDouble() * 58f);
                float baseY = isDusk ? -36f : -36f;
                var tower = CreateBox($"Deco_CityFar_{i:00}", env, new Vector3(tx, baseY + h * 0.5f, tz), new Vector3(w, h, d), farMat, collider: false, castShadows: false);
                tower.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 45f, 0f);
                if (i % 3 == 0 && isDusk)
                {
                    CreateBox($"Deco_CityFarBeacon_{i:00}", env, new Vector3(tx, baseY + h + 0.6f, tz), new Vector3(0.9f, 0.9f, 0.9f), _matAct4BeaconRed, collider: false, castShadows: false);
                }
            }
        }

        private static Mesh GetOrCreateSkyDomeMeshAsset(int lonSegs, int latSegs)
        {
            const string meshDir = "Assets/_Project/Meshes";
            const string meshPath = meshDir + "/Act4_SkyDomeMesh.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null) return existing;

            Directory.CreateDirectory(meshDir);
            var mesh = new Mesh { name = "Act4_SkyDomeMesh" };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int y = 0; y <= latSegs; y++)
            {
                float v = y / (float)latSegs;
                float phi = Mathf.Lerp(-0.22f * Mathf.PI, 0.5f * Mathf.PI, v);
                float cosP = Mathf.Cos(phi);
                float sinP = Mathf.Sin(phi);
                for (int x = 0; x <= lonSegs; x++)
                {
                    float u = x / (float)lonSegs;
                    float theta = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(theta) * cosP, sinP * 0.85f, Mathf.Sin(theta) * cosP));
                    uvs.Add(new Vector2(u, v));
                }
            }
            int stride = lonSegs + 1;
            for (int y = 0; y < latSegs; y++)
            for (int x = 0; x < lonSegs; x++)
            {
                int a = y * stride + x;
                int b = a + 1;
                int c = a + stride;
                int d = c + 1;
                // Inward-facing winding
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            AssetDatabase.SaveAssets();
            return mesh;
        }

        private static LightSwitch BuildAct4ZoneAndSwitch(
            string zoneName,
            Transform zonesParent,
            Transform switchesParent,
            Vector3[] lightPositions,
            Act4MountStyle mountStyle,
            float baseFloorY,
            Vector3 switchWorldPos,
            Quaternion switchRot,
            Color lightColor,
            float intensity,
            float range,
            float spotAngle = 118f,
            float fixtureAttachY = 0f,
            Vector3? wallMountNormal = null)
        {
            var zoneGo = new GameObject($"Zone_{zoneName}");
            zoneGo.transform.SetParent(zonesParent, false);
            var lights = new List<Light>();
            var fixtures = new List<Renderer>();

            for (int i = 0; i < lightPositions.Length; i++)
            {
                Vector3 lp = lightPositions[i];
                GameObject lensGo = null;
                Vector3 lightOrigin = lp + Vector3.down * 0.14f;
                Quaternion lightRot = Quaternion.Euler(90f, 0f, 0f);

                if (mountStyle == Act4MountStyle.LightPole)
                {
                    // Grounded galvanized steel stanchion pole rising from floor/deck!
                    float poleH = Mathf.Max(1.0f, lp.y - baseFloorY);
                    CreateBox($"PoleBase_{i + 1}", zoneGo.transform, new Vector3(lp.x, baseFloorY + 0.12f, lp.z), new Vector3(0.46f, 0.24f, 0.46f), _matAct4ConcreteDark, collider: true);
                    CreateBox($"PoleMast_{i + 1}", zoneGo.transform, new Vector3(lp.x, baseFloorY + poleH * 0.5f, lp.z), new Vector3(0.11f, poleH, 0.11f), _matAct4Steel, collider: false, castShadows: true);
                    CreateBox($"PoleArm_{i + 1}", zoneGo.transform, new Vector3(lp.x, lp.y + 0.08f, lp.z), new Vector3(0.86f, 0.10f, 0.20f), _matAct4FixtureHousing, collider: false);
                    CreateBox($"PoleHood_{i + 1}", zoneGo.transform, new Vector3(lp.x, lp.y + 0.02f, lp.z), new Vector3(0.82f, 0.07f, 0.46f), _matAct4FixtureHousing, collider: false);
                    lensGo = CreateBox($"Fixture_{i + 1}", zoneGo.transform, new Vector3(lp.x, lp.y - 0.03f, lp.z), new Vector3(0.72f, 0.04f, 0.36f), _matAct4FixtureLens, collider: false);
                }
                else if (mountStyle == Act4MountStyle.WallSconce)
                {
                    Vector3 nrm = (wallMountNormal ?? Vector3.right).normalized;
                    Quaternion faceRot = Quaternion.LookRotation(nrm, Vector3.up);
                    var sconce = new GameObject($"SconceMount_{i + 1}");
                    sconce.transform.SetParent(zoneGo.transform, false);
                    sconce.transform.position = lp;
                    sconce.transform.rotation = faceRot;
                    CreateBox("Backplate", sconce.transform, new Vector3(0f, 0f, 0.04f), new Vector3(0.56f, 0.24f, 0.08f), _matAct4FixtureHousing, collider: false);
                    CreateBox("Cage", sconce.transform, new Vector3(0f, 0.08f, 0.14f), new Vector3(0.58f, 0.06f, 0.22f), _matAct4FixtureHousing, collider: false);
                    lensGo = CreateBox($"Fixture_{i + 1}", sconce.transform, new Vector3(0f, 0.0f, 0.13f), new Vector3(0.46f, 0.14f, 0.12f), _matAct4FixtureLens, collider: false);
                    lightOrigin = lp + nrm * 0.24f + Vector3.down * 0.06f;
                    lightRot = Quaternion.LookRotation((nrm * 0.65f + Vector3.down * 0.76f).normalized);
                }
                else // HighBayPendant — physically suspended from real indoor truss/ceiling attachY
                {
                    if (fixtureAttachY > lp.y + 0.12f)
                    {
                        float rodLen = fixtureAttachY - lp.y;
                        CreateBox($"PendantRod_{i + 1}", zoneGo.transform, new Vector3(lp.x, lp.y + rodLen * 0.5f, lp.z), new Vector3(0.06f, rodLen, 0.06f), _matAct4Steel, collider: false, castShadows: true);
                    }
                    CreateBox($"HighBayHood_{i + 1}", zoneGo.transform, lp + new Vector3(0f, 0.10f, 0f), new Vector3(1.15f, 0.18f, 0.90f), _matAct4FixtureHousing, collider: false);
                    lensGo = CreateBox($"Fixture_{i + 1}", zoneGo.transform, lp + new Vector3(0f, -0.02f, 0f), new Vector3(0.95f, 0.05f, 0.70f), _matAct4FixtureLens, collider: false);
                }

                if (lensGo != null) fixtures.Add(lensGo.GetComponent<Renderer>());

                var lGo = new GameObject($"Light_{i + 1}");
                lGo.transform.SetParent(zoneGo.transform, false); // Unscaled (1,1,1) parent!
                lGo.transform.localPosition = lightOrigin;
                lGo.transform.localRotation = lightRot;
                var l = lGo.AddComponent<Light>();
                LightingStandards.ApplyZeroLeakSpot(
                    l, lightColor, intensity, range, spotAngle, spotAngle * 0.55f,
                    LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
                lights.Add(l);
            }

            var zone = zoneGo.AddComponent<LightZone>();
            zone.Configure(zoneName, lights, fixtures);

            var swGo = new GameObject($"Switch_{zoneName}");
            swGo.transform.SetParent(switchesParent, false);
            swGo.transform.position = switchWorldPos;
            swGo.transform.rotation = switchRot;
            var (leverPivot, lensRend, pilotLedRend) = BuildIndustrialSwitchVisual(swGo.transform);

            var indLightGo = new GameObject("IndicatorGlow");
            indLightGo.transform.SetParent(swGo.transform, false);
            indLightGo.transform.localPosition = new Vector3(0f, 0.04f, 0.11f);
            indLightGo.transform.localRotation = Quaternion.Euler(10f, 0f, 0f); // Faces away from mounting wall (+Z)
            var indLight = indLightGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                indLight,
                ArtPalette.SwitchLedGreen,
                1.05f,
                1.55f,
                LightingStandards.SwitchIndicatorSpotAngle,
                LightingStandards.SwitchIndicatorInnerSpotAngle,
                LightShadows.Hard,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow,
                LightingStandards.IndicatorShadowBias,
                LightingStandards.IndicatorShadowNormalBias);

            var col = swGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0f, 0.01f);
            col.size = new Vector3(0.42f, 0.56f, 0.28f);

            var sw = swGo.AddComponent<LightSwitch>();
            sw.Configure(zone, leverPivot, lensRend, indLight, _switchAssets.toggleClip, pilotLedRend);
            return sw;
        }

        private static void BuildAct4Beam(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material mat, bool collider = false, bool castShadows = true)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.05f) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = (a + b) * 0.5f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            go.transform.localScale = new Vector3(thickness, len, thickness);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        private static void BuildAct4Cylinder(string name, Transform parent, Vector3 pos, float radius, float height, Quaternion rot, Material mat, bool collider = true, bool castShadows = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            var oldCap = go.GetComponent<Collider>();
            if (oldCap != null) Object.DestroyImmediate(oldCap);
            if (collider)
            {
                // Replace broken flattened CapsuleCollider with crisp flat convex MeshCollider!
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                mc.convex = true;
            }
        }

        private static void BuildAct4Rail(Transform parent, string name, Vector3 a, Vector3 b, float baseY, bool collider = true)
        {
            // Slim realistic yellow toe-board + steel top & mid pipe handrails + vertical stanchion posts!
            Vector3 delta = b - a;
            float len = new Vector3(delta.x, 0f, delta.z).magnitude;
            if (len < 0.25f) return;
            Vector3 dir = delta.normalized;
            Vector3 mid = (a + b) * 0.5f;
            Quaternion yaw = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z), Vector3.up);

            // Thin safety yellow toe-board
            var toe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            toe.name = name + "_Toe";
            toe.transform.SetParent(parent, false);
            toe.transform.position = new Vector3(mid.x, baseY + 0.08f, mid.z);
            toe.transform.rotation = yaw;
            toe.transform.localScale = new Vector3(0.06f, 0.16f, len);
            toe.GetComponent<Renderer>().sharedMaterial = _matAct4Hazard;
            toe.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            Object.DestroyImmediate(toe.GetComponent<Collider>());

            BuildAct4Beam(name + "_Top", parent, new Vector3(a.x, baseY + 1.05f, a.z), new Vector3(b.x, baseY + 1.05f, b.z), 0.055f, _matAct4Steel, false, true);
            BuildAct4Beam(name + "_Mid", parent, new Vector3(a.x, baseY + 0.55f, a.z), new Vector3(b.x, baseY + 0.55f, b.z), 0.045f, _matAct4Steel, false, false);

            int posts = Mathf.Max(2, Mathf.CeilToInt(len / 2.8f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float t = i / (float)(posts - 1);
                Vector3 pp = Vector3.Lerp(a, b, t);
                CreateBox($"{name}_Post_{i}", parent, new Vector3(pp.x, baseY + 0.55f, pp.z), new Vector3(0.07f, 1.10f, 0.07f), _matAct4Steel, collider: false, castShadows: true);
            }

            if (collider)
            {
                var wallCol = new GameObject(name + "_Guard");
                wallCol.transform.SetParent(parent, false);
                wallCol.transform.position = new Vector3(mid.x, baseY + 0.7f, mid.z);
                wallCol.transform.rotation = yaw;
                var bc = wallCol.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.18f, 1.5f, len + 0.1f);
            }
        }

        private static void BuildAct4Ramp(Transform parent, string name, Vector3 start, Vector3 end, float width, Material mat)
        {
            Vector3 delta = end - start;
            Vector3 horiz = new Vector3(delta.x, 0f, delta.z);
            float run = Mathf.Max(0.01f, horiz.magnitude);
            float rise = delta.y;
            float len = delta.magnitude;
            float yaw = Mathf.Atan2(horiz.x, horiz.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(rise, run) * Mathf.Rad2Deg;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = (start + end) * 0.5f + Vector3.down * 0.09f;
            go.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            go.transform.localScale = new Vector3(width, 0.18f, len + 0.16f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.TwoSided;

            // Slim steel pipe handrails + thin toe strips (NOT 0.78m thick slabs!)
            Vector3 side = Vector3.Cross(Vector3.up, horiz.normalized) * (width * 0.5f - 0.05f);
            BuildAct4Beam(name + "_RailL_Top", parent, start + side + Vector3.up * 0.96f, end + side + Vector3.up * 0.96f, 0.05f, _matAct4Steel);
            BuildAct4Beam(name + "_RailR_Top", parent, start - side + Vector3.up * 0.96f, end - side + Vector3.up * 0.96f, 0.05f, _matAct4Steel);
            BuildAct4Beam(name + "_RailL_Mid", parent, start + side + Vector3.up * 0.48f, end + side + Vector3.up * 0.48f, 0.038f, _matAct4Hazard);
            BuildAct4Beam(name + "_RailR_Mid", parent, start - side + Vector3.up * 0.48f, end - side + Vector3.up * 0.48f, 0.038f, _matAct4Hazard);
            for (int i = 0; i <= 3; i++)
            {
                Vector3 pt = Vector3.Lerp(start, end, i / 3f);
                CreateBox($"{name}_PostL_{i}", parent, pt + side + Vector3.up * 0.48f, new Vector3(0.06f, 0.96f, 0.06f), _matAct4Steel, collider: false, castShadows: false);
                CreateBox($"{name}_PostR_{i}", parent, pt - side + Vector3.up * 0.48f, new Vector3(0.06f, 0.96f, 0.06f), _matAct4Steel, collider: false, castShadows: false);
            }
        }

        private static void BuildAct4MossColumn(Transform parent, string name, Vector3 basePos, float height, float width = 1.6f, bool mossy = true)
        {
            CreateBox(name, parent, basePos + new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, width), _matAct4Concrete);
            CreateBox(name + "_Plinth", parent, basePos + new Vector3(0f, 0.25f, 0f), new Vector3(width + 0.34f, 0.50f, width + 0.34f), _matAct4ConcreteDark);
            CreateBox(name + "_Cap", parent, basePos + new Vector3(0f, height - 0.16f, 0f), new Vector3(width + 0.24f, 0.32f, width + 0.24f), _matAct4ConcreteDark, collider: false);
            if (!mossy) return;
            // Organic stepped moss clumps & hanging vine strips (textured with mottled Act4_OvergrownMoss!)
            CreateBox(name + "_MossBase", parent, basePos + new Vector3(width * 0.24f, 0.62f, -width * 0.48f), new Vector3(width * 0.56f, 0.85f, 0.16f), _matAct4Moss, collider: false, castShadows: false);
            float[] vxOff = { -0.35f, 0.12f, 0.38f };
            float[] vLen = { 3.2f, 4.6f, 2.3f };
            for (int i = 0; i < vxOff.Length; i++)
            {
                CreateBox($"{name}_Vine_{i}", parent, new Vector3(basePos.x + vxOff[i] * width, height - 0.2f - vLen[i] * 0.5f, basePos.z - width * 0.52f),
                    new Vector3(0.24f, vLen[i], 0.06f), i % 2 == 0 ? _matAct4Moss : _matAct4MossDark, collider: false, castShadows: false);
                CreateBox($"{name}_VineSide_{i}", parent, new Vector3(basePos.x - width * 0.52f, height - 0.3f - (vLen[i] * 0.7f) * 0.5f, basePos.z + vxOff[i] * width),
                    new Vector3(0.06f, vLen[i] * 0.7f, 0.22f), _matAct4MossDark, collider: false, castShadows: false);
            }
        }

        private static void BuildAct4SwitchPost(Transform parent, string name, Vector3 basePos, float height = 1.95f, Quaternion? rot = null)
        {
            var postRoot = new GameObject(name + "_Root");
            postRoot.transform.SetParent(parent, false);
            postRoot.transform.position = basePos;
            postRoot.transform.rotation = rot ?? Quaternion.identity;
            if (rot.HasValue)
            {
                // Oriented mode: wide face faces local +Z / -Z so switches sit 100% flush at local z=+0.15m!
                CreateBox(name, postRoot.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.56f, height, 0.26f), _matAct4Steel);
                CreateBox(name + "_Base", postRoot.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.72f, 0.16f, 0.42f), _matAct4ConcreteDark, collider: false);
            }
            else
            {
                CreateBox(name, postRoot.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.26f, height, 0.56f), _matAct4Steel);
                CreateBox(name + "_Base", postRoot.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.42f, 0.16f, 0.72f), _matAct4ConcreteDark, collider: false);
            }
        }

        private static void CreateAct4DayShaft(Transform parent, string name, Vector3 from, Vector3 to, Color col, float intensity, float range, float spotAngle)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = from;
            go.transform.rotation = Quaternion.LookRotation((to - from).normalized);
            var l = go.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                l, col, intensity, range, spotAngle, spotAngle * 0.55f,
                LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);
        }

        // =========================================================================
        // FLOOR 14 (Act 4 Opener — Option A): THE GREAT REVEAL (40m x 32m, 6 sw)
        // Low cracked 3.2m dark office vestibule bursts straight out into a massive
        // roofless overgrown canyon atrium, sunken reflecting garden & ruined mezzanine!
        // =========================================================================
        private static GameObject BuildAndSaveFloor14Prefab()
        {
            UseAct4Theme(9.0f);
            var ctx = CreateFloorCtx("Floor_14_Layout");
            var env = ctx.env;

            // Huge 40.12m x 32m slab (X = -14.12..+26, Z = -14..+18)
            CreateBox("FloorSlab", env, new Vector3(5.94f, -0.1f, 2f), new Vector3(40.12f, 0.2f, 32f), _matAct4Floor);

            // West elevator anchor wall (Z = -14..+18)
            BuildWestElevatorAnchorWall(env, -14f, 18f, 9.0f, false);

            // Collapsed 3.2m office vestibule shell wrapping spawn (-14..-6, -12..-1) so stepping out is a TRUE Portal-2 reveal!
            CreateBox("CeilingSlab_Vestibule", env, new Vector3(-10.12f, 3.3f, -6.5f), new Vector3(8.12f, 0.2f, 11.2f), _matAct4ConcreteDark);
            CreateWallSegment("Wall_Vestibule_S", env, -14.12f, -6f, -12f, true, wallOverride: _matAct4Concrete);
            CreateWallSegment("Wall_Vestibule_N", env, -14.12f, -6f, -1f, true, wallOverride: _matAct4Concrete);
            // Jagged ruined East opening out into the colossal overgrown sky atrium
            CreateBox("Wall_Vestibule_EJambS", env, new Vector3(-6f, 1.6f, -10.8f), new Vector3(WallT, 3.2f, 2.4f), _matAct4Concrete);
            CreateBox("Wall_Vestibule_EJambN", env, new Vector3(-6f, 1.6f, -2.5f), new Vector3(WallT, 3.2f, 3.0f), _matAct4Concrete);
            CreateBox("Header_Vestibule_Arch", env, new Vector3(-6f, 2.95f, -6.8f), new Vector3(WallT - 0.004f, 0.55f, 5.8f), _matAct4ConcreteDark);
            // Rubble fallen right past the broken doorway
            CreateBox("Deco_BrokenDoorChunk_1", ctx.props, new Vector3(-5.0f, 0.22f, -4.6f), new Vector3(1.1f, 0.44f, 0.9f), _matAct4ConcreteDark);
            CreateBox("Deco_BrokenDoorChunk_2", ctx.props, new Vector3(-4.2f, 0.16f, -9.2f), new Vector3(0.9f, 0.32f, 1.3f), _matAct4Concrete);

            // Outer terraced canyon walls (high West/North ruins, low East overlook revealing massive skyline!)
            CreateWallSegment("Wall_South_Canyon", env, -14.125f, 26.125f, -14f, true, wallOverride: _matAct4Concrete);
            CreateWallSegment("Wall_North_Canyon", env, -14.125f, 26.125f, 18f, true, wallOverride: _matAct4Concrete);
            CreateBox("Wall_East_Overlook", env, new Vector3(26f, 0.72f, 2f), new Vector3(WallT, 1.44f, 32f), _matAct4ConcreteDark);
            BuildAct4Rail(env, "Rail_East_Overlook", new Vector3(25.9f, 0f, -13.6f), new Vector3(25.9f, 0f, 17.6f), 1.44f, collider: true);

            // Ruined upper office mezzanine shell wrapping the North & South perimeter (Y = 5.6m) reminding player the office sits inside a giant ruin!
            CreateBox("Deco_Mezz_N", env, new Vector3(4f, 5.6f, 15.6f), new Vector3(26f, 0.35f, 4.6f), _matAct4ConcreteDark, collider: false, castShadows: true);
            CreateBox("Deco_Mezz_S", env, new Vector3(4f, 5.6f, -11.6f), new Vector3(26f, 0.35f, 4.6f), _matAct4ConcreteDark, collider: false, castShadows: true);
            BuildAct4MossColumn(env, "Col_Atrium_NW", new Vector3(-2f, 0f, 11.2f), 9.0f, 1.7f, mossy: true);
            BuildAct4MossColumn(env, "Col_Atrium_NE", new Vector3(13f, 0f, 11.2f), 9.0f, 1.7f, mossy: true);
            BuildAct4MossColumn(env, "Col_Atrium_SW", new Vector3(-2f, 0f, -7.8f), 9.0f, 1.7f, mossy: true);
            BuildAct4MossColumn(env, "Col_Atrium_SE", new Vector3(13f, 0f, -7.8f), 9.0f, 1.7f, mossy: true);
            // Massive fallen structural concrete girder leaning across the ruin
            BuildAct4Beam("Deco_FallenGirder", env, new Vector3(18.5f, 0.25f, 13.5f), new Vector3(13.2f, 5.4f, 11.2f), 0.72f, _matAct4ConcreteDark, collider: true, castShadows: true);

            // Sunken-feel central mossy reflecting garden court (stepped curb + dark water sheet + lush moss beds + dead tree!)
            CreateBox("Court_Curb_N", env, new Vector3(7f, 0.20f, 6.2f), new Vector3(10.6f, 0.40f, 0.45f), _matAct4ConcreteWarm);
            CreateBox("Court_Curb_S", env, new Vector3(7f, 0.20f, -2.6f), new Vector3(10.6f, 0.40f, 0.45f), _matAct4ConcreteWarm);
            CreateBox("Court_Curb_W", env, new Vector3(1.9f, 0.20f, 1.8f), new Vector3(0.45f, 0.40f, 8.4f), _matAct4ConcreteWarm);
            CreateBox("Court_Curb_E", env, new Vector3(12.1f, 0.20f, 1.8f), new Vector3(0.45f, 0.40f, 8.4f), _matAct4ConcreteWarm);
            CreateBox("Court_Pool", env, new Vector3(7f, 0.04f, 1.8f), new Vector3(9.8f, 0.06f, 8.2f), _matAct4Water, collider: false, castShadows: false);
            CreateBox("Court_WalkBridge", env, new Vector3(7f, 0.24f, 1.8f), new Vector3(10.4f, 0.14f, 2.2f), _matAct4ConcreteWarm);
            CreateBox("Court_MossBed_N", ctx.props, new Vector3(5.6f, 0.09f, 4.4f), new Vector3(4.6f, 0.08f, 2.4f), _matAct4Moss, collider: false, castShadows: false);
            CreateBox("Court_MossBed_S", ctx.props, new Vector3(8.5f, 0.09f, -0.8f), new Vector3(4.2f, 0.08f, 2.2f), _matAct4MossDark, collider: false, castShadows: false);
            CreateBox("Moss_Floor_1", ctx.props, new Vector3(17.5f, 0.015f, -4.2f), new Vector3(6.4f, 0.02f, 4.5f), _matAct4Moss, collider: false, castShadows: false);
            CreateBox("Moss_Floor_2", ctx.props, new Vector3(3.5f, 0.015f, 12.2f), new Vector3(7.2f, 0.02f, 3.8f), _matAct4MossDark, collider: false, castShadows: false);
            CreateBox("Moss_Floor_3", ctx.props, new Vector3(20.5f, 0.015f, 9.2f), new Vector3(5.8f, 0.02f, 6.0f), _matAct4Moss, collider: false, castShadows: false);

            // Ruined old corporate desks spilled out from the office vestibule (uses real 3D prop prefabs!)
            SpawnWorkstation("F14_RuinedDesk_1", ctx.props, new Vector3(-2.4f, 0f, 3.6f), 112f, withChair: true, includeTower: false);
            SpawnWorkstation("F14_RuinedDesk_2", ctx.props, new Vector3(19.6f, 0f, 1.8f), -75f, withChair: true, includeTower: true);
            SpawnMannequin("F14_Mannequin_Overlook", ctx.props, new Vector3(24.0f, 0f, 2.0f), -90f, 0);

            // Dramatic Pale Daylight Sky Dome & Multi-Ring Textured City Skyline!
            AddAct4SkyDomeAndCity(env, "day", new Vector3(8f, 0f, 2f), innerR: 42f, outerR: 66f, seed: 1414);

            // Spawn inside dark vestibule looking straight East-NE into the sunlit overgrown atrium!
            var spawnGo = new GameObject("SpawnPoint_Floor14").transform;
            spawnGo.SetParent(ctx.root.transform, false);
            spawnGo.localPosition = new Vector3(-10.8f, 0.05f, -7.8f);
            spawnGo.localRotation = Quaternion.Euler(0f, 68f, 0f);
            ctx.spawn = spawnGo;

            // Grounded post behind Garden Bridge switch (fixes floating switch!)
            BuildAct4SwitchPost(ctx.props, "Post_GardenBridge", new Vector3(1.86f, 0f, 1.8f));

            // 6 Grounded Zoned Lights (ZERO floating ceiling panels in open sky!)
            Color warm = ArtPalette.Act4LightDaylight;
            Color cool = ArtPalette.Act4LightColdSky;
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Vestibule Entry", ctx.zones, ctx.switches,
                new[] { new Vector3(-10.2f, 3.0f, -6.5f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(-11.0f, 1.45f, -11.82f), Quaternion.identity,
                ArtPalette.LightOffice, 20f, 12f, 130f, fixtureAttachY: 3.2f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("South Terrace", ctx.zones, ctx.switches,
                new[] { new Vector3(3.5f, 4.8f, -10.2f), new Vector3(13.5f, 4.8f, -10.2f) },
                Act4MountStyle.LightPole, 0f, new Vector3(7.0f, 1.45f, -13.82f), Quaternion.identity,
                warm, 34f, 15f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Garden Bridge", ctx.zones, ctx.switches,
                new[] { new Vector3(0.4f, 4.4f, 1.8f), new Vector3(13.8f, 4.4f, 1.8f) },
                Act4MountStyle.LightPole, 0f, new Vector3(1.66f, 1.45f, 1.8f), Quaternion.Euler(0f, -90f, 0f),
                warm, 32f, 14f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("North Cloister", ctx.zones, ctx.switches,
                new[] { new Vector3(-4.0f, 4.8f, 13.0f), new Vector3(6.5f, 4.8f, 13.0f) },
                Act4MountStyle.LightPole, 0f, new Vector3(-4.5f, 1.45f, 17.82f), Quaternion.Euler(0f, 180f, 0f),
                cool, 34f, 15f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("East Overlook", ctx.zones, ctx.switches,
                new[] { new Vector3(22.5f, 5.2f, -5.5f), new Vector3(22.5f, 5.2f, 9.5f) },
                Act4MountStyle.LightPole, 0f, new Vector3(25.82f, 1.45f, 2.0f), Quaternion.Euler(0f, -90f, 0f),
                warm, 36f, 16f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("West Ruin Wall", ctx.zones, ctx.switches,
                new[] { new Vector3(-13.6f, 3.0f, 5.0f), new Vector3(-13.6f, 3.0f, 13.0f) },
                Act4MountStyle.WallSconce, 0f, new Vector3(-13.82f, 1.45f, 8.8f), Quaternion.Euler(0f, 90f, 0f),
                cool, 28f, 14f, 122f, wallMountNormal: Vector3.right));

            ctx.allVents.Add(BuildFogVent("FogVent_F14_North", ctx.vents, new Vector3(14.5f, 2.25f, 17.84f), Quaternion.Euler(0f, 180f, 0f), wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F14_South", ctx.vents, new Vector3(18.0f, 2.25f, -13.84f), Quaternion.identity, wideWarningSignage: true));

            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F14_Elevator", ctx.signs, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F14_Arch", ctx.signs, new Vector3(-5.8f, 2.65f, -6.8f), Quaternion.Euler(0f, 90f, 0f)));

            CreateAct4DayShaft(env, "DayShaft_F14_01", new Vector3(24f, 22f, 10f), new Vector3(7f, 0f, 2f), ArtPalette.Act4SunbeamWarm, 26f, 38f, 36f);
            CreateAct4DayShaft(env, "DayShaft_F14_02", new Vector3(16f, 22f, -10f), new Vector3(0f, 0f, -4f), ArtPalette.Act4LightColdSky, 18f, 34f, 38f);

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_14.prefab");
        }

        // =========================================================================
        // FLOOR 15 (Act 4 — Option C): SHATTERED OBSERVATORY (Octagonal Rotunda, 7 sw)
        // True 8-sided glass rotunda linked to West Elevator vestibule via a sky-neck,
        // sweeping arched ribs to an open oculus, and a derelict brass telescope over a mossy pit!
        // =========================================================================
        private static GameObject BuildAndSaveFloor15Prefab()
        {
            UseAct4Theme(10.0f);
            var ctx = CreateFloorCtx("Floor_15_Layout");
            var env = ctx.env;

            Vector3 rotC = new Vector3(6.0f, 0f, 1.0f);
            float R = 15.2f;

            // West Elevator Sky-Neck Vestibule (X = -14.12..-7.5, Z = -9.5..+2.5)
            CreateBox("FloorSlab_Vest", env, new Vector3(-10.81f, -0.1f, -3.5f), new Vector3(6.62f, 0.2f, 12.0f), _matAct4Floor);
            BuildWestElevatorAnchorWall(env, -9.5f, 2.5f, 4.0f, false);
            CreateBox("CeilingSlab_Vest", env, new Vector3(-11.0f, 4.0f, -3.5f), new Vector3(6.2f, 0.22f, 12.0f), _matAct4ConcreteDark);
            CreateWallSegment("Wall_Vest_S", env, -14.12f, -7.5f, -9.5f, true, wallOverride: _matAct4Concrete);
            CreateWallSegment("Wall_Vest_N", env, -14.12f, -7.5f, 2.5f, true, wallOverride: _matAct4Concrete);

            // TRUE OCTAGONAL ROTUNDA FLOOR (rotated slab overlap forming clean 8-sided observatory deck!)
            BuildAct4Cylinder("FloorSlab_Rotunda", env, new Vector3(rotC.x, -0.1f, rotC.z), R, 0.2f, Quaternion.identity, _matAct4FloorDark);
            // Brass radial rings set cleanly into the floor (+0.008m non-overlapping!)
            for (int rIdx = 0; rIdx < 2; rIdx++)
            {
                float ringR = rIdx == 0 ? 7.5f : 12.2f;
                for (int i = 0; i < 16; i++)
                {
                    float a0 = i * Mathf.PI * 2f / 16f;
                    float a1 = (i + 1) * Mathf.PI * 2f / 16f;
                    BuildAct4Beam($"Deco_BrassRing_{rIdx}_{i}", env,
                        rotC + new Vector3(Mathf.Cos(a0) * ringR, 0.012f, Mathf.Sin(a0) * ringR),
                        rotC + new Vector3(Mathf.Cos(a1) * ringR, 0.012f, Mathf.Sin(a1) * ringR), 0.14f, _matAct4Brass, false, false);
                }
            }

            // 8 Octagonal Glass Curtain Walls + Sweeping Rib Arches to Open Sky Oculus!
            Vector3 oculus = rotC + new Vector3(0f, 18.0f, 0f);
            Vector3[] verts = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45f + 22.5f) * Mathf.Deg2Rad;
                verts[i] = rotC + new Vector3(Mathf.Cos(a) * (R - 0.35f), 0f, Mathf.Sin(a) * (R - 0.35f));
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 a = verts[i];
                Vector3 b = verts[(i + 1) % 8];
                Vector3 mid = (a + b) * 0.5f;
                float len = Vector3.Distance(a, b);
                Quaternion rot = Quaternion.LookRotation((b - a).normalized, Vector3.up);

                // Side 4 (West) opens straight into the Elevator Sky-Neck vestibule!
                if (i == 4) continue;

                // Concrete knee wall
                var baseW = CreateBox($"Wall_RotBase_{i}", env, new Vector3(mid.x, 0.55f, mid.z), new Vector3(0.30f, 1.1f, len + 0.35f), _matAct4ConcreteDark);
                baseW.transform.rotation = rot;

                // Shatter bays 1 & 6 completely open to the sky breeze with top steel lintel + hanging vines!
                if (i == 1 || i == 6)
                {
                    BuildAct4Rail(env, $"Rail_ShatterBay_{i}", a, b, 1.1f, collider: true);
                    BuildAct4Beam($"Deco_LintelBay_{i}", env, a + Vector3.up * 9.35f, b + Vector3.up * 9.35f, 0.30f, _matAct4Steel, false, true);
                    CreateBox($"Deco_VineBay_{i}_A", env, new Vector3(mid.x, 7.6f, mid.z), new Vector3(0.18f, 3.4f, 1.8f), _matAct4Moss, collider: false, castShadows: false).transform.rotation = rot;
                }
                else
                {
                    var pane = CreateBox($"Rotunda_Glass_{i}", env, new Vector3(mid.x, 5.2f, mid.z), new Vector3(0.08f, 8.2f, len - 0.5f), _matAct4DomeGlass, collider: true, castShadows: false);
                    pane.transform.rotation = rot;
                    var transom = CreateBox($"Deco_Transom_{i}", env, new Vector3(mid.x, 4.8f, mid.z), new Vector3(0.16f, 0.16f, len), _matAct4Steel, collider: false, castShadows: true);
                    transom.transform.rotation = rot;
                }

                // Heavy angled buttress pier + sweeping curved arch rib (2-segment arch!) up to open sky oculus
                CreateBox($"Pier_Rot_{i}", env, new Vector3(a.x, 4.8f, a.z), new Vector3(0.85f, 9.6f, 0.85f), _matAct4Concrete);
                Vector3 archMid = Vector3.Lerp(a + Vector3.up * 9.4f, oculus, 0.45f) + Vector3.up * 2.1f;
                Vector3 ocuPt = oculus + new Vector3(Mathf.Cos((i * 45f + 22.5f) * Mathf.Deg2Rad), 0f, Mathf.Sin((i * 45f + 22.5f) * Mathf.Deg2Rad)) * 2.2f;
                BuildAct4Beam($"Deco_ArchLow_{i}", env, a + Vector3.up * 9.4f, archMid, 0.34f, _matAct4Steel, false, true);
                BuildAct4Beam($"Deco_ArchHigh_{i}", env, archMid, ocuPt, 0.28f, _matAct4Steel, false, true);
                BuildAct4Beam($"Deco_OculusSeg_{i}", env, ocuPt, oculus + new Vector3(Mathf.Cos(((i + 1) * 45f + 22.5f) * Mathf.Deg2Rad), 0f, Mathf.Sin(((i + 1) * 45f + 22.5f) * Mathf.Deg2Rad)) * 2.2f, 0.24f, _matAct4Brass, false, true);
            }

            // Central Sunken Observatory Pit + Giant Derelict Brass & Steel Telescope / Armillary Spire!
            BuildAct4Cylinder("Pit_DarkWell", env, rotC + Vector3.up * 0.02f, 4.2f, 0.04f, Quaternion.identity, _matAct4Dark, collider: false, castShadows: false);
            for (int i = 0; i < 8; i++)
            {
                float a0 = i * Mathf.PI * 2f / 8f;
                float a1 = (i + 1) * Mathf.PI * 2f / 8f;
                Vector3 p0 = rotC + new Vector3(Mathf.Cos(a0) * 4.35f, 0f, Mathf.Sin(a0) * 4.35f);
                Vector3 p1 = rotC + new Vector3(Mathf.Cos(a1) * 4.35f, 0f, Mathf.Sin(a1) * 4.35f);
                Vector3 pm = (p0 + p1) * 0.5f;
                var w = CreateBox($"Pit_Wall_{i}", env, new Vector3(pm.x, 0.52f, pm.z), new Vector3(0.30f, 1.04f, Vector3.Distance(p0, p1) + 0.14f), _matAct4ConcreteDark);
                w.transform.rotation = Quaternion.LookRotation((p1 - p0).normalized);
                CreateBox($"Deco_PitCap_{i}", env, new Vector3(pm.x, 1.06f, pm.z), new Vector3(0.34f, 0.06f, Vector3.Distance(p0, p1) + 0.18f), _matAct4Hazard, collider: false, castShadows: false).transform.rotation = w.transform.rotation;
            }
            // Angled giant telescope pointing straight out toward the open oculus — unified rotated pivot so zero parts float!
            BuildAct4Cylinder("Tele_Base", env, rotC + new Vector3(0f, 1.0f, 0f), 1.55f, 2.0f, Quaternion.identity, _matAct4Concrete);
            CreateBox("Tele_ForkL", env, rotC + new Vector3(-0.3f, 2.7f, -0.95f), new Vector3(0.55f, 1.8f, 0.32f), _matAct4Steel, collider: false);
            CreateBox("Tele_ForkR", env, rotC + new Vector3(0.3f, 2.7f, 0.95f), new Vector3(0.55f, 1.8f, 0.32f), _matAct4Steel, collider: false);
            var teleArm = new GameObject("Tele_Arm").transform;
            teleArm.SetParent(env, false);
            teleArm.position = rotC + new Vector3(0f, 3.4f, 0f);
            teleArm.rotation = Quaternion.Euler(-28f, 70f, 0f);
            BuildAct4Cylinder("Tele_TubeMain", teleArm, teleArm.position + teleArm.up * 1.1f, 0.72f, 8.2f, teleArm.rotation, _matAct4Steel);
            BuildAct4Cylinder("Tele_BrassCollarMid", teleArm, teleArm.position + teleArm.up * 0.2f, 0.84f, 0.65f, teleArm.rotation, _matAct4Brass, collider: false);
            BuildAct4Cylinder("Tele_BrassCollarTop", teleArm, teleArm.position + teleArm.up * 4.55f, 0.86f, 0.72f, teleArm.rotation, _matAct4Brass, collider: false);
            BuildAct4Cylinder("Tele_LensDark", teleArm, teleArm.position + teleArm.up * 5.05f, 0.62f, 0.18f, teleArm.rotation, _matAct4Dark, collider: false);
            BuildAct4Cylinder("Tele_Eyepiece", teleArm, teleArm.position - teleArm.up * 3.35f, 0.42f, 1.4f, teleArm.rotation, _matAct4Rust, collider: false);
            BuildAct4Cylinder("Tele_Finder", teleArm, teleArm.position + teleArm.up * 1.4f + teleArm.forward * 0.95f, 0.16f, 3.0f, teleArm.rotation, _matAct4Brass, collider: false);
            // Tilted moss beds inside the pit
            CreateBox("Moss_Pit_1", ctx.props, rotC + new Vector3(-1.4f, 0.06f, 1.8f), new Vector3(2.8f, 0.08f, 2.2f), _matAct4Moss, collider: false, castShadows: false);
            CreateBox("Moss_Pit_2", ctx.props, rotC + new Vector3(1.6f, 0.06f, -1.7f), new Vector3(2.4f, 0.08f, 2.0f), _matAct4MossDark, collider: false, castShadows: false);

            // Broken glass prism wedges scattered near shattered bays
            Vector3[] shards = { rotC + new Vector3(-5.2f, 0.08f, -7.8f), rotC + new Vector3(7.4f, 0.08f, -7.4f), rotC + new Vector3(8.0f, 0.08f, 8.2f), rotC + new Vector3(-4.0f, 0.08f, 8.8f) };
            for (int i = 0; i < shards.Length; i++)
            {
                var sh = CreateBox($"Deco_GlassShard_{i}", ctx.props, shards[i], new Vector3(1.6f, 0.05f, 1.1f), _matAct4DomeGlass, collider: false, castShadows: false);
                sh.transform.localRotation = Quaternion.Euler(4f, i * 47f, 3f);
            }
            SpawnMannequin("F15_Mannequin_East", ctx.props, rotC + new Vector3(12.2f, 0f, 0f), 90f, 1);
            SpawnMannequin("F15_Mannequin_North", ctx.props, rotC + new Vector3(0f, 0f, 11.4f), 0f, 2);

            AddAct4SkyDomeAndCity(env, "day", rotC, innerR: 36f, outerR: 60f, seed: 1515);

            // 7 Grounded Switches & Lights (zero dangling sky-panels!)
            Color cold = ArtPalette.Act4LightColdSky;
            Color day = ArtPalette.Act4LightDaylight;
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("SkyNeck Entry", ctx.zones, ctx.switches,
                new[] { new Vector3(-11.0f, 3.65f, -3.5f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(-11.4f, 1.45f, 2.32f), Quaternion.Euler(0f, 180f, 0f),
                day, 24f, 13f, 130f, fixtureAttachY: 3.9f));

            // 6 radial observatory pole lights mounted cleanly beside the octagon buttress piers
            for (int s = 0; s < 6; s++)
            {
                int pi = (s == 0) ? 0 : (s == 1 ? 1 : (s == 2 ? 2 : (s == 3 ? 5 : (s == 4 ? 6 : 7))));
                Vector3 pierPos = verts[pi];
                Vector3 inward = (rotC - pierPos).normalized;
                Vector3 lPos = pierPos + inward * 2.4f + Vector3.up * 4.6f;
                Vector3 swPos = pierPos + inward * 0.56f + Vector3.up * 1.45f;
                Quaternion swRot = Quaternion.LookRotation(inward, Vector3.up);
                ctx.allSwitches.Add(BuildAct4ZoneAndSwitch($"Obs Sector {s + 1}", ctx.zones, ctx.switches,
                    new[] { lPos }, Act4MountStyle.LightPole, 0f, swPos, swRot,
                    s % 2 == 0 ? cold : day, 34f, 15f));
            }

            ctx.allVents.Add(BuildFogVent("FogVent_F15_Vest", ctx.vents, new Vector3(-11.0f, 2.1f, -9.34f), Quaternion.identity, wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F15_East", ctx.vents, new Vector3(rotC.x + 4.35f, 0.9f, rotC.z), Quaternion.Euler(0f, 90f, 0f), wideWarningSignage: true));

            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F15_Elevator", ctx.signs, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F15_Neck", ctx.signs, new Vector3(-7.7f, 3.2f, -3.5f), Quaternion.Euler(0f, 90f, 0f)));

            CreateAct4DayShaft(env, "DayShaft_F15_Oculus", oculus + new Vector3(6f, 4f, -3f), rotC, ArtPalette.Act4SunbeamWarm, 28f, 34f, 34f);

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_15.prefab");
        }

        // =========================================================================
        // FLOOR 16 (Act 4 — Option B, Idea #1): VERTIGO SCAFFOLDING (9 sw)
        // TRUE open-air multi-tower skyscraper ledges & narrow steel-grating skybridges
        // spanning a deep 16m chasm — NO flat solid box floor!
        // =========================================================================
        private static GameObject BuildAndSaveFloor16Prefab()
        {
            UseAct4Theme(5.5f);
            var ctx = CreateFloorCtx("Floor_16_Layout");
            var env = ctx.env;

            // Deep chasm backdrop floor far below (Y = -16m) so peering over the skybridge rails drops your stomach!
            CreateBox("Deco_AbyssBottom", env, new Vector3(6f, -16f, 0f), new Vector3(54f, 0.4f, 44f), _matAct4Dark, collider: false, castShadows: false);

            // 1. Tower West (Elevator Core Ledge): X = -14.12..-2.5, Z = -10..+8
            CreateBox("FloorSlab_TowerW", env, new Vector3(-8.31f, -0.15f, -1f), new Vector3(11.62f, 0.3f, 18f), _matAct4FloorDark);
            CreateBox("Deco_TowerW_Shaft", env, new Vector3(-8.31f, -8.2f, -1f), new Vector3(11.2f, 16f, 17.6f), _matAct4SkylineDayNear, collider: false, castShadows: false);
            BuildWestElevatorAnchorWall(env, -10f, 8f, 5.2f, false);
            BuildAct4Rail(env, "Rail_TW_S", new Vector3(-13.9f, 0f, -9.8f), new Vector3(-2.7f, 0f, -9.8f), 0f);
            BuildAct4Rail(env, "Rail_TW_N", new Vector3(-13.9f, 0f, 7.8f), new Vector3(-2.7f, 0f, 7.8f), 0f);
            // West East-edge split around North & South skybridge exits (Z=-6..-3.2 and Z=+2.5..+5.5)
            BuildAct4Rail(env, "Rail_TW_ES", new Vector3(-2.6f, 0f, -9.8f), new Vector3(-2.6f, 0f, -7.2f), 0f);
            BuildAct4Rail(env, "Rail_TW_EM", new Vector3(-2.6f, 0f, -3.6f), new Vector3(-2.6f, 0f, 2.2f), 0f);
            BuildAct4Rail(env, "Rail_TW_EN", new Vector3(-2.6f, 0f, 5.8f), new Vector3(-2.6f, 0f, 7.8f), 0f);

            // 2. Tower East Main Deck: X = 12..25, Z = -13..+13
            CreateBox("FloorSlab_TowerE", env, new Vector3(18.5f, -0.15f, 0f), new Vector3(13f, 0.3f, 26f), _matAct4Floor);
            CreateBox("Deco_TowerE_Shaft", env, new Vector3(18.5f, -8.2f, 0f), new Vector3(12.6f, 16f, 25.6f), _matAct4SkylineDayNear, collider: false, castShadows: false);
            BuildAct4Rail(env, "Rail_TE_E", new Vector3(24.8f, 0f, -12.8f), new Vector3(24.8f, 0f, 12.8f), 0f);
            BuildAct4Rail(env, "Rail_TE_S", new Vector3(12.2f, 0f, -12.8f), new Vector3(24.8f, 0f, -12.8f), 0f);
            BuildAct4Rail(env, "Rail_TE_N", new Vector3(12.2f, 0f, 12.8f), new Vector3(24.8f, 0f, 12.8f), 0f);
            BuildAct4Rail(env, "Rail_TE_WS", new Vector3(12.2f, 0f, -12.8f), new Vector3(12.2f, 0f, -7.2f), 0f);
            BuildAct4Rail(env, "Rail_TE_WM", new Vector3(12.2f, 0f, -3.6f), new Vector3(12.2f, 0f, 2.2f), 0f);
            BuildAct4Rail(env, "Rail_TE_WN", new Vector3(12.2f, 0f, 5.8f), new Vector3(12.2f, 0f, 12.8f), 0f);

            // 3. Narrow Steel-Grating Skybridges spanning the 14.5m open abyss! (Y = 0.0m -> fog floods cleanly across!)
            // South Skybridge (Z = -7.2..-3.6, 3.6m wide!)
            CreateBox("FloorSlab_BridgeS", env, new Vector3(4.75f, -0.10f, -5.4f), new Vector3(14.7f, 0.20f, 3.6f), _matAct4Grating);
            BuildAct4Rail(env, "Rail_BS_S", new Vector3(-2.6f, 0f, -7.1f), new Vector3(12.2f, 0f, -7.1f), 0f);
            BuildAct4Rail(env, "Rail_BS_N", new Vector3(-2.6f, 0f, -3.7f), new Vector3(12.2f, 0f, -3.7f), 0f);
            // Underside steel truss struts plunging down to chasm walls
            BuildAct4Beam("Deco_TrussBS_A", env, new Vector3(-2.5f, -6f, -5.4f), new Vector3(4.75f, -0.2f, -5.4f), 0.35f, _matAct4Steel);
            BuildAct4Beam("Deco_TrussBS_B", env, new Vector3(12.0f, -6f, -5.4f), new Vector3(4.75f, -0.2f, -5.4f), 0.35f, _matAct4Steel);

            // North Skybridge (Z = +2.2..+5.8, 3.6m wide!)
            CreateBox("FloorSlab_BridgeN", env, new Vector3(4.75f, -0.10f, 4.0f), new Vector3(14.7f, 0.20f, 3.6f), _matAct4Grating);
            BuildAct4Rail(env, "Rail_BN_S", new Vector3(-2.6f, 0f, 2.3f), new Vector3(12.2f, 0f, 2.3f), 0f);
            BuildAct4Rail(env, "Rail_BN_N", new Vector3(-2.6f, 0f, 5.7f), new Vector3(12.2f, 0f, 5.7f), 0f);
            BuildAct4Beam("Deco_TrussBN_A", env, new Vector3(-2.5f, -6f, 4.0f), new Vector3(4.75f, -0.2f, 4.0f), 0.35f, _matAct4Steel);
            BuildAct4Beam("Deco_TrussBN_B", env, new Vector3(12.0f, -6f, 4.0f), new Vector3(4.75f, -0.2f, 4.0f), 0.35f, _matAct4Steel);

            // 4. Optional Elevated Construction Scaffold Deck on Tower East (Y = 1.8m, gentle 18.4° wide steel ramps!)
            CreateBox("FloorSlab_ScafUpper", env, new Vector3(18.5f, 1.72f, 0f), new Vector3(6.2f, 0.16f, 8.6f), _matAct4Grating);
            CreateBox("Deco_ScafLeg_SW", env, new Vector3(15.6f, 0.85f, -4.1f), new Vector3(0.18f, 1.7f, 0.18f), _matAct4Steel, collider: false);
            CreateBox("Deco_ScafLeg_SE", env, new Vector3(21.4f, 0.85f, -4.1f), new Vector3(0.18f, 1.7f, 0.18f), _matAct4Steel, collider: false);
            CreateBox("Deco_ScafLeg_NW", env, new Vector3(15.6f, 0.85f, 4.1f), new Vector3(0.18f, 1.7f, 0.18f), _matAct4Steel, collider: false);
            CreateBox("Deco_ScafLeg_NE", env, new Vector3(21.4f, 0.85f, 4.1f), new Vector3(0.18f, 1.7f, 0.18f), _matAct4Steel, collider: false);
            BuildAct4Ramp(ctx.props, "Ramp_ScafS", new Vector3(18.5f, 0f, -9.8f), new Vector3(18.5f, 1.8f, -4.3f), 2.4f, _matAct4Grating);
            BuildAct4Ramp(ctx.props, "Ramp_ScafN", new Vector3(18.5f, 0f, 9.8f), new Vector3(18.5f, 1.8f, 4.3f), 2.4f, _matAct4Grating);
            BuildAct4Rail(env, "Rail_ScafW", new Vector3(15.5f, 1.8f, -4.2f), new Vector3(15.5f, 1.8f, 4.2f), 1.8f);
            BuildAct4Rail(env, "Rail_ScafE", new Vector3(21.5f, 1.8f, -4.2f), new Vector3(21.5f, 1.8f, 4.2f), 1.8f);

            // Construction Props (I-beams, orange hanging tarp, safety barriers, towering yellow Tower Crane overhead!)
            CreateBox("Deco_IBeamStack_1", ctx.props, new Vector3(-6.2f, 0.22f, 5.2f), new Vector3(4.2f, 0.36f, 0.50f), _matAct4Rust);
            CreateBox("Deco_IBeamStack_2", ctx.props, new Vector3(14.0f, 0.22f, -9.8f), new Vector3(3.0f, 0.36f, 0.50f), _matAct4Steel);
            CreateBox("Deco_Tarp_Frame", env, new Vector3(24.7f, 2.7f, -4.0f), new Vector3(0.10f, 3.8f, 5.4f), _matAct4TarpOrange, collider: false, castShadows: true);
            CreateBox("Deco_Barrier_1", ctx.props, new Vector3(-4.2f, 0.45f, -1.0f), new Vector3(0.45f, 0.90f, 2.4f), _matAct4Hazard);
            // Sweeping Yellow Tower Crane rising from the chasm!
            CreateBox("Deco_CraneMast", env, new Vector3(4.5f, 6.0f, 16.5f), new Vector3(1.6f, 44f, 1.6f), _matAct4CraneYellow, collider: false, castShadows: false);
            CreateBox("Deco_CraneJib", env, new Vector3(10.5f, 27.6f, 16.5f), new Vector3(34f, 1.1f, 1.1f), _matAct4CraneYellow, collider: false, castShadows: false);
            BuildAct4Beam("Deco_CraneCable", env, new Vector3(22f, 27.2f, 16.5f), new Vector3(22f, 10.5f, 16.5f), 0.06f, _matAct4Steel, false, false);
            SpawnMannequin("F16_Mannequin_Upper", ctx.props, new Vector3(16.6f, 1.8f, 1.2f), -90f, 0);

            // Solid switch posts placed safely along rails (clear center skybridge walkways!)
            BuildAct4SwitchPost(ctx.props, "Post_TW_N", new Vector3(-5.5f, 0f, 6.8f));
            BuildAct4SwitchPost(ctx.props, "Post_BS", new Vector3(4.75f, 0f, -6.78f), 1.95f, Quaternion.identity);
            BuildAct4SwitchPost(ctx.props, "Post_BN", new Vector3(4.75f, 0f, 5.38f), 1.95f, Quaternion.Euler(0f, 180f, 0f));
            BuildAct4SwitchPost(ctx.props, "Post_TE_S", new Vector3(23.8f, 0f, -9.8f));
            BuildAct4SwitchPost(ctx.props, "Post_TE_N", new Vector3(23.8f, 0f, 9.8f));
            BuildAct4SwitchPost(ctx.props, "Post_Scaf_Center", new Vector3(18.5f, 1.8f, 0.0f));
            BuildAct4SwitchPost(ctx.props, "Post_TE_Mid", new Vector3(13.2f, 0f, -0.8f));

            AddAct4SkyDomeAndCity(env, "day", new Vector3(6f, 0f, 0f), innerR: 42f, outerR: 66f, seed: 1616);

            // 9 Grounded Switches & Pole/Sconce Lights!
            Color day = ArtPalette.Act4LightDaylight;
            Color cold = ArtPalette.Act4LightColdSky;
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("West Plaza", ctx.zones, ctx.switches,
                new[] { new Vector3(-11.0f, 4.4f, -3.5f), new Vector3(-11.0f, 4.4f, 4.0f) },
                Act4MountStyle.LightPole, 0f, new Vector3(-13.82f, 1.45f, 4.8f), Quaternion.Euler(0f, 90f, 0f), day, 26f, 12f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("West North Rail", ctx.zones, ctx.switches,
                new[] { new Vector3(-5.0f, 4.4f, 4.8f) },
                Act4MountStyle.LightPole, 0f, new Vector3(-5.5f, 1.45f, 6.50f), Quaternion.Euler(0f, 180f, 0f), cold, 24f, 12f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("South Skybridge", ctx.zones, ctx.switches,
                new[] { new Vector3(1.5f, 3.8f, -6.78f), new Vector3(8.5f, 3.8f, -6.78f) },
                Act4MountStyle.LightPole, 0f, new Vector3(4.75f, 1.45f, -6.62f), Quaternion.identity, day, 26f, 12f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("North Skybridge", ctx.zones, ctx.switches,
                new[] { new Vector3(1.5f, 3.8f, 5.38f), new Vector3(8.5f, 3.8f, 5.38f) },
                Act4MountStyle.LightPole, 0f, new Vector3(4.75f, 1.45f, 5.22f), Quaternion.Euler(0f, 180f, 0f), cold, 26f, 12f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("East South Deck", ctx.zones, ctx.switches,
                new[] { new Vector3(16.0f, 4.5f, -10.5f), new Vector3(21.5f, 4.5f, -10.5f) },
                Act4MountStyle.LightPole, 0f, new Vector3(23.66f, 1.45f, -9.8f), Quaternion.Euler(0f, -90f, 0f), day, 26f, 12f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("East North Deck", ctx.zones, ctx.switches,
                new[] { new Vector3(16.0f, 4.5f, 10.5f), new Vector3(21.5f, 4.5f, 10.5f) },
                Act4MountStyle.LightPole, 0f, new Vector3(23.66f, 1.45f, 9.8f), Quaternion.Euler(0f, -90f, 0f), cold, 26f, 12f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Upper Scaffold", ctx.zones, ctx.switches,
                new[] { new Vector3(18.5f, 5.2f, -2.5f), new Vector3(18.5f, 5.2f, 2.5f) },
                Act4MountStyle.LightPole, 1.8f, new Vector3(18.36f, 3.25f, 0.0f), Quaternion.Euler(0f, -90f, 0f), day, 24f, 11f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("East Inner Edge", ctx.zones, ctx.switches,
                new[] { new Vector3(13.8f, 4.4f, -1.0f) },
                Act4MountStyle.LightPole, 0f, new Vector3(13.34f, 1.45f, -0.8f), Quaternion.Euler(0f, 90f, 0f), day, 22f, 11f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("West Wall Sconce", ctx.zones, ctx.switches,
                new[] { new Vector3(-13.8f, 2.8f, 0.8f) },
                Act4MountStyle.WallSconce, 0f, new Vector3(-13.82f, 1.45f, -0.6f), Quaternion.Euler(0f, 90f, 0f), cold, 24f, 12f, 120f, wallMountNormal: Vector3.right));

            ctx.allVents.Add(BuildFogVent("FogVent_F16_East", ctx.vents, new Vector3(23.9f, 2.0f, 0.0f), Quaternion.Euler(0f, -90f, 0f), wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F16_South", ctx.vents, new Vector3(-9.0f, 2.0f, -9.84f), Quaternion.identity, wideWarningSignage: true));

            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F16_Elevator", ctx.signs, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F16_BS", ctx.signs, new Vector3(-2.6f, 3.10f, -5.4f), Quaternion.Euler(0f, -90f, 0f)));

            CreateAct4DayShaft(env, "DayShaft_F16", new Vector3(14f, 26f, -8f), new Vector3(4.5f, 0f, 0f), ArtPalette.Act4SunbeamWarm, 22f, 44f, 40f);

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_16.prefab");
        }

        // =========================================================================
        // FLOOR 17 (Act 4 — Option A): THE TURBINE HALL (46m x 22m x 14m, 10 sw)
        // Colossal hydroelectric power-plant cathedral: 4 detailed turbine generators,
        // full-length North steel catwalk mezzanine, yellow gantry crane, South clerestory,
        // East glass Control Room!
        // =========================================================================
        private static GameObject BuildAndSaveFloor17Prefab()
        {
            UseAct4Theme(14.0f);
            var ctx = CreateFloorCtx("Floor_17_Layout");
            var env = ctx.env;

            // Long dramatic 46.12m x 22m cathedral hall (X = -14.12..+32, Z = -10..+12)
            CreateBox("FloorSlab", env, new Vector3(8.94f, -0.1f, 1f), new Vector3(46.12f, 0.2f, 22f), _matAct4FloorDark);
            CreateBox("CeilingSlab", env, new Vector3(8.94f, 14.1f, 1f), new Vector3(46.12f, 0.2f, 22f), _matAct4ConcreteDark);
            BuildWestElevatorAnchorWall(env, -10f, 12f, 14.0f, false, _matAct4ConcreteDark);
            CreateWallSegment("Wall_East", env, -10f, 12f, 32f, false, wallOverride: _matAct4ConcreteDark);
            CreateWallSegment("Wall_North", env, -14.125f, 32.125f, 12f, true, wallOverride: _matAct4ConcreteDark);

            // South wall with high Clerestory daylight window band (Y = 10..13m!)
            CreateBox("Wall_South_Low", env, new Vector3(8.94f, 5.0f, -10f), new Vector3(46.25f, 10.0f, WallT), _matAct4ConcreteDark);
            CreateBox("Wall_South_Top", env, new Vector3(8.94f, 13.5f, -10f), new Vector3(46.25f, 1.0f, WallT), _matAct4ConcreteDark);
            CreateBox("Clerestory_Glass", env, new Vector3(8.94f, 11.5f, -10f), new Vector3(45.6f, 3.0f, 0.08f), _matAct4DomeGlass, collider: false, castShadows: false);
            CreateBox("Deco_ClerestorySky", env, new Vector3(8.94f, 11.5f, -10.5f), new Vector3(46.0f, 3.6f, 0.1f), _matAct4SkyDay, collider: false, castShadows: false);
            for (int m = 0; m < 8; m++)
                CreateBox($"Deco_ClerestoryMul_{m}", env, new Vector3(-9f + m * 5.2f, 11.5f, -10f), new Vector3(0.24f, 3.0f, 0.26f), _matAct4Steel, collider: false, castShadows: true);

            // Industrial Roof Trusses spanning Z=-10..+12 + Overhead Yellow Gantry Crane at Y=9.6m!
            for (int t = 0; t < 7; t++)
            {
                float tx = -9f + t * 6.4f;
                CreateBox($"Deco_RoofTruss_{t}", env, new Vector3(tx, 12.8f, 1f), new Vector3(0.45f, 0.72f, 21.8f), _matAct4Steel, collider: false, castShadows: true);
            }
            CreateBox("Deco_CraneRail_S", env, new Vector3(8.94f, 9.2f, -9.2f), new Vector3(45f, 0.42f, 0.5f), _matAct4CraneYellow, collider: false);
            CreateBox("Deco_CraneRail_N", env, new Vector3(8.94f, 9.2f, 11.2f), new Vector3(45f, 0.42f, 0.5f), _matAct4CraneYellow, collider: false);
            CreateBox("Deco_CraneBridge_A", env, new Vector3(11.0f, 9.8f, 1f), new Vector3(1.1f, 0.85f, 21.0f), _matAct4CraneYellow, collider: false, castShadows: true);
            CreateBox("Deco_CraneHook", env, new Vector3(11.0f, 7.6f, -1.0f), new Vector3(0.55f, 0.65f, 0.55f), _matAct4Hazard, collider: false);
            BuildAct4Beam("Deco_CraneCable", env, new Vector3(11.0f, 9.4f, -1.0f), new Vector3(11.0f, 7.9f, -1.0f), 0.06f, _matAct4Steel, false, false);

            // 4 Staggered Detailed Turbine Generator Units along the grand nave!
            Vector3[] turbPos = { new Vector3(-2f, 0f, -2.5f), new Vector3(7f, 0f, 2.5f), new Vector3(16f, 0f, -2.5f), new Vector3(25f, 0f, 2.5f) };
            for (int i = 0; i < turbPos.Length; i++)
            {
                Vector3 tp = turbPos[i];
                // Hazard apron + concrete plinth
                CreateBox($"TurbineApron_{i}", env, new Vector3(tp.x, 0.015f, tp.z), new Vector3(6.2f, 0.02f, 5.6f), _matAct4Hazard, collider: false, castShadows: false);
                CreateBox($"TurbinePlinth_{i}", env, new Vector3(tp.x, 0.55f, tp.z), new Vector3(5.4f, 1.1f, 4.8f), _matAct4ConcreteDark);
                // Main flanged generator barrel + detailed end intake hubs + brass bands + amber slit strip!
                BuildAct4Cylinder($"TurbineDrum_{i}", env, new Vector3(tp.x, 2.7f, tp.z), 1.65f, 4.6f, Quaternion.Euler(0f, 0f, 90f), i % 2 == 0 ? _matAct4Steel : _matAct4Rust);
                BuildAct4Cylinder($"TurbineFlangeL_{i}", env, new Vector3(tp.x - 1.5f, 2.7f, tp.z), 1.85f, 0.35f, Quaternion.Euler(0f, 0f, 90f), _matAct4ConcreteDark, collider: false);
                BuildAct4Cylinder($"TurbineFlangeR_{i}", env, new Vector3(tp.x + 1.5f, 2.7f, tp.z), 1.85f, 0.35f, Quaternion.Euler(0f, 0f, 90f), _matAct4ConcreteDark, collider: false);
                BuildAct4Cylinder($"TurbineHubW_{i}", env, new Vector3(tp.x - 2.34f, 2.7f, tp.z), 1.15f, 0.22f, Quaternion.Euler(0f, 0f, 90f), _matAct4Dark, collider: false);
                BuildAct4Cylinder($"TurbineNoseW_{i}", env, new Vector3(tp.x - 2.48f, 2.7f, tp.z), 0.56f, 0.28f, Quaternion.Euler(0f, 0f, 90f), _matAct4Brass, collider: false);
                BuildAct4Cylinder($"TurbineHubE_{i}", env, new Vector3(tp.x + 2.34f, 2.7f, tp.z), 1.15f, 0.22f, Quaternion.Euler(0f, 0f, 90f), _matAct4Dark, collider: false);
                CreateBox($"TurbineValveBox_{i}", env, new Vector3(tp.x - 1.8f, 1.8f, tp.z + 1.75f), new Vector3(1.1f, 1.2f, 0.45f), _matAct4FixtureHousing, collider: false);
                CreateBox($"TurbineStatusBar_{i}", env, new Vector3(tp.x - 1.8f, 2.15f, tp.z + 1.99f), new Vector3(0.75f, 0.14f, 0.05f), _matAct4BeaconAmber, collider: false, castShadows: false);
                // Overhead arched steam pipe climbing to roof collector manifold
                BuildAct4Cylinder($"TurbinePipeUp_{i}", env, new Vector3(tp.x, 7.6f, tp.z), 0.42f, 7.8f, Quaternion.identity, _matAct4Steel, collider: false, castShadows: true);
                CreateBox($"TurbineBeacon_{i}", env, new Vector3(tp.x + 2.3f, 4.2f, tp.z), new Vector3(0.28f, 0.28f, 0.28f), _matAct4BeaconAmber, collider: false, castShadows: false);
            }

            // Full-length Elevated North Steel-Grating Mezzanine Catwalk (Y = 3.8m, reaches Wall_East X=32!) + Gentle Ramp!
            CreateBox("FloorSlab_CatwalkN", env, new Vector3(12.75f, 3.72f, 9.6f), new Vector3(38.5f, 0.16f, 3.6f), _matAct4Grating);
            BuildAct4Ramp(ctx.props, "Ramp_CatwalkW", new Vector3(-12.5f, 0f, 9.6f), new Vector3(-6.5f, 3.8f, 9.6f), 2.4f, _matAct4Grating);
            BuildAct4Rail(env, "Rail_CatwalkS", new Vector3(-6.5f, 3.8f, 7.9f), new Vector3(31.8f, 3.8f, 7.9f), 3.8f);
            for (int c = 0; c < 6; c++)
                CreateBox($"Deco_CatLeg_{c}", env, new Vector3(-4f + c * 6.5f, 1.85f, 8.0f), new Vector3(0.22f, 3.7f, 0.22f), _matAct4Steel, collider: false);

            // East Glass Control Gallery Booth (open South entry gap, workstation overlooking turbines, eerie mannequin!)
            CreateBox("Booth_Wall_W", env, new Vector3(27.0f, 5.2f, 10.65f), new Vector3(0.14f, 2.8f, 1.9f), _matAct4DomeGlass, collider: false, castShadows: false);
            CreateBox("Deco_BoothFrame_Post", env, new Vector3(27.0f, 5.2f, 9.65f), new Vector3(0.16f, 2.8f, 0.16f), _matAct4Steel, collider: false);
            CreateBox("Deco_BoothFrame_Top", env, new Vector3(27.0f, 6.6f, 9.6f), new Vector3(0.18f, 0.14f, 3.8f), _matAct4Steel, collider: false);
            SpawnWorkstation("F17_CtrlDesk_1", ctx.props, new Vector3(29.0f, 3.8f, 10.45f), 180f, withChair: true, includeTower: true);
            SpawnMannequin("F17_Mannequin_Catwalk", ctx.props, new Vector3(18.0f, 3.8f, 9.2f), 180f, 1);
            SpawnMannequin("F17_Mannequin_Floor", ctx.props, new Vector3(29.8f, 0f, -6.5f), -65f, 2);

            Color hall = Color.Lerp(ArtPalette.Act4LightDaylight, ArtPalette.Act4LightColdSky, 0.35f);
            Color cold = ArtPalette.Act4LightColdSky;

            // 10 High-Bay Pendants Physically Bolted Beneath Roof Trusses (Y=12.8m!)
            float[] lx = { -9f, -2.6f, 3.8f, 10.2f, 16.6f, 23.0f, 29.0f };
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Turbine West Entry", ctx.zones, ctx.switches,
                new[] { new Vector3(-9f, 11.4f, -3.5f), new Vector3(-9f, 11.4f, 4.5f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(-13.82f, 1.45f, 4.5f), Quaternion.Euler(0f, 90f, 0f), hall, 145f, 28f, 142f, fixtureAttachY: 12.6f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Turbine Bay 1", ctx.zones, ctx.switches,
                new[] { new Vector3(-2.6f, 11.4f, -3.0f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(-2.0f, 1.45f, -9.82f), Quaternion.identity, hall, 165f, 28f, 142f, fixtureAttachY: 12.6f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Turbine Bay 2", ctx.zones, ctx.switches,
                new[] { new Vector3(3.8f, 11.4f, 2.5f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(6.5f, 1.45f, -9.82f), Quaternion.identity, hall, 165f, 28f, 142f, fixtureAttachY: 12.6f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Turbine Bay 3", ctx.zones, ctx.switches,
                new[] { new Vector3(16.6f, 11.4f, -3.0f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(16.0f, 1.45f, -9.82f), Quaternion.identity, hall, 165f, 28f, 142f, fixtureAttachY: 12.6f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Turbine Bay 4", ctx.zones, ctx.switches,
                new[] { new Vector3(23.0f, 11.4f, 2.5f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(25.0f, 1.45f, -9.82f), Quaternion.identity, hall, 165f, 28f, 142f, fixtureAttachY: 12.6f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Catwalk West", ctx.zones, ctx.switches,
                new[] { new Vector3(-2.6f, 7.6f, 9.6f), new Vector3(3.8f, 7.6f, 9.6f) },
                Act4MountStyle.WallSconce, 3.8f, new Vector3(-1.0f, 5.25f, 11.82f), Quaternion.Euler(0f, 180f, 0f), cold, 46f, 17f, 128f, wallMountNormal: Vector3.back));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Catwalk Mid", ctx.zones, ctx.switches,
                new[] { new Vector3(10.2f, 7.6f, 9.6f), new Vector3(16.6f, 7.6f, 9.6f) },
                Act4MountStyle.WallSconce, 3.8f, new Vector3(13.0f, 5.25f, 11.82f), Quaternion.Euler(0f, 180f, 0f), cold, 46f, 17f, 128f, wallMountNormal: Vector3.back));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Control Gallery", ctx.zones, ctx.switches,
                new[] { new Vector3(29.0f, 7.6f, 9.6f) },
                Act4MountStyle.WallSconce, 3.8f, new Vector3(31.82f, 5.25f, 8.9f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.Act4LightGolden, 42f, 16f, 126f, wallMountNormal: Vector3.left));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("East End Wall", ctx.zones, ctx.switches,
                new[] { new Vector3(29.0f, 11.4f, -3.5f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(31.82f, 1.45f, -3.0f), Quaternion.Euler(0f, -90f, 0f), hall, 145f, 28f, 142f, fixtureAttachY: 12.6f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Central Nave", ctx.zones, ctx.switches,
                new[] { new Vector3(10.2f, 11.4f, 1.0f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(10.0f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), cold, 160f, 28f, 142f, fixtureAttachY: 12.6f));

            ctx.allVents.Add(BuildFogVent("FogVent_F17_East", ctx.vents, new Vector3(31.84f, 2.25f, 2.0f), Quaternion.Euler(0f, -90f, 0f), wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F17_North", ctx.vents, new Vector3(20.0f, 2.25f, 11.84f), Quaternion.Euler(0f, 180f, 0f), wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F17_West", ctx.vents, new Vector3(-13.84f, 2.25f, 7.6f), Quaternion.Euler(0f, 90f, 0f), wideWarningSignage: true));

            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F17_Elevator", ctx.signs, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F17_Mid", ctx.signs, new Vector3(10.0f, 3.0f, -9.82f), Quaternion.identity));

            // Clerestory daylight shafts pouring diagonally from South windows
            CreateAct4DayShaft(env, "DayShaft_F17_1", new Vector3(2f, 11.5f, -9f), new Vector3(2f, 0f, 4f), cold, 28f, 28f, 46f);
            CreateAct4DayShaft(env, "DayShaft_F17_2", new Vector3(20f, 11.5f, -9f), new Vector3(20f, 0f, 4f), cold, 28f, 28f, 46f);

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_17.prefab");
        }

        // =========================================================================
        // FLOOR 18 (Act 4 — Option A): THE OUTER LOBBY (56m x 20m Golden-Dawn Colonnade, 8 sw)
        // Monumental perspective hall where an ornate illuminated double-door FALSE EXIT
        // smoothly slides further away on every switch flip, then slams dark & seals brick!
        // =========================================================================
        private static GameObject BuildAndSaveFloor18Prefab()
        {
            UseAct4Theme(8.5f);
            var ctx = CreateFloorCtx("Floor_18_Layout");
            var env = ctx.env;

            // Ultra-long 56.12m x 20m perspective nave (X = -14.12..+42, Z = -9..+11)
            CreateBox("FloorSlab", env, new Vector3(13.94f, -0.1f, 1f), new Vector3(56.12f, 0.2f, 20f), _matAct4FloorWarm);
            // Central promenade runner & dark marble side borders (+0.008m non-overlapping!)
            CreateBox("Deco_PromenadeRunner", env, new Vector3(13.94f, 0.008f, 1f), new Vector3(54f, 0.014f, 5.2f), _matAct4ConcreteWarm, collider: false, castShadows: false);
            CreateBox("Deco_RunnerStrip_N", env, new Vector3(13.94f, 0.010f, 3.75f), new Vector3(54f, 0.016f, 0.25f), _matAct4Brass, collider: false, castShadows: false);
            CreateBox("Deco_RunnerStrip_S", env, new Vector3(13.94f, 0.010f, -1.75f), new Vector3(54f, 0.016f, 0.25f), _matAct4Brass, collider: false, castShadows: false);

            CreateBox("CeilingSlab", env, new Vector3(13.94f, 8.6f, 1f), new Vector3(56.12f, 0.2f, 20f), _matAct4ConcreteDark);
            BuildWestElevatorAnchorWall(env, -9f, 11f, 8.5f, false, _matAct4ConcreteWarm);
            CreateWallSegment("Wall_South", env, -14.125f, 42.125f, -9f, true, wallOverride: _matAct4ConcreteWarm);
            CreateWallSegment("Wall_North", env, -14.125f, 42.125f, 11f, true, wallOverride: _matAct4ConcreteWarm);

            // Towering East Golden-Dawn Glass Curtain Wall looking out into warm sunrise skyline!
            CreateBox("Wall_East_Low", env, new Vector3(42f, 0.45f, 1f), new Vector3(WallT, 0.9f, 20f), _matAct4ConcreteWarm);
            CreateBox("LobbyEast_Glass", env, new Vector3(42f, 4.7f, 1f), new Vector3(0.08f, 7.6f, 19.6f), _matAct4DomeGlass, collider: true, castShadows: false);
            for (int m = 0; m < 6; m++)
                CreateBox($"Deco_EastMul_{m}", env, new Vector3(42f, 4.7f, -7.2f + m * 3.3f), new Vector3(0.24f, 7.6f, 0.24f), _matAct4Steel, collider: false, castShadows: true);

            // Monumental paired colonnade piers + coffered ceiling ribs down the 56m nave!
            for (int c = 0; c < 7; c++)
            {
                float px = -6f + c * 7.2f;
                CreateBox($"Col_N_{c}", env, new Vector3(px, 4.25f, 6.2f), new Vector3(1.1f, 8.5f, 1.1f), _matAct4ConcreteWarm);
                CreateBox($"Col_S_{c}", env, new Vector3(px, 4.25f, -4.2f), new Vector3(1.1f, 8.5f, 1.1f), _matAct4ConcreteWarm);
                CreateBox($"Deco_ColPlinthN_{c}", env, new Vector3(px, 0.25f, 6.2f), new Vector3(1.32f, 0.5f, 1.32f), _matAct4Brass, collider: false);
                CreateBox($"Deco_ColPlinthS_{c}", env, new Vector3(px, 0.25f, -4.2f), new Vector3(1.32f, 0.5f, 1.32f), _matAct4Brass, collider: false);
                CreateBox($"Deco_CofferBeam_{c}", env, new Vector3(px, 8.15f, 1f), new Vector3(0.85f, 0.72f, 19.8f), _matAct4ConcreteWarm, collider: false, castShadows: true);

                // Minimalist stone benches / moss planters flanking the promenade
                if (c % 2 == 1 && c < 6)
                {
                    CreateBox($"Planter_N_{c}", ctx.props, new Vector3(px + 3.6f, 0.26f, 7.6f), new Vector3(3.2f, 0.52f, 1.6f), _matAct4ConcreteDark);
                    CreateBox($"PlanterMoss_N_{c}", ctx.props, new Vector3(px + 3.6f, 0.54f, 7.6f), new Vector3(3.0f, 0.06f, 1.4f), _matAct4Moss, collider: false, castShadows: false);
                    CreateBox($"Bench_S_{c}", ctx.props, new Vector3(px + 3.6f, 0.25f, -5.8f), new Vector3(2.8f, 0.50f, 0.75f), _matAct4ConcreteWarm);
                }
            }

            // Ornate illuminated Double-Door FALSE EXIT Portal (smoothly slides down the 56m nave!)
            var portal = new GameObject("FalseExitPortal");
            portal.transform.SetParent(ctx.props, false);
            portal.transform.localPosition = new Vector3(8.0f, 0f, 1.0f);

            CreateBox("Portal_Blocker", portal.transform, new Vector3(0.18f, 2.0f, 0f), new Vector3(0.28f, 4.0f, 4.2f), _matAct4ConcreteDark);
            CreateBox("Portal_JambS", portal.transform, new Vector3(0f, 2.15f, -2.2f), new Vector3(0.65f, 4.3f, 0.42f), _matAct4Brass, collider: false, castShadows: true);
            CreateBox("Portal_JambN", portal.transform, new Vector3(0f, 2.15f, 2.2f), new Vector3(0.65f, 4.3f, 0.42f), _matAct4Brass, collider: false, castShadows: true);
            CreateBox("Portal_Canopy", portal.transform, new Vector3(-0.6f, 4.38f, 0f), new Vector3(1.8f, 0.34f, 5.2f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Portal_DoorDiv", portal.transform, new Vector3(-0.08f, 1.9f, 0f), new Vector3(0.14f, 3.8f, 0.14f), _matAct4Steel, collider: false);
            var glowRoot = new GameObject("Portal_GlowRoot");
            glowRoot.transform.SetParent(portal.transform, false);
            CreateBox("Portal_GlowL", glowRoot.transform, new Vector3(0.02f, 1.9f, -1.02f), new Vector3(0.06f, 3.65f, 1.80f), _matAct4ExitGlow, collider: false, castShadows: false);
            CreateBox("Portal_GlowR", glowRoot.transform, new Vector3(0.02f, 1.9f, 1.02f), new Vector3(0.06f, 3.65f, 1.80f), _matAct4ExitGlow, collider: false, castShadows: false);
            CreateBox("Portal_SignFrame", glowRoot.transform, new Vector3(-1.44f, 4.82f, 0f), new Vector3(0.10f, 0.58f, 3.0f), _matAct4FixtureHousing, collider: false, castShadows: false);
            CreateBox("Portal_SignBar", glowRoot.transform, new Vector3(-1.50f, 4.82f, 0f), new Vector3(0.06f, 0.36f, 2.72f), _matAct4ExitGlow, collider: false, castShadows: false);
            var sealedPanel = CreateBox("Portal_SealedPanel", portal.transform, new Vector3(-0.18f, 2.0f, 0f), new Vector3(0.22f, 4.0f, 4.24f), _matBrickWall, collider: false, castShadows: true);
            sealedPanel.SetActive(false);

            var beaconGo = new GameObject("Portal_Beacon");
            beaconGo.transform.SetParent(portal.transform, false);
            beaconGo.transform.localPosition = new Vector3(-1.2f, 3.6f, 0f);
            beaconGo.transform.localRotation = Quaternion.Euler(18f, -90f, 0f);
            var beacon = beaconGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                beacon, ArtPalette.Act4LightGolden, 28f, 16f, 92f, 52f,
                LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);

            portal.AddComponent<LockedDoorInteractable>().Configure("Exit — Out of Reach");
            var falseExit = ctx.props.gameObject.AddComponent<Floor18FalseExit>();
            falseExit.Configure(
                portal.transform,
                new[]
                {
                    new Vector3(8.0f, 0f, 1.0f),
                    new Vector3(13.5f, 0f, 1.0f),
                    new Vector3(19.0f, 0f, 1.0f),
                    new Vector3(24.5f, 0f, 1.0f),
                    new Vector3(30.0f, 0f, 1.0f),
                    new Vector3(35.0f, 0f, 1.0f),
                    new Vector3(39.2f, 0f, 1.0f),
                    new Vector3(40.8f, 0f, 1.0f)
                },
                glowRoot,
                sealedPanel,
                beacon);

            // Golden-Dawn Sky Dome & Warm Skyline visible through East glass wall!
            AddAct4SkyDomeAndCity(env, "golden", new Vector3(16f, 0f, 1f), innerR: 44f, outerR: 68f, seed: 1818);

            Color gold = ArtPalette.Act4LightGolden;
            Color warm = ArtPalette.Act4LightDaylight;
            // 8 Coffered-Beam Pendant Light Zones lining the 56m grand hall!
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Lobby West", ctx.zones, ctx.switches,
                new[] { new Vector3(-9.5f, 7.6f, 1.0f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(-13.82f, 1.45f, 6.2f), Quaternion.Euler(0f, 90f, 0f), warm, 48f, 16f, 132f, fixtureAttachY: 8.4f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Lobby S1", ctx.zones, ctx.switches,
                new[] { new Vector3(-2.4f, 7.6f, -4.0f), new Vector3(4.8f, 7.6f, -4.0f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(-2.4f, 1.45f, -8.82f), Quaternion.identity, gold, 44f, 16f, 130f, fixtureAttachY: 8.4f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Lobby N1", ctx.zones, ctx.switches,
                new[] { new Vector3(-2.4f, 7.6f, 6.0f), new Vector3(4.8f, 7.6f, 6.0f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(-2.4f, 1.45f, 10.82f), Quaternion.Euler(0f, 180f, 0f), gold, 44f, 16f, 130f, fixtureAttachY: 8.4f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Lobby S2", ctx.zones, ctx.switches,
                new[] { new Vector3(12.0f, 7.6f, -4.0f), new Vector3(19.2f, 7.6f, -4.0f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(16.0f, 1.45f, -8.82f), Quaternion.identity, warm, 44f, 16f, 130f, fixtureAttachY: 8.4f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Lobby N2", ctx.zones, ctx.switches,
                new[] { new Vector3(12.0f, 7.6f, 6.0f), new Vector3(19.2f, 7.6f, 6.0f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(16.0f, 1.45f, 10.82f), Quaternion.Euler(0f, 180f, 0f), warm, 44f, 16f, 130f, fixtureAttachY: 8.4f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Lobby S3", ctx.zones, ctx.switches,
                new[] { new Vector3(26.4f, 7.6f, -4.0f), new Vector3(33.6f, 7.6f, -4.0f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(30.0f, 1.45f, -8.82f), Quaternion.identity, gold, 44f, 16f, 130f, fixtureAttachY: 8.4f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Lobby N3", ctx.zones, ctx.switches,
                new[] { new Vector3(26.4f, 7.6f, 6.0f), new Vector3(33.6f, 7.6f, 6.0f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(30.0f, 1.45f, 10.82f), Quaternion.Euler(0f, 180f, 0f), gold, 44f, 16f, 130f, fixtureAttachY: 8.4f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Lobby East Glass", ctx.zones, ctx.switches,
                new[] { new Vector3(38.0f, 7.6f, 1.0f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(41.82f, 1.45f, 7.8f), Quaternion.Euler(0f, -90f, 0f), gold, 50f, 18f, 135f, fixtureAttachY: 8.4f));

            ctx.allVents.Add(BuildFogVent("FogVent_F18_EastS", ctx.vents, new Vector3(38.0f, 2.25f, -8.84f), Quaternion.identity, wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F18_EastN", ctx.vents, new Vector3(38.0f, 2.25f, 10.84f), Quaternion.Euler(0f, 180f, 0f), wideWarningSignage: true));

            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F18_Elevator", ctx.signs, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            CreateAct4DayShaft(env, "GoldenShaft_01", new Vector3(40f, 7.2f, 1f), new Vector3(14f, 0f, 1f), gold, 32f, 40f, 48f);

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_18.prefab");
        }

        // =========================================================================
        // FLOOR 19 (Act 4 Climax — Option B, Idea #7): FALSE GROUND FLOOR (8 sw)
        // Dramatic Dusk High-Rise Helipad & Winch Penthouse Crown above a glittering
        // metropolis! False 'G' ding -> crack to void -> cables snap -> Freefall!
        // =========================================================================
        private static GameObject BuildAndSaveFloor19Prefab()
        {
            UseAct4Theme(5.5f);
            var ctx = CreateFloorCtx("Floor_19_Layout");
            var env = ctx.env;

            // T-Shaped Rooftop Deck: West Winch Penthouse Apron + Wide Circular/Octagonal Helipad East!
            CreateBox("FloorSlab_Pent", env, new Vector3(-9.12f, -0.15f, -2f), new Vector3(10.0f, 0.3f, 20f), _matAct4FloorDark);
            BuildWestElevatorAnchorWall(env, -12f, 8f, 5.2f, false, _matAct4ConcreteDark);
            BuildAct4Rail(env, "Rail_Pent_S", new Vector3(-14f, 0f, -11.8f), new Vector3(-4.2f, 0f, -11.8f), 0f);
            BuildAct4Rail(env, "Rail_Pent_N", new Vector3(-14f, 0f, 7.8f), new Vector3(-4.2f, 0f, 7.8f), 0f);

            // Exposed Helipad Octagonal Crown (R = 13.5m centered at (8.5, -2.0))
            Vector3 heliC = new Vector3(8.5f, 0f, -2.0f);
            BuildAct4Cylinder("FloorSlab_Helipad", env, new Vector3(heliC.x, -0.15f, heliC.z), 13.5f, 0.3f, Quaternion.identity, _matAct4FloorDark);
            // Crisp painted Helipad circle + giant 'H' decal (raised +0.015m non-overlapping!)
            var padDecal = CreateBox("Deco_HelipadPaint", env, new Vector3(heliC.x, 0.015f, heliC.z), new Vector3(16.0f, 0.012f, 16.0f), _matAct4Helipad, collider: false, castShadows: false);
            // Amber/Red perimeter strobe bollards + safety chain-link rails ringing the rooftop edge!
            for (int i = 0; i < 12; i++)
            {
                float a0 = i * Mathf.PI * 2f / 12f;
                float a1 = (i + 1) * Mathf.PI * 2f / 12f;
                Vector3 p0 = heliC + new Vector3(Mathf.Cos(a0) * 13.2f, 0f, Mathf.Sin(a0) * 13.2f);
                Vector3 p1 = heliC + new Vector3(Mathf.Cos(a1) * 13.2f, 0f, Mathf.Sin(a1) * 13.2f);
                // Leave West mouth open into the Elevator Penthouse apron!
                if (Mathf.Cos((a0 + a1) * 0.5f) > -0.78f)
                    BuildAct4Rail(env, $"Rail_Heli_{i}", p0, p1, 0f, collider: true);
                // Grounded metal bollard housing under every perimeter beacon (no floating cubes!)
                CreateBox($"Deco_HeliBollard_{i}", env, p0 + Vector3.up * 0.22f, new Vector3(0.24f, 0.44f, 0.24f), _matAct4FixtureHousing, collider: false, castShadows: false);
                CreateBox($"Deco_HeliBeacon_{i}", env, p0 + Vector3.up * 0.49f, new Vector3(0.20f, 0.12f, 0.20f),
                    i % 2 == 0 ? _matAct4BeaconAmber : _matAct4BeaconRed, collider: false, castShadows: false);
            }

            // Detailed Elevator Winch Machine House on the West-North corner (foreshadowing cable snap!)
            CreateBox("WinchHouse_Base", env, new Vector3(-8.5f, 0.35f, 3.8f), new Vector3(6.2f, 0.7f, 6.2f), _matAct4ConcreteDark);
            CreateBox("WinchHouse_Body", env, new Vector3(-8.5f, 2.2f, 3.8f), new Vector3(5.6f, 3.0f, 5.6f), _matAct4Steel);
            CreateBox("WinchHouse_Cap", env, new Vector3(-8.5f, 3.82f, 3.8f), new Vector3(6.0f, 0.26f, 6.0f), _matAct4ConcreteDark);
            BuildAct4Cylinder("WinchDrum_A", env, new Vector3(-9.7f, 4.65f, 3.8f), 0.85f, 0.65f, Quaternion.Euler(0f, 0f, 90f), _matAct4Rust);
            BuildAct4Cylinder("WinchDrum_B", env, new Vector3(-7.3f, 4.65f, 3.8f), 0.85f, 0.65f, Quaternion.Euler(0f, 0f, 90f), _matAct4Rust);
            BuildAct4Beam("Deco_SnappedCable_1", env, new Vector3(-9.7f, 4.65f, 3.8f), new Vector3(-9.4f, 16f, 3.4f), 0.06f, _matAct4Steel, false, false);
            BuildAct4Beam("Deco_SnappedCable_2", env, new Vector3(-7.3f, 4.65f, 3.8f), new Vector3(-7.8f, 13f, 4.6f), 0.06f, _matAct4Rust, false, false);
            CreateBox("Deco_WinchBeacon", env, new Vector3(-8.5f, 4.35f, 1.2f), new Vector3(0.45f, 0.45f, 0.45f), _matAct4BeaconRed, collider: false, castShadows: false);

            // Rooftop Water Tower silhouette on steel stilts + HVAC chiller units!
            BuildAct4Cylinder("Deco_WaterTower", env, new Vector3(14.5f, 7.6f, -12.5f), 2.4f, 3.8f, Quaternion.identity, _matAct4Rust, collider: false);
            BuildAct4Cylinder("Deco_WaterRoof", env, new Vector3(14.5f, 10.0f, -12.5f), 2.6f, 1.0f, Quaternion.identity, _matAct4ConcreteDark, collider: false);
            BuildAct4Beam("Deco_WT_Leg1", env, new Vector3(12.8f, 0f, -10.8f), new Vector3(13.2f, 5.7f, -11.2f), 0.2f, _matAct4Steel, false);
            BuildAct4Beam("Deco_WT_Leg2", env, new Vector3(16.2f, 0f, -10.8f), new Vector3(15.8f, 5.7f, -11.2f), 0.2f, _matAct4Steel, false);
            BuildAct4Beam("Deco_WT_Leg3", env, new Vector3(12.8f, 0f, -14.2f), new Vector3(13.2f, 5.7f, -13.8f), 0.2f, _matAct4Steel, false);
            BuildAct4Beam("Deco_WT_Leg4", env, new Vector3(16.2f, 0f, -14.2f), new Vector3(15.8f, 5.7f, -13.8f), 0.2f, _matAct4Steel, false);
            CreateBox("HVAC_1", ctx.props, new Vector3(-8.5f, 0.75f, -9.2f), new Vector3(3.2f, 1.5f, 2.2f), _matAct4Steel);
            CreateBox("HVAC_2", ctx.props, new Vector3(19.0f, 0.75f, 2.0f), new Vector3(2.2f, 1.5f, 3.6f), _matAct4Rust);
            SpawnMannequin("F19_Mannequin_Edge", ctx.props, heliC + new Vector3(11.6f, 0f, 0f), -90f, 1);

            AddAct4SkyDomeAndCity(env, "dusk", heliC, innerR: 40f, outerR: 64f, seed: 1919);

            // Switch posts cleanly bolted around Helipad edge, rotated flush to face inward!
            Color cold = ArtPalette.Act4LightColdSky;
            Color warm = ArtPalette.Act4LightDaylight;
            float[] postAngs = { -110f, -60f, -15f, 35f, 85f };
            for (int i = 0; i < postAngs.Length; i++)
            {
                float a = postAngs[i] * Mathf.Deg2Rad;
                Vector3 pp = heliC + new Vector3(Mathf.Cos(a) * 11.4f, 0f, Mathf.Sin(a) * 11.4f);
                Vector3 inward = (heliC - pp).normalized;
                Quaternion inRot = Quaternion.LookRotation(inward, Vector3.up);
                BuildAct4SwitchPost(ctx.props, $"Post_Heli_{i}", pp, 1.95f, inRot);
                ctx.allSwitches.Add(BuildAct4ZoneAndSwitch($"Helipad Sector {i + 1}", ctx.zones, ctx.switches,
                    new[] { pp + inward * 1.4f + Vector3.up * 4.4f },
                    Act4MountStyle.LightPole, 0f, pp + inward * 0.15f + Vector3.up * 1.45f, inRot,
                    i % 2 == 0 ? cold : warm, 34f, 16f));
            }
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Penthouse South", ctx.zones, ctx.switches,
                new[] { new Vector3(-8.5f, 4.4f, -6.5f) },
                Act4MountStyle.LightPole, 0f, new Vector3(-8.5f, 1.45f, -8.06f), Quaternion.identity, warm, 28f, 14f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Winch Face", ctx.zones, ctx.switches,
                new[] { new Vector3(-5.6f, 3.0f, 3.8f) },
                Act4MountStyle.WallSconce, 0f, new Vector3(-5.66f, 1.45f, 3.8f), Quaternion.Euler(0f, 90f, 0f), cold, 28f, 14f, 120f, wallMountNormal: Vector3.right));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("West Wall", ctx.zones, ctx.switches,
                new[] { new Vector3(-13.7f, 3.0f, 3.5f) },
                Act4MountStyle.WallSconce, 0f, new Vector3(-13.82f, 1.45f, 1.2f), Quaternion.Euler(0f, 90f, 0f), warm, 26f, 14f, 120f, wallMountNormal: Vector3.right));

            ctx.allVents.Add(BuildFogVent("FogVent_F19_Winch", ctx.vents, new Vector3(-8.5f, 2.25f, 0.96f), Quaternion.Euler(0f, 180f, 0f), wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F19_HVAC", ctx.vents, new Vector3(17.86f, 1.15f, 2.0f), Quaternion.Euler(0f, -90f, 0f), wideWarningSignage: true));

            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F19_Elevator", ctx.signs, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_19.prefab");
        }
    }
}

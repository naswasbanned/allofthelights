using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Completely bespoke, dramatically varied floor builders for Act 4 ("The Reveal", Floors 14â€“19):
    ///   - Zero reused 28x22 box shells! Every floor has its own footprint, silhouette, height, sky mood & landmarks.
    ///   - Zero floating ceiling fluorescent panels hung from empty sky! Uses real grounded Light Poles, Wall Sconces, and Truss-mounted High-Bay Pendants.
    ///   - Procedural sky gradients (Day, Golden Dawn, Storm Dusk), lit-window skyscraper facade texture, industrial steel grating, mottled moss & hazard stripes.
    ///   - Strictly obeys AGENTS.md Patches #1â€“#5 (TwoSided structural shadow casters, glass shadow Off, unscaled Spot parents, tight thin-wall biases, ArtPalette colors).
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
                ArtPalette.Hex("#4A749E"), ArtPalette.Hex("#8BA9BF"), ArtPalette.Hex("#C6D1D6"), ArtPalette.Hex("#C6D1D6"));
            var skyGoldenTex = GenerateSkyGradientTex("Act4_SkyGolden_Grad.png",
                ArtPalette.Hex("#315482"), ArtPalette.Hex("#9EA6B2"), ArtPalette.Hex("#F7C888"), ArtPalette.Hex("#AE8868"));
            var skyDuskTex = GenerateSkyGradientTex("Act4_SkyDusk_Grad.png",
                ArtPalette.Hex("#070D1B"), ArtPalette.Hex("#162847"), ArtPalette.Hex("#4A3F4A"), ArtPalette.Hex("#3C3542"), stars: true);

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
            // Concrete033 is already damp dark slate â€” keep tint bright (#C4CCD0) so shadows reveal real concrete detail instead of pure black!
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
            // Matte painted industrial hazard yellow (metallic = 0 so sky blue never tints the yellow crane!)
            _matAct4CraneYellow = CreateOrUpdateMat($"{MatDir}/Mat_Act4_CraneYellow.mat", urpLit, ArtPalette.Hex("#E8B222"), 0.14f, 0.0f, matteDiffuse: true);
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
                float h = isDusk ? (106f + (float)rng.NextDouble() * 36f) : (116f + (float)rng.NextDouble() * 48f);
                float baseY = -110f; // Deep plunge straight into the cloud sea (zero floating cut-off bottoms!)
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
                float h = isDusk ? (116f + (float)rng.NextDouble() * 40f) : (132f + (float)rng.NextDouble() * 58f);
                float baseY = -116f; // Deep plunge straight into the cloud sea!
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

        private static LightZone BuildAct4LightZoneOnly(
            string zoneName,
            Transform zonesParent,
            Vector3[] lightPositions,
            Act4MountStyle mountStyle,
            float baseFloorY,
            Color lightColor,
            float intensity,
            float range,
            float spotAngle = 140f,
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
                Vector3 lightOrigin = lp + Vector3.down * 0.22f;
                Quaternion lightRot = Quaternion.Euler(90f, 0f, 0f);
                float effectiveSpotAngle = spotAngle;
                float innerRatio = 0.30f; // Smooth natural penumbra instead of crisp harsh ring!

                if (mountStyle == Act4MountStyle.LightPole)
                {
                    // Blender-authored curved gooseneck cobra-head streetlamp!
                    // Housing/mast/base disable shadow casting so the lamp NEVER projects a black square underneath itself.
                    if (_mdlCobraLamp != null)
                    {
                        float poleScale = Mathf.Clamp((lp.y - baseFloorY) / 5.32f, 0.85f, 1.30f);
                        var lampGo = SpawnAct4Model(_mdlCobraLamp, $"CobraLamp_{i + 1}", zoneGo.transform, new Vector3(lp.x, baseFloorY, lp.z), Quaternion.identity, uniformScale: poleScale, collider: false, castShadows: false);
                        // Small base anchor collider so player can't walk through pole base
                        var bc = lampGo != null ? lampGo.AddComponent<BoxCollider>() : null;
                        if (bc != null) { bc.center = new Vector3(0f, 1.2f, 0f); bc.size = new Vector3(0.36f, 2.4f, 0.36f); }
                        // Dedicated underside lens box so LightZone toggles emission on the lens ONLY (never glowing the steel pole!)
                        lensGo = CreateBox($"Fixture_{i + 1}", zoneGo.transform, new Vector3(lp.x, baseFloorY + 5.29f * poleScale, lp.z + 1.18f * poleScale), new Vector3(0.28f * poleScale, 0.03f, 0.56f * poleScale), _matAct4FixtureLens, collider: false, castShadows: false);
                        lightOrigin = new Vector3(lp.x, baseFloorY + 5.02f * poleScale, lp.z + 1.16f * poleScale);
                    }
                    else
                    {
                        float poleH = Mathf.Max(1.0f, lp.y - baseFloorY);
                        CreateBox($"PoleBase_{i + 1}", zoneGo.transform, new Vector3(lp.x, baseFloorY + 0.12f, lp.z), new Vector3(0.44f, 0.24f, 0.44f), _matAct4ConcreteDark, collider: true, castShadows: false);
                        CreateBox($"PoleMast_{i + 1}", zoneGo.transform, new Vector3(lp.x, baseFloorY + poleH * 0.5f, lp.z), new Vector3(0.11f, poleH, 0.11f), _matAct4Steel, collider: false, castShadows: false);
                        lensGo = CreateBox($"Fixture_{i + 1}", zoneGo.transform, new Vector3(lp.x, lp.y - 0.02f, lp.z), new Vector3(0.72f, 0.04f, 0.34f), _matAct4FixtureLens, collider: false, castShadows: false);
                        lightOrigin = lp + Vector3.down * 0.24f;
                    }
                    effectiveSpotAngle = Mathf.Max(spotAngle, 144f);
                    innerRatio = 0.28f;
                }
                else if (mountStyle == Act4MountStyle.WallSconce)
                {
                    Vector3 nrm = (wallMountNormal ?? Vector3.right).normalized;
                    Quaternion faceRot = Quaternion.LookRotation(nrm, Vector3.up);
                    var sconce = new GameObject($"SconceMount_{i + 1}");
                    sconce.transform.SetParent(zoneGo.transform, false);
                    sconce.transform.position = lp;
                    sconce.transform.rotation = faceRot;
                    CreateBox("Backplate", sconce.transform, new Vector3(0f, 0f, 0.04f), new Vector3(0.56f, 0.24f, 0.08f), _matAct4FixtureHousing, collider: false, castShadows: false);
                    CreateBox("Cage", sconce.transform, new Vector3(0f, 0.08f, 0.14f), new Vector3(0.58f, 0.06f, 0.22f), _matAct4FixtureHousing, collider: false, castShadows: false);
                    lensGo = CreateBox($"Fixture_{i + 1}", sconce.transform, new Vector3(0f, 0.0f, 0.13f), new Vector3(0.46f, 0.14f, 0.12f), _matAct4FixtureLens, collider: false, castShadows: false);
                    lightOrigin = lp + nrm * 0.28f + Vector3.down * 0.08f;
                    lightRot = Quaternion.LookRotation((nrm * 0.65f + Vector3.down * 0.76f).normalized);
                    effectiveSpotAngle = Mathf.Max(spotAngle, 134f);
                    innerRatio = 0.32f;
                }
                else // HighBayPendant â€” physically suspended from real indoor truss/ceiling attachY
                {
                    if (fixtureAttachY > lp.y + 0.12f)
                    {
                        float rodLen = fixtureAttachY - lp.y;
                        CreateBox($"PendantRod_{i + 1}", zoneGo.transform, new Vector3(lp.x, lp.y + rodLen * 0.5f, lp.z), new Vector3(0.06f, rodLen, 0.06f), _matAct4Steel, collider: false, castShadows: false);
                    }
                    CreateBox($"HighBayHood_{i + 1}", zoneGo.transform, lp + new Vector3(0f, 0.10f, 0f), new Vector3(1.15f, 0.18f, 0.90f), _matAct4FixtureHousing, collider: false, castShadows: false);
                    lensGo = CreateBox($"Fixture_{i + 1}", zoneGo.transform, lp + new Vector3(0f, -0.02f, 0f), new Vector3(0.95f, 0.05f, 0.70f), _matAct4FixtureLens, collider: false, castShadows: false);
                    innerRatio = 0.34f;
                }

                if (lensGo != null) fixtures.Add(lensGo.GetComponent<Renderer>());

                var lGo = new GameObject($"Light_{i + 1}");
                lGo.transform.SetParent(zoneGo.transform, false); // Unscaled (1,1,1) parent!
                lGo.transform.localPosition = lightOrigin;
                lGo.transform.localRotation = lightRot;
                var l = lGo.AddComponent<Light>();
                LightingStandards.ApplyZeroLeakSpot(
                    l, lightColor, intensity, range, effectiveSpotAngle, effectiveSpotAngle * innerRatio,
                    LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
                lights.Add(l);
            }

            var zone = zoneGo.AddComponent<LightZone>();
            zone.Configure(zoneName, lights, fixtures);
            return zone;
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
            float spotAngle = 140f,
            float fixtureAttachY = 0f,
            Vector3? wallMountNormal = null)
        {
            var zone = BuildAct4LightZoneOnly(zoneName, zonesParent, lightPositions, mountStyle, baseFloorY, lightColor, intensity, range, spotAngle, fixtureAttachY, wallMountNormal);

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

        /// <summary>
        /// Strictly mounts a solid steel switch post so its front face faces outwardNormal,
        /// returning the exact Patch #6 flush switch coordinate (postHalfDepth=0.14 + 0.060 = 0.200m).
        /// Guaranteed zero embedding and zero floating at ANY rotation angle!
        /// </summary>
        private static (Vector3 swPos, Quaternion swRot) BuildFlushSwitchPost(Transform parent, string name, Vector3 basePos, Vector3 outwardNormal, float height = 1.95f)
        {
            Vector3 n = new Vector3(outwardNormal.x, 0f, outwardNormal.z).normalized;
            if (n.sqrMagnitude < 0.01f) n = Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(n, Vector3.up);

            var postRoot = new GameObject(name + "_Root");
            postRoot.transform.SetParent(parent, false);
            postRoot.transform.position = basePos;
            postRoot.transform.rotation = rot;

            // Steel post depth = 0.28m (half = 0.140m), wide face = 0.56m facing local +Z
            CreateBox(name, postRoot.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.56f, height, 0.28f), _matAct4Steel);
            CreateBox(name + "_Base", postRoot.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.74f, 0.16f, 0.44f), _matAct4ConcreteDark, collider: false);

            Vector3 swPos = basePos + n * (0.140f + 0.060f) + Vector3.up * 1.45f;
            return (swPos, rot);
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

        /// <summary>
        /// Minimalist standalone 3.25m-tall Elevator + Stairs Core Pylon for open-air Act 4 floors!
        /// Replaces huge enclosing 6m-16m walls & ceilings so stepping off the lift immediately shocks the player with open sky.
        /// </summary>
        private static void BuildStandaloneElevatorCore(Transform env, Material wallMat, float zFloorMin, float zFloorMax, bool railOpenWestEdge = true)
        {
            const float coreH = 3.20f;
            float prevH = _activeWallH;
            _activeWallH = coreH;
            CreateBox("Wall_West_PylonS", env, new Vector3(-14f, coreH * 0.5f, -7.24f), new Vector3(WallT, coreH, 0.48f), wallMat);
            CreateBox("Wall_West_Mid", env, new Vector3(-14f, coreH * 0.5f, -4.40f), new Vector3(WallT, coreH, 1.24f), wallMat);
            CreateBox("Wall_West_PylonN", env, new Vector3(-14f, coreH * 0.5f, -2.16f), new Vector3(WallT, coreH, 0.48f), wallMat);
            CreateBox("Header_Elevator", env, new Vector3(-14f, 2.80f, -6.0f), new Vector3(WallT - 0.008f, 0.80f, 2.04f), wallMat);
            CreateBox("Header_Stairs", env, new Vector3(-14f, 2.75f, -3.1f), new Vector3(WallT - 0.008f, 0.90f, 1.44f), wallMat);
            CreateBox("PylonCap_Top", env, new Vector3(-14f, coreH + 0.06f, -4.70f), new Vector3(0.40f, 0.12f, 5.68f), _matAct4Steel, collider: false);
            BuildLockedExitStairs(env);
            if (railOpenWestEdge)
            {
                if (zFloorMin < -7.65f)
                    BuildAct4Rail(env, "Rail_West_S", new Vector3(-13.95f, 0f, zFloorMin + 0.2f), new Vector3(-13.95f, 0f, -7.48f), 0f);
                if (zFloorMax > -1.75f)
                    BuildAct4Rail(env, "Rail_West_N", new Vector3(-13.95f, 0f, -1.92f), new Vector3(-13.95f, 0f, zFloorMax - 0.2f), 0f);
            }
            _activeWallH = prevH;
        }

        // =========================================================================
        // FLOOR 14 (Act 4 Opener — Option A): THE GREAT REVEAL (72m x 56m, 3 sw)
        // Standalone elevator pylon opens DIRECTLY into a vast, windswept,
        // sunlit overgrown canyon atrium & long 26m reflecting canal!
        // Lift starts CLOSED (jammed from F13) & slides OPEN on final switch (3/3).
        // =========================================================================
        private static GameObject BuildAndSaveFloor14Prefab()
        {
            UseAct4Theme(10.0f);
            var ctx = CreateFloorCtx("Floor_14_Layout");
            var env = ctx.env;

            // Colossal 72.12m x 56m slab (X = -14.12..+58, Z = -26..+30)
            CreateBox("FloorSlab", env, new Vector3(21.94f, -0.1f, 2f), new Vector3(72.12f, 0.2f, 56f), _matAct4Floor);
            BuildStandaloneElevatorCore(env, _matAct4Concrete, -26f, 30f, railOpenWestEdge: true);
            CreateBox("Deco_BrokenChunk_1", ctx.props, new Vector3(-3.6f, 0.22f, -4.4f), new Vector3(1.2f, 0.44f, 1.0f), _matAct4ConcreteDark);
            CreateBox("Deco_BrokenChunk_2", ctx.props, new Vector3(-2.6f, 0.16f, -9.8f), new Vector3(1.0f, 0.32f, 1.4f), _matAct4Concrete);

            // Huge canyon perimeter walls (high N/S ruins, low East parapet overlooking open city skyline!)
            CreateWallSegment("Wall_South_Canyon", env, -14.125f, 58.125f, -26f, true, wallOverride: _matAct4Concrete);
            CreateWallSegment("Wall_North_Canyon", env, -14.125f, 58.125f, 30f, true, wallOverride: _matAct4Concrete);
            CreateBox("Wall_East_Overlook", env, new Vector3(58f, 0.30f, 2f), new Vector3(WallT, 0.60f, 56f), _matAct4ConcreteDark);
            BuildAct4Rail(env, "Rail_East_Overlook", new Vector3(57.9f, 0f, -25.6f), new Vector3(57.9f, 0f, 29.6f), 0.60f, collider: true);

            // Far distant ruined mezzanine terraces anchored flush into canyon perimeter walls + grounded steel columns
            CreateBox("Deco_Mezz_N", env, new Vector3(18f, 7.2f, 25.95f), new Vector3(46f, 0.42f, 8.1f), _matAct4ConcreteDark, collider: false, castShadows: true);
            CreateBox("Deco_Mezz_S", env, new Vector3(18f, 7.2f, -21.95f), new Vector3(46f, 0.42f, 8.1f), _matAct4ConcreteDark, collider: false, castShadows: true);
            float[] mezzColXs = { -3f, 18f, 39f };
            for (int mc = 0; mc < mezzColXs.Length; mc++)
            {
                CreateBox($"Deco_Mezz_N_Col_{mc}", env, new Vector3(mezzColXs[mc], 3.5f, 22.4f), new Vector3(0.45f, 7.0f, 0.45f), _matAct4Steel, collider: true, castShadows: true);
                CreateBox($"Deco_Mezz_S_Col_{mc}", env, new Vector3(mezzColXs[mc], 3.5f, -18.4f), new Vector3(0.45f, 7.0f, 0.45f), _matAct4Steel, collider: true, castShadows: true);
            }

            // Monumental mossy colonnade columns spaced WIDE apart for liminal breathability!
            Vector3[] colPos =
            {
                new Vector3(4f, 0f, 18f), new Vector3(24f, 0f, 18f), new Vector3(44f, 0f, 18f),
                new Vector3(4f, 0f, -14f), new Vector3(24f, 0f, -14f), new Vector3(44f, 0f, -14f)
            };
            for (int c = 0; c < colPos.Length; c++)
            {
                BuildAct4MossColumn(env, $"Col_Atrium_{c}", colPos[c], 10.0f, 2.1f, mossy: false);
                if (_mdlVineCurtain != null)
                {
                    SpawnAct4Model(_mdlVineCurtain, $"Deco_VineCol_{c}_A", env, colPos[c] + new Vector3(0f, 9.8f, -1.08f), Quaternion.identity, 1.0f, collider: false, castShadows: false);
                    SpawnAct4Model(_mdlVineCurtain, $"Deco_VineCol_{c}_B", env, colPos[c] + new Vector3(-1.08f, 9.6f, 0f), Quaternion.Euler(0f, 90f, 0f), 0.85f, collider: false, castShadows: false);
                }
            }

            // Large-scale Exit-Room-style repeating Abyss Atrium Shaft wrapping cleanly OUTSIDE the canyon overlook!
            BuildLargeExitStyleAbyssShaft(env, "Act4_AbyssShaft_F14", new Vector3(26f, 0f, 2f), innerW: 92f, innerD: 74f, topY: -2.0f, tiers: 24, isDusk: false);
            BuildAbyssHazeLayers(env, new Vector3(26f, 0f, 2f), 280f, 280f, isDusk: false);
            var lb1 = CreateBox("Deco_LowerBridge_1", env, new Vector3(72f, -20f, 2f), new Vector3(24f, 0.7f, 4.2f), _matAct4ConcreteDark, collider: false, castShadows: false);
            lb1.SetActive(false); // Disabled (not deleted): detached abyss filler
            var lb2 = CreateBox("Deco_LowerBridge_2", env, new Vector3(72f, -36f, -10f), new Vector3(24f, 0.7f, 4.2f), _matAct4ConcreteDark, collider: false, castShadows: false);
            lb2.SetActive(false); // Disabled (not deleted): detached abyss filler

            // Giant fallen girder resting cleanly from plaza floor onto front edge of Deco_Mezz_N
            BuildAct4Beam("Deco_FallenGirder", env, new Vector3(38.0f, 0.25f, 22.0f), new Vector3(26.5f, 7.22f, 22.1f), 0.90f, _matAct4ConcreteDark, collider: true, castShadows: true);

            // Long 26m central reflecting canal & sleek concrete monolith walkbridge (X = 6..32, Z = -6..+9.6)
            CreateBox("Court_Curb_N", env, new Vector3(19f, 0.22f, 9.8f), new Vector3(26.8f, 0.44f, 0.50f), _matAct4ConcreteWarm);
            CreateBox("Court_Curb_S", env, new Vector3(19f, 0.22f, -6.2f), new Vector3(26.8f, 0.44f, 0.50f), _matAct4ConcreteWarm);
            CreateBox("Court_Curb_W", env, new Vector3(5.8f, 0.22f, 1.8f), new Vector3(0.50f, 0.44f, 15.6f), _matAct4ConcreteWarm);
            CreateBox("Court_Curb_E", env, new Vector3(32.2f, 0.22f, 1.8f), new Vector3(0.50f, 0.44f, 15.6f), _matAct4ConcreteWarm);
            CreateBox("Court_Pool", env, new Vector3(19f, 0.04f, 1.8f), new Vector3(26.0f, 0.06f, 15.4f), _matAct4Water, collider: false, castShadows: false);
            CreateBox("Court_WalkBridge", env, new Vector3(19f, 0.24f, 1.8f), new Vector3(27.2f, 0.14f, 3.6f), _matAct4ConcreteWarm);

            // Broad quiet overgrown moss patches scattered across the huge stone plaza
            CreateBox("Court_MossBed_N", ctx.props, new Vector3(14.0f, 0.09f, 6.8f), new Vector3(7.4f, 0.08f, 3.8f), _matAct4Moss, collider: false, castShadows: false);
            CreateBox("Court_MossBed_S", ctx.props, new Vector3(24.0f, 0.09f, -3.2f), new Vector3(6.8f, 0.08f, 3.4f), _matAct4MossDark, collider: false, castShadows: false);
            CreateBox("Moss_Floor_1", ctx.props, new Vector3(41.0f, 0.015f, -9.0f), new Vector3(11.0f, 0.02f, 7.5f), _matAct4Moss, collider: false, castShadows: false);
            CreateBox("Moss_Floor_2", ctx.props, new Vector3(10.0f, 0.015f, 22.0f), new Vector3(14.0f, 0.02f, 6.0f), _matAct4MossDark, collider: false, castShadows: false);
            CreateBox("Moss_Floor_3", ctx.props, new Vector3(44.0f, 0.015f, 12.0f), new Vector3(9.0f, 0.02f, 10.0f), _matAct4Moss, collider: false, castShadows: false);

            // Sparse lone office traces spilled across the huge sunlit emptiness
            SpawnWorkstation("F14_RuinedDesk_1", ctx.props, new Vector3(0.5f, 0f, 7.5f), 112f, withChair: true, includeTower: false);
            SpawnWorkstation("F14_RuinedDesk_2", ctx.props, new Vector3(46.0f, 0f, -2.5f), -75f, withChair: true, includeTower: true);
            SpawnMannequin("F14_Mannequin_Overlook", ctx.props, new Vector3(55.5f, 0f, 6.5f), -90f, 0);

            AddAct4SkyDomeAndCity(env, "day", new Vector3(22f, 0f, 2f), innerR: 88f, outerR: 124f, seed: 1414);

            var spawnGo = new GameObject("SpawnPoint_Floor14").transform;
            spawnGo.SetParent(ctx.root.transform, false);
            spawnGo.localPosition = new Vector3(-12.2f, 0.05f, -3.1f);
            spawnGo.localRotation = Quaternion.Euler(0f, 90f, 0f);
            ctx.spawn = spawnGo;

            // ONLY 3 far-flung outdoor Standing Switches with pulsing green floor rings (NO exit signs in Act 4!)
            // Outdoor sunlit floor: ZERO fog vents, daylight persists bright when lamps flip OFF.
            Color warm = ArtPalette.Act4LightDaylight;
            Color cool = ArtPalette.Act4LightColdSky;
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("West Plaza", ctx.zones, ctx.switches,
                new[] { new Vector3(-7.0f, 5.2f, -6.5f) },
                Act4MountStyle.LightPole, 0f, new Vector3(-6.2f, 0f, -9.8f), -90f,
                warm, 52f, 24f, 142f));
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("Canal Monolith", ctx.zones, ctx.switches,
                new[] { new Vector3(10.0f, 5.4f, 3.25f), new Vector3(28.0f, 5.4f, 0.35f) },
                Act4MountStyle.LightPole, 0.31f, new Vector3(19.0f, 0.31f, 1.8f), -90f,
                warm, 58f, 26f, 142f));
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("East Overlook", ctx.zones, ctx.switches,
                new[] { new Vector3(46.0f, 5.8f, -10.0f), new Vector3(46.0f, 5.8f, 14.0f) },
                Act4MountStyle.LightPole, 0f, new Vector3(52.5f, 0f, 2.0f), -90f,
                cool, 62f, 28f, 142f));

            CreateAct4DayShaft(env, "DayShaft_F14_01", new Vector3(48f, 34f, 18f), new Vector3(16f, 0f, 2f), ArtPalette.Act4SunbeamWarm, 45f, 68f, 44f);
            CreateAct4DayShaft(env, "DayShaft_F14_02", new Vector3(36f, 32f, -16f), new Vector3(8f, 0f, -2f), ArtPalette.Act4LightColdSky, 32f, 58f, 44f);

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_14.prefab");
        }

        // =========================================================================
        // FLOOR 15 (Act 4 — Option C): SHATTERED OBSERVATORY (52m Rotunda, 4 sw)
        // Cathedral-scale octagonal glass rotunda linked by an 11m sky-neck,
        // sweeping steel arch ribs rising 28m to a brass oculus, gigantic telescope!
        // =========================================================================
        private static GameObject BuildAndSaveFloor15Prefab()
        {
            UseAct4Theme(16.0f);
            var ctx = CreateFloorCtx("Floor_15_Layout");
            var env = ctx.env;

            Vector3 rotC = new Vector3(20.0f, 0f, 1.0f);
            float R = 26.0f;

            // Open-air West Sky-Neck Approach (standalone 3.2m Elevator Core Pylon -> instant open sky & telescope reveal!)
            // Offset -4mm vertically so zero Z-fighting where Vestibule meets the seamless Blender Rotunda Ring Floor!
            CreateBox("FloorSlab_Vest", env, new Vector3(-10.06f, -0.104f, -0.5f), new Vector3(8.12f, 0.2f, 16.0f), _matAct4Floor);
            BuildStandaloneElevatorCore(env, _matAct4Concrete, -8.5f, 7.5f, railOpenWestEdge: true);
            BuildAct4Rail(env, "Rail_Vest_S", new Vector3(-13.95f, 0f, -8.3f), new Vector3(-5.9f, 0f, -8.3f), 0f);
            BuildAct4Rail(env, "Rail_Vest_N", new Vector3(-13.95f, 0f,  7.3f), new Vector3(-5.9f, 0f,  7.3f), 0f);

            // Single spotless non-overlapping Blender hollow 16-sided ring floor (r=7.15..26.25, exact top Y=0.000m!)
            if (_mdlRotundaRingFloor != null)
            {
                SpawnAct4Model(_mdlRotundaRingFloor, "FloorSlab_RotundaRing", env, rotC, Quaternion.identity, 1.0f, collider: true, castShadows: true, convexCollider: false);
            }

            // Two grand concentric brass celestial rings (+0.012m non-overlapping!)
            for (int rIdx = 0; rIdx < 2; rIdx++)
            {
                float ringR = rIdx == 0 ? 12.5f : 20.5f;
                for (int i = 0; i < 24; i++)
                {
                    float a0 = i * Mathf.PI * 2f / 24f;
                    float a1 = (i + 1) * Mathf.PI * 2f / 24f;
                    BuildAct4Beam($"Deco_BrassRing_{rIdx}_{i}", env,
                        rotC + new Vector3(Mathf.Cos(a0) * ringR, 0.022f, Mathf.Sin(a0) * ringR),
                        rotC + new Vector3(Mathf.Cos(a1) * ringR, 0.022f, Mathf.Sin(a1) * ringR), 0.18f, _matAct4Brass, false, false);
                }
            }

            // 8 Towering Octagonal Curtain Bays + Arched Steel Ribs converging on Y=28m Brass Oculus!
            Vector3 oculus = rotC + new Vector3(0f, 28.0f, 0f);
            Vector3[] verts = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45f + 22.5f) * Mathf.Deg2Rad;
                verts[i] = rotC + new Vector3(Mathf.Cos(a) * (R - 0.45f), 0f, Mathf.Sin(a) * (R - 0.45f));
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 a = verts[i];
                Vector3 b = verts[(i + 1) % 8];
                Vector3 mid = (a + b) * 0.5f;
                float len = Vector3.Distance(a, b);
                Quaternion rot = Quaternion.LookRotation((b - a).normalized, Vector3.up);
                Vector3 pierInward = (rotC - a).normalized;

                // Side 3 (157.5° -> 202.5°, pure West face!) opens into the Sky-Neck vestibule!
                if (i == 3) continue;

                var baseW = CreateBox($"Wall_RotBase_{i}", env, new Vector3(mid.x, 0.24f, mid.z), new Vector3(0.36f, 0.48f, len + 0.55f), _matAct4ConcreteDark);
                baseW.transform.rotation = rot;

                // Shatter bays 1 & 6 open to the wind with steel lintels supporting draped Blender vines!
                if (i == 1 || i == 6)
                {
                    BuildAct4Rail(env, $"Rail_ShatterBay_{i}", a, b, 0.48f, collider: true);
                    BuildAct4Beam($"Deco_LintelBay_{i}", env, a + Vector3.up * 14.8f, b + Vector3.up * 14.8f, 0.42f, _matAct4Steel, false, true);
                    if (_mdlVineCurtain != null)
                        SpawnAct4Model(_mdlVineCurtain, $"Deco_VineBay_{i}", env, new Vector3(mid.x, 14.7f, mid.z), rot * Quaternion.Euler(0f, 90f, 0f), 1.45f, collider: false, castShadows: false);
                    else
                        CreateBox($"Deco_VineBay_{i}_A", env, new Vector3(mid.x, 12.2f, mid.z), new Vector3(0.22f, 5.2f, 2.8f), _matAct4Moss, collider: false, castShadows: false).transform.rotation = rot;
                }
                else
                {
                    var pane = CreateBox($"Rotunda_Glass_{i}", env, new Vector3(mid.x, 8.2f, mid.z), new Vector3(0.08f, 13.8f, len - 0.8f), _matAct4DomeGlass, collider: true, castShadows: false);
                    pane.transform.rotation = rot;
                    var transom = CreateBox($"Deco_Transom_{i}", env, new Vector3(mid.x, 7.6f, mid.z), new Vector3(0.22f, 0.22f, len), _matAct4Steel, collider: false, castShadows: true);
                    transom.transform.rotation = rot;
                }

                // Oriented heavy buttress pier facing rotC squarely so switches mount 100% flush!
                var pier = CreateBox($"Pier_Rot_{i}", env, new Vector3(a.x, 7.6f, a.z), new Vector3(1.20f, 15.2f, 1.20f), _matAct4Concrete);
                pier.transform.rotation = Quaternion.LookRotation(pierInward, Vector3.up);

                Vector3 archMid = Vector3.Lerp(a + Vector3.up * 15.0f, oculus, 0.45f) + Vector3.up * 3.2f;
                Vector3 ocuPt = oculus + new Vector3(Mathf.Cos((i * 45f + 22.5f) * Mathf.Deg2Rad), 0f, Mathf.Sin((i * 45f + 22.5f) * Mathf.Deg2Rad)) * 3.6f;
                Vector3 ocuNext = oculus + new Vector3(Mathf.Cos(((i + 1) * 45f + 22.5f) * Mathf.Deg2Rad), 0f, Mathf.Sin(((i + 1) * 45f + 22.5f) * Mathf.Deg2Rad)) * 3.6f;
                BuildAct4Beam($"Deco_ArchLow_{i}", env, a + Vector3.up * 15.0f, archMid, 0.44f, _matAct4Steel, false, true);
                BuildAct4Beam($"Deco_ArchHigh_{i}", env, archMid, ocuPt, 0.36f, _matAct4Steel, false, true);
                BuildAct4Beam($"Deco_OculusSeg_{i}", env, ocuPt, ocuNext, 0.32f, _matAct4Brass, false, true);
            }

            // Telescope solid support pad replacing disabled Abyss_ObservatoryWell (-8mm offset so zero Z-fighting with RotundaRingFloor!)
            if (_mdlAbyssWell != null)
            {
                var wellGo = SpawnAct4Model(_mdlAbyssWell, "Abyss_ObservatoryWell", env, rotC, Quaternion.identity, 1.0f, collider: false, castShadows: false);
                if (wellGo != null) wellGo.SetActive(false); // Disabled (not deleted)
            }
            else
            {
                var pitGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pitGo.name = "Pit_DarkWell";
                pitGo.transform.SetParent(env, false);
                pitGo.SetActive(false);
            }
            BuildAct4Cylinder("FloorSlab_TelescopePad", env, rotC + new Vector3(0f, -0.158f, 0f), 7.35f, 0.30f, Quaternion.identity, _matAct4FloorDark, collider: true, castShadows: true);
            for (int i = 0; i < 8; i++)
            {
                float a0 = i * Mathf.PI * 2f / 8f;
                float a1 = (i + 1) * Mathf.PI * 2f / 8f;
                Vector3 p0 = rotC + new Vector3(Mathf.Cos(a0) * 7.2f, 0f, Mathf.Sin(a0) * 7.2f);
                Vector3 p1 = rotC + new Vector3(Mathf.Cos(a1) * 7.2f, 0f, Mathf.Sin(a1) * 7.2f);
                Vector3 pm = (p0 + p1) * 0.5f;
                var w = CreateBox($"Pit_Wall_{i}", env, new Vector3(pm.x, 0.58f, pm.z), new Vector3(0.36f, 1.16f, Vector3.Distance(p0, p1) + 0.18f), _matAct4ConcreteDark);
                w.transform.rotation = Quaternion.LookRotation((p1 - p0).normalized);
                CreateBox($"Deco_PitCap_{i}", env, new Vector3(pm.x, 1.19f, pm.z), new Vector3(0.42f, 0.08f, Vector3.Distance(p0, p1) + 0.24f), _matAct4Brass, collider: false, castShadows: false).transform.rotation = w.transform.rotation;
            }
            if (_mdlTelescope != null)
            {
                SpawnAct4Model(_mdlTelescope, "Tele_BlenderHero", env, rotC, Quaternion.Euler(0f, -20f, 0f), 1.08f, collider: true, castShadows: true, convexCollider: false);
            }
            else
            {
                BuildAct4Cylinder("Tele_Base", env, rotC + new Vector3(0f, 1.6f, 0f), 2.4f, 3.2f, Quaternion.identity, _matAct4Concrete);
            }
            // Large-scale Exit-Room-style Abyss Atrium Shaft + dense cloud sea far below the shattered bays!
            BuildLargeExitStyleAbyssShaft(env, "Act4_AbyssShaft_F15", rotC, innerW: 72f, innerD: 72f, topY: -2.0f, tiers: 22, isDusk: false);
            BuildAbyssHazeLayers(env, rotC, 260f, 260f, isDusk: false);

            SpawnMannequin("F15_Mannequin_East", ctx.props, rotC + new Vector3(21.5f, 0f, 0f), 90f, 1);
            SpawnMannequin("F15_Mannequin_North", ctx.props, rotC + new Vector3(0f, 0f, 20.0f), 0f, 2);

            AddAct4SkyDomeAndCity(env, "day", rotC, innerR: 60f, outerR: 92f, seed: 1515);

            // Align North skyline towers (04 & 03) outside open Shatter Bay #1 to perch Act4_GiantWatcher!
            var envNodes = env.GetComponentsInChildren<Transform>(true);
            var t04 = System.Array.Find(envNodes, t => t.name == "Deco_CityNear_04");
            if (t04 != null)
            {
                Vector3 delta04 = new Vector3(13.5f - t04.position.x, 0f, 63.6f - t04.position.z);
                foreach (var pn in new[] { "Deco_CityNear_04", "Deco_CityCrown_04", "Deco_CitySpire_04", "Deco_CityBeacon_04" })
                {
                    var pt = System.Array.Find(envNodes, t => t.name == pn);
                    if (pt != null) pt.position += delta04;
                }
            }
            var t03 = System.Array.Find(envNodes, t => t.name == "Deco_CityNear_03");
            if (t03 != null)
            {
                Vector3 delta03 = new Vector3(39.9f - t03.position.x, 0f, 62.7f - t03.position.z);
                foreach (var pn in new[] { "Deco_CityNear_03", "Deco_CityCrown_03", "Deco_CitySpire_03", "Deco_CityBeacon_03" })
                {
                    var pt = System.Array.Find(envNodes, t => t.name == pn);
                    if (pt != null) pt.position += delta03;
                }
            }
            var gwPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Entities/Act4_GiantWatcher.prefab");
            if (gwPrefab != null)
            {
                var gw = (GameObject)PrefabUtility.InstantiatePrefab(gwPrefab, env);
                gw.name = "Act4_GiantWatcher";
                gw.transform.position = new Vector3(20.5f, -3.5f, 58.0f);
                gw.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                gw.transform.localScale = Vector3.one;
            }

            // ONLY 4 far-flung observatory Standing Switches with guiding beams encircling the giant telescope!
            // Outdoor sunlit floor: ZERO fog vents, daylight persists bright when lamps flip OFF.
            Color cold = ArtPalette.Act4LightColdSky;
            Color day = ArtPalette.Act4LightDaylight;
            int[] switchPiers = { 0, 2, 5, 7 }; // E-NE, N-NW, S-SW, E-SE
            for (int s = 0; s < switchPiers.Length; s++)
            {
                int pi = switchPiers[s];
                Vector3 pierPos = verts[pi];
                Vector3 inward = (rotC - pierPos).normalized;
                Vector3 standPos = pierPos + inward * 3.2f;
                standPos.y = 0f;
                float standYaw = Mathf.Atan2(inward.x, inward.z) * Mathf.Rad2Deg;
                Vector3 lPos = pierPos + inward * 5.2f + Vector3.up * 5.6f;
                ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch($"Obs Pier {s + 1}", ctx.zones, ctx.switches,
                    new[] { lPos }, Act4MountStyle.LightPole, 0f, standPos, standYaw,
                    s % 2 == 0 ? cold : day, 62f, 28f, 142f, beamHeight: 15f));
            }

            CreateAct4DayShaft(env, "DayShaft_F15_Oculus", oculus + new Vector3(9f, 6f, -4f), rotC, ArtPalette.Act4SunbeamWarm, 48f, 58f, 42f);

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_15.prefab");
        }

        // =========================================================================
        // FLOOR 16 (Act 4 — Option B, Idea #1): VERTIGO SCAFFOLDING (76m x 62m, 4 sw)
        // THREE soaring brutalist skyscraper ledges suspended over a 24m abyss,
        // joined by long 20m steel-grating skybridges & sweeping yellow tower cranes!
        // =========================================================================
        private static GameObject BuildAndSaveFloor16Prefab()
        {
            UseAct4Theme(6.0f);
            var ctx = CreateFloorCtx("Floor_16_Layout");
            var env = ctx.env;

            // Large-scale Exit-Room-style repeating Abyss Atrium Shaft + dense cloud/smoke sea far below!
            BuildLargeExitStyleAbyssShaft(env, "Act4_AbyssShaft_F16", new Vector3(24f, 0f, 0f), innerW: 96f, innerD: 74f, topY: -2.0f, tiers: 24, isDusk: false);
            // Detached deep chasm filler slabs disabled (not deleted)
            var ds1 = CreateBox("Deco_DeepSpan_1", env, new Vector3(8f, -19f, -1f), new Vector3(24f, 0.55f, 3.2f), _matAct4Steel, collider: false, castShadows: false);
            ds1.SetActive(false);
            var ds2 = CreateBox("Deco_DeepSpan_2", env, new Vector3(42f, -27f, -1f), new Vector3(22f, 0.55f, 3.2f), _matAct4Rust, collider: false, castShadows: false);
            ds2.SetActive(false);
            var ds3 = CreateBox("Deco_DeepSpan_3", env, new Vector3(24f, -40f, 0f), new Vector3(68f, 0.80f, 4.0f), _matAct4ConcreteDark, collider: false, castShadows: false);
            ds3.SetActive(false);
            BuildAbyssHazeLayers(env, new Vector3(24f, 0f, 0f), 280f, 280f, isDusk: false);

            // 1. Tower West (Elevator Core Ledge): X = -14.12..-2, Z = -12..+10 — open-air standalone pylon + deep tower shaft into fog!
            CreateBox("FloorSlab_TowerW", env, new Vector3(-8.06f, -0.15f, -1f), new Vector3(12.12f, 0.3f, 22f), _matAct4FloorDark);
            CreateBox("Deco_TowerW_Shaft", env, new Vector3(-8.06f, -55.2f, -1f), new Vector3(11.52f, 110f, 21.4f), _matAct4SkylineDayNear, collider: false, castShadows: false);
            BuildStandaloneElevatorCore(env, _matAct4Concrete, -12f, 10f, railOpenWestEdge: true);
            BuildAct4Rail(env, "Rail_TW_S", new Vector3(-13.9f, 0f, -11.8f), new Vector3(-2.1f, 0f, -11.8f), 0f);
            BuildAct4Rail(env, "Rail_TW_N", new Vector3(-13.9f, 0f, 9.8f), new Vector3(-2.1f, 0f, 9.8f), 0f);
            BuildAct4Rail(env, "Rail_TW_ES", new Vector3(-2.1f, 0f, -11.8f), new Vector3(-2.1f, 0f, -8.2f), 0f);
            BuildAct4Rail(env, "Rail_TW_EM", new Vector3(-2.1f, 0f, -4.4f), new Vector3(-2.1f, 0f, 2.4f), 0f);
            BuildAct4Rail(env, "Rail_TW_EN", new Vector3(-2.1f, 0f, 6.2f), new Vector3(-2.1f, 0f, 9.8f), 0f);

            // 2. Central Sky-Island Platform: X = 18..34, Z = -14..+14
            CreateBox("FloorSlab_TowerMid", env, new Vector3(26f, -0.15f, 0f), new Vector3(16f, 0.3f, 28f), _matAct4Floor);
            CreateBox("Deco_TowerMid_Shaft", env, new Vector3(26f, -55.2f, 0f), new Vector3(15.4f, 110f, 27.4f), _matAct4SkylineDayNear, collider: false, castShadows: false);
            BuildAct4Rail(env, "Rail_TM_S", new Vector3(18.2f, 0f, -13.8f), new Vector3(33.8f, 0f, -13.8f), 0f);
            BuildAct4Rail(env, "Rail_TM_N", new Vector3(18.2f, 0f, 13.8f), new Vector3(33.8f, 0f, 13.8f), 0f);
            BuildAct4Rail(env, "Rail_TM_WS", new Vector3(18.2f, 0f, -13.8f), new Vector3(18.2f, 0f, -8.2f), 0f);
            BuildAct4Rail(env, "Rail_TM_WM", new Vector3(18.2f, 0f, -4.4f), new Vector3(18.2f, 0f, 2.4f), 0f);
            BuildAct4Rail(env, "Rail_TM_WN", new Vector3(18.2f, 0f, 6.2f), new Vector3(18.2f, 0f, 13.8f), 0f);
            BuildAct4Rail(env, "Rail_TM_ES", new Vector3(33.8f, 0f, -13.8f), new Vector3(33.8f, 0f, -8.2f), 0f);
            BuildAct4Rail(env, "Rail_TM_EM", new Vector3(33.8f, 0f, -4.4f), new Vector3(33.8f, 0f, 2.4f), 0f);
            BuildAct4Rail(env, "Rail_TM_EN", new Vector3(33.8f, 0f, 6.2f), new Vector3(33.8f, 0f, 13.8f), 0f);

            // 3. East Megastructure Deck: X = 50..62, Z = -22..+22
            CreateBox("FloorSlab_TowerE", env, new Vector3(56f, -0.15f, 0f), new Vector3(12f, 0.3f, 44f), _matAct4Floor);
            CreateBox("Deco_TowerE_Shaft", env, new Vector3(56f, -55.2f, 0f), new Vector3(11.4f, 110f, 43.4f), _matAct4SkylineDayNear, collider: false, castShadows: false);
            BuildAct4Rail(env, "Rail_TE_E", new Vector3(61.8f, 0f, -21.8f), new Vector3(61.8f, 0f, 21.8f), 0f);
            BuildAct4Rail(env, "Rail_TE_S", new Vector3(50.2f, 0f, -21.8f), new Vector3(61.8f, 0f, -21.8f), 0f);
            BuildAct4Rail(env, "Rail_TE_N", new Vector3(50.2f, 0f, 21.8f), new Vector3(61.8f, 0f, 21.8f), 0f);
            BuildAct4Rail(env, "Rail_TE_WS", new Vector3(50.2f, 0f, -21.8f), new Vector3(50.2f, 0f, -8.2f), 0f);
            BuildAct4Rail(env, "Rail_TE_WM", new Vector3(50.2f, 0f, -4.4f), new Vector3(50.2f, 0f, 2.4f), 0f);
            BuildAct4Rail(env, "Rail_TE_WN", new Vector3(50.2f, 0f, 6.2f), new Vector3(50.2f, 0f, 21.8f), 0f);

            // Single sturdy cantilever brace per bridge anchored solidly inside the middle building (Deco_TowerMid_Shaft, X=18.3..33.7)!
            CreateBox("FloorSlab_BridgeWS", env, new Vector3(8f, -0.10f, -6.3f), new Vector3(20.2f, 0.20f, 3.8f), _matAct4Grating);
            BuildAct4Rail(env, "Rail_BWS_S", new Vector3(-2.1f, 0f, -8.1f), new Vector3(18.2f, 0f, -8.1f), 0f);
            BuildAct4Rail(env, "Rail_BWS_N", new Vector3(-2.1f, 0f, -4.5f), new Vector3(18.2f, 0f, -4.5f), 0f);
            BuildAct4Beam("Deco_TrussBWS_B", env, new Vector3(18.8f, -8.5f, -6.3f), new Vector3(5.0f, -0.2f, -6.3f), 0.48f, _matAct4Steel);

            CreateBox("FloorSlab_BridgeWN", env, new Vector3(8f, -0.10f, 4.3f), new Vector3(20.2f, 0.20f, 3.8f), _matAct4Grating);
            BuildAct4Rail(env, "Rail_BWN_S", new Vector3(-2.1f, 0f, 2.5f), new Vector3(18.2f, 0f, 2.5f), 0f);
            BuildAct4Rail(env, "Rail_BWN_N", new Vector3(-2.1f, 0f, 6.1f), new Vector3(18.2f, 0f, 6.1f), 0f);
            BuildAct4Beam("Deco_TrussBWN_B", env, new Vector3(18.8f, -8.5f, 4.3f), new Vector3(5.0f, -0.2f, 4.3f), 0.48f, _matAct4Steel);

            CreateBox("FloorSlab_BridgeES", env, new Vector3(42f, -0.10f, -6.3f), new Vector3(16.2f, 0.20f, 3.8f), _matAct4Grating);
            BuildAct4Rail(env, "Rail_BES_S", new Vector3(33.8f, 0f, -8.1f), new Vector3(50.2f, 0f, -8.1f), 0f);
            BuildAct4Rail(env, "Rail_BES_N", new Vector3(33.8f, 0f, -4.5f), new Vector3(50.2f, 0f, -4.5f), 0f);
            BuildAct4Beam("Deco_TrussBES_A", env, new Vector3(33.2f, -7.5f, -6.3f), new Vector3(45.0f, -0.2f, -6.3f), 0.44f, _matAct4Steel);

            CreateBox("FloorSlab_BridgeEN", env, new Vector3(42f, -0.10f, 4.3f), new Vector3(16.2f, 0.20f, 3.8f), _matAct4Grating);
            BuildAct4Rail(env, "Rail_BEN_S", new Vector3(33.8f, 0f, 2.5f), new Vector3(50.2f, 0f, 2.5f), 0f);
            BuildAct4Rail(env, "Rail_BEN_N", new Vector3(33.8f, 0f, 6.1f), new Vector3(50.2f, 0f, 6.1f), 0f);
            BuildAct4Beam("Deco_TrussBEN_A", env, new Vector3(33.2f, -7.5f, 4.3f), new Vector3(45.0f, -0.2f, 4.3f), 0.44f, _matAct4Steel);

            // Sweeping Blender Open-Lattice Yellow Tower Cranes with full mast extensions descending cleanly to Y = -110m!
            if (_mdlTowerCrane != null)
            {
                Vector3 c1Pos = new Vector3(9f, -16f, 22f);
                Quaternion c1Rot = Quaternion.Euler(0f, -18f, 0f);
                SpawnAct4Model(_mdlTowerCrane, "Deco_TowerCrane_1", env, c1Pos, c1Rot, 1.25f, collider: false, castShadows: false);
                BuildCraneMastExtension(env, "Deco_TowerCrane_1_ExtMast", c1Pos, c1Rot, 1.25f, -110f);

                Vector3 c2Pos = new Vector3(43f, -22f, -20f);
                Quaternion c2Rot = Quaternion.Euler(0f, 152f, 0f);
                SpawnAct4Model(_mdlTowerCrane, "Deco_TowerCrane_2", env, c2Pos, c2Rot, 1.15f, collider: false, castShadows: false);
                BuildCraneMastExtension(env, "Deco_TowerCrane_2_ExtMast", c2Pos, c2Rot, 1.15f, -110f);
            }
            else
            {
                CreateBox("Deco_CraneMast_1", env, new Vector3(8f, 8f, 21f), new Vector3(2.0f, 60f, 2.0f), _matAct4CraneYellow, collider: false, castShadows: false);
                CreateBox("Deco_CraneJib_1", env, new Vector3(18f, 37.5f, 21f), new Vector3(44f, 1.3f, 1.3f), _matAct4CraneYellow, collider: false, castShadows: false);
            }
            // Grounded steel support frame anchoring the site windscreen tarp straight into FloorSlab_TowerE
            CreateBox("Deco_Tarp_Frame", env, new Vector3(61.5f, 3.0f, -12.0f), new Vector3(0.12f, 4.8f, 8.2f), _matAct4TarpOrange, collider: false, castShadows: true);
            CreateBox("Deco_Tarp_Post_0", env, new Vector3(61.5f, 2.78f, -16.1f), new Vector3(0.18f, 5.56f, 0.18f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Deco_Tarp_Post_1", env, new Vector3(61.5f, 2.78f, -12.0f), new Vector3(0.18f, 5.56f, 0.18f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Deco_Tarp_Post_2", env, new Vector3(61.5f, 2.78f, -7.9f), new Vector3(0.18f, 5.56f, 0.18f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Deco_Tarp_RailTop", env, new Vector3(61.5f, 5.45f, -12.0f), new Vector3(0.16f, 0.14f, 8.38f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Deco_Tarp_RailBot", env, new Vector3(61.5f, 0.58f, -12.0f), new Vector3(0.16f, 0.14f, 8.38f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Deco_IBeamStack_1", ctx.props, new Vector3(-6.2f, 0.22f, 5.2f), new Vector3(4.6f, 0.36f, 0.56f), _matAct4Rust);
            CreateBox("Deco_Barrier_1", ctx.props, new Vector3(-4.2f, 0.45f, -1.0f), new Vector3(0.45f, 0.90f, 2.4f), _matAct4Hazard);
            SpawnMannequin("F16_Mannequin_East", ctx.props, new Vector3(56.0f, 0f, 14.0f), 180f, 0);

            AddAct4SkyDomeAndCity(env, "day", new Vector3(24f, 0f, 0f), innerR: 66f, outerR: 98f, seed: 1616);

            // ONLY 4 far-flung Standing Switches with vertical lightbeams across the 3 sky-islands!
            // Outdoor sunlit floor: ZERO fog vents & vent blocks, daylight persists bright when lamps flip OFF.
            Color day = ArtPalette.Act4LightDaylight;
            Color cold = ArtPalette.Act4LightColdSky;
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("West Ledge", ctx.zones, ctx.switches,
                new[] { new Vector3(-9.5f, 4.8f, -3.5f), new Vector3(-9.5f, 4.8f, 4.5f) },
                Act4MountStyle.LightPole, 0f, new Vector3(-10.2f, 0f, 6.2f), 180f, day, 46f, 22f, 142f, beamHeight: 12f));
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("Central South", ctx.zones, ctx.switches,
                new[] { new Vector3(26.0f, 5.2f, -6.5f), new Vector3(8.0f, 4.2f, -7.82f) },
                Act4MountStyle.LightPole, 0f, new Vector3(26.0f, 0f, -11.5f), 0f, cold, 50f, 24f, 142f, beamHeight: 15f));
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("Central North", ctx.zones, ctx.switches,
                new[] { new Vector3(26.0f, 5.2f, 6.5f), new Vector3(8.0f, 4.2f, 5.82f) },
                Act4MountStyle.LightPole, 0f, new Vector3(26.0f, 0f, 11.5f), 180f, day, 50f, 24f, 142f, beamHeight: 15f));
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("East Deck", ctx.zones, ctx.switches,
                new[] { new Vector3(56.0f, 5.2f, -10.0f), new Vector3(56.0f, 5.2f, 10.0f) },
                Act4MountStyle.LightPole, 0f, new Vector3(58.0f, 0f, 0.0f), -90f, cold, 56f, 26f, 142f, beamHeight: 16f));

            CreateAct4DayShaft(env, "DayShaft_F16", new Vector3(36f, 36f, -14f), new Vector3(18f, 0f, 0f), ArtPalette.Act4SunbeamWarm, 40f, 68f, 46f);

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_16.prefab");
        }

        // =========================================================================
        // FLOOR 17 (Act 4 — Option A): THE TURBINE HALL (84m x 38m x 18m, 5 sw)
        // Colossal hydroelectric liminal cathedral: 6 massive generator drums,
        // 70m North grating catwalk reaching Wall_East, glass Control Gallery!
        // =========================================================================
        private static GameObject BuildAndSaveFloor17Prefab()
        {
            UseAct4Theme(18.0f);
            var ctx = CreateFloorCtx("Floor_17_Layout");
            var env = ctx.env;

            // Huge 84.12m x 38m cathedral hall (X = -14.12..+70, Z = -18..+20)
            CreateBox("FloorSlab", env, new Vector3(27.94f, -0.1f, 1f), new Vector3(84.12f, 0.2f, 38f), _matAct4FloorDark);
            CreateBox("CeilingSlab", env, new Vector3(27.94f, 18.1f, 1f), new Vector3(84.12f, 0.2f, 38f), _matAct4ConcreteDark);
            BuildWestElevatorAnchorWall(env, -18f, 20f, 18.0f, false, _matAct4ConcreteDark);
            CreateWallSegment("Wall_East", env, -18f, 20f, 70f, false, wallOverride: _matAct4ConcreteDark);
            CreateWallSegment("Wall_North", env, -14.125f, 70.125f, 20f, true, wallOverride: _matAct4ConcreteDark);

            // Tall South Clerestory Daylight Window Band (Y = 12..16.5m)
            CreateBox("Wall_South_Low", env, new Vector3(27.94f, 6.0f, -18f), new Vector3(84.25f, 12.0f, WallT), _matAct4ConcreteDark);
            CreateBox("Wall_South_Top", env, new Vector3(27.94f, 17.25f, -18f), new Vector3(84.25f, 1.5f, WallT), _matAct4ConcreteDark);
            CreateBox("Clerestory_Glass", env, new Vector3(27.94f, 14.25f, -18f), new Vector3(83.6f, 4.5f, 0.08f), _matAct4DomeGlass, collider: false, castShadows: false);
            CreateBox("Deco_ClerestorySky", env, new Vector3(27.94f, 14.25f, -18.5f), new Vector3(84.2f, 5.2f, 0.1f), _matAct4SkyDay, collider: false, castShadows: false);
            for (int m = 0; m < 10; m++)
                CreateBox($"Deco_ClerestoryMul_{m}", env, new Vector3(-8f + m * 8.2f, 14.25f, -18f), new Vector3(0.32f, 4.5f, 0.36f), _matAct4Steel, collider: false, castShadows: true);

            // Roof Trusses & Sweeping Yellow Overhead Gantry Crane (Y = 12.6m)
            for (int t = 0; t < 9; t++)
                CreateBox($"Deco_RoofTruss_{t}", env, new Vector3(-8f + t * 9.2f, 16.4f, 1f), new Vector3(0.55f, 0.90f, 37.8f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Deco_CraneRail_S", env, new Vector3(27.94f, 11.8f, -17.0f), new Vector3(83f, 0.50f, 0.6f), _matAct4CraneYellow, collider: false);
            CreateBox("Deco_CraneRail_N", env, new Vector3(27.94f, 11.8f, 19.0f), new Vector3(83f, 0.50f, 0.6f), _matAct4CraneYellow, collider: false);
            CreateBox("Deco_CraneBridge_A", env, new Vector3(29.0f, 12.6f, 1f), new Vector3(1.4f, 1.0f, 37.0f), _matAct4CraneYellow, collider: false, castShadows: true);
            CreateBox("Deco_CraneHook", env, new Vector3(29.0f, 9.4f, -2.0f), new Vector3(0.70f, 0.80f, 0.70f), _matAct4Hazard, collider: false);
            BuildAct4Beam("Deco_CraneCable", env, new Vector3(29.0f, 12.1f, -2.0f), new Vector3(29.0f, 9.8f, -2.0f), 0.08f, _matAct4Steel, false, false);

            // 6 Staggered Monumental Turbine Generator Drums spaced wide down the 84m cathedral!
            Vector3[] turbPos =
            {
                new Vector3(0f, 0f, -4.5f), new Vector3(13f, 0f, 4.5f), new Vector3(26f, 0f, -4.5f),
                new Vector3(39f, 0f, 4.5f), new Vector3(52f, 0f, -4.5f), new Vector3(62f, 0f, 4.5f)
            };
            for (int i = 0; i < turbPos.Length; i++)
            {
                Vector3 tp = turbPos[i];
                if (_mdlTurbine != null)
                {
                    var tGo = SpawnAct4Model(_mdlTurbine, $"TurbineUnit_{i}", env, tp, Quaternion.Euler(0f, i % 2 == 0 ? 0f : 180f, 0f), 1.0f, collider: false, castShadows: true);
                    // Clean box collider on plinth/drum (named "Turbine*" so fog wraps organically around curved drums!)
                    if (tGo != null)
                    {
                        var col = tGo.AddComponent<BoxCollider>();
                        col.center = new Vector3(0f, 2.2f, 0f);
                        col.size = new Vector3(6.2f, 4.4f, 5.4f);
                    }
                    // Continue exhaust riser cleanly up to 18m cathedral roof!
                    BuildAct4Cylinder($"TurbinePipeTop_{i}", env, new Vector3(tp.x, 16.5f, tp.z), 0.48f, 3.6f, Quaternion.identity, _matAct4Steel, collider: false, castShadows: true);
                }
                else
                {
                    CreateBox($"TurbinePlinth_{i}", env, new Vector3(tp.x, 0.65f, tp.z), new Vector3(6.4f, 1.3f, 5.8f), _matAct4ConcreteDark);
                    BuildAct4Cylinder($"TurbineDrum_{i}", env, new Vector3(tp.x, 3.2f, tp.z), 1.95f, 5.4f, Quaternion.Euler(0f, 0f, 90f), i % 2 == 0 ? _matAct4Steel : _matAct4Rust);
                }
            }

            // Full-length Elevated North Steel-Grating Catwalk (Y = 4.2m, runs flush to Wall_East X=70!)
            CreateBox("FloorSlab_CatwalkN", env, new Vector3(31.5f, 4.12f, 17.5f), new Vector3(77.0f, 0.16f, 5.0f), _matAct4Grating);
            BuildAct4Ramp(ctx.props, "Ramp_CatwalkW", new Vector3(-13.0f, 0f, 17.5f), new Vector3(-7.0f, 4.2f, 17.5f), 2.8f, _matAct4Grating);
            BuildAct4Rail(env, "Rail_CatwalkS", new Vector3(-7.0f, 4.2f, 15.1f), new Vector3(69.8f, 4.2f, 15.1f), 4.2f);
            for (int c = 0; c < 9; c++)
                CreateBox($"Deco_CatLeg_{c}", env, new Vector3(-4f + c * 9.0f, 2.05f, 15.2f), new Vector3(0.26f, 4.1f, 0.26f), _matAct4Steel, collider: false);

            // East Glass Control Gallery Booth (open South entry gap!)
            CreateBox("Booth_Wall_W", env, new Vector3(62.5f, 5.6f, 18.6f), new Vector3(0.14f, 2.8f, 2.6f), _matAct4DomeGlass, collider: false, castShadows: false);
            CreateBox("Deco_BoothFrame_Post", env, new Vector3(62.5f, 5.6f, 17.25f), new Vector3(0.16f, 2.8f, 0.16f), _matAct4Steel, collider: false);
            CreateBox("Deco_BoothFrame_Top", env, new Vector3(62.5f, 7.0f, 17.5f), new Vector3(0.18f, 0.14f, 5.0f), _matAct4Steel, collider: false);
            SpawnWorkstation("F17_CtrlDesk_1", ctx.props, new Vector3(66.0f, 4.2f, 18.6f), 180f, withChair: true, includeTower: true);
            SpawnMannequin("F17_Mannequin_Catwalk", ctx.props, new Vector3(39.0f, 4.2f, 16.5f), 180f, 1);
            SpawnMannequin("F17_Mannequin_Floor", ctx.props, new Vector3(65.0f, 0f, -11.5f), -65f, 2);

            Color hall = Color.Lerp(ArtPalette.Act4LightDaylight, ArtPalette.Act4LightColdSky, 0.35f);
            Color cold = ArtPalette.Act4LightColdSky;

            // ONLY 5 switches: 3 floor-level freestanding Standing Switches with guiding beams + 2 upper catwalk wall switches!
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("Turbine West Entry", ctx.zones, ctx.switches,
                new[] { new Vector3(-6f, 14.8f, -4f), new Vector3(-6f, 14.8f, 6f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(-9.5f, 0f, 8.2f), 180f, hall, 220f, 38f, 148f, fixtureAttachY: 16.1f, beamHeight: 14f));
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("South Nave", ctx.zones, ctx.switches,
                new[] { new Vector3(13f, 14.8f, -6f), new Vector3(26f, 14.8f, -6f), new Vector3(39f, 14.8f, -6f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(26.0f, 0f, -13.8f), 0f, hall, 240f, 40f, 148f, fixtureAttachY: 16.1f, beamHeight: 15f));
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("East End Hall", ctx.zones, ctx.switches,
                new[] { new Vector3(54f, 14.8f, -4f), new Vector3(62f, 14.8f, 4f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(66.5f, 0f, -5.0f), -90f, hall, 230f, 38f, 148f, fixtureAttachY: 16.1f, beamHeight: 16f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Catwalk Mid", ctx.zones, ctx.switches,
                new[] { new Vector3(12f, 9.2f, 17.5f), new Vector3(36f, 9.2f, 17.5f) },
                Act4MountStyle.WallSconce, 4.2f, new Vector3(28.0f, 5.65f, 19.82f), Quaternion.Euler(0f, 180f, 0f), cold, 78f, 26f, 134f, wallMountNormal: Vector3.back));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("Control Gallery", ctx.zones, ctx.switches,
                new[] { new Vector3(66f, 9.2f, 17.5f) },
                Act4MountStyle.WallSconce, 4.2f, new Vector3(69.82f, 5.65f, 17.2f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.Act4LightGolden, 68f, 24f, 130f, wallMountNormal: Vector3.left));

            // 3 recessed industrial FLOOR fog grates - creeping mist hugs the nave floor before thickening upward!
            ctx.allVents.Add(BuildFloorFogVent("FloorVent_F17_West", ctx.vents, new Vector3(18.0f, 0f, -10.5f), 4.2f));
            ctx.allVents.Add(BuildFloorFogVent("FloorVent_F17_Mid", ctx.vents, new Vector3(45.0f, 0f, 10.0f), 4.2f));
            ctx.allVents.Add(BuildFloorFogVent("FloorVent_F17_East", ctx.vents, new Vector3(62.0f, 0f, -10.5f), 4.2f));

            CreateAct4DayShaft(env, "DayShaft_F17_1", new Vector3(12f, 14.5f, -16f), new Vector3(12f, 0f, 6f), cold, 58f, 42f, 50f);
            CreateAct4DayShaft(env, "DayShaft_F17_2", new Vector3(48f, 14.5f, -16f), new Vector3(48f, 0f, 6f), cold, 58f, 42f, 50f);

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_17.prefab");
        }

        // =========================================================================
        // FLOOR 18 (Act 4 — Option A): THE OUTER LOBBY (92m x 34m x 12m, 4 sw)
        // Colossal golden-dawn liminal concourse where the glowing false exit slides
        // progressively down 92m and seals brick — plus Act 5 empty-lift foreshadow!
        // =========================================================================
        private static GameObject BuildAndSaveFloor18Prefab()
        {
            UseAct4Theme(12.0f);
            var ctx = CreateFloorCtx("Floor_18_Layout");
            var env = ctx.env;

            // Colossal 92.12m x 34m perspective concourse (X = -14.12..+78, Z = -16..+18)
            CreateBox("FloorSlab", env, new Vector3(31.94f, -0.1f, 1f), new Vector3(92.12f, 0.2f, 34f), _matAct4FloorWarm);
            CreateBox("Deco_PromenadeRunner", env, new Vector3(31.94f, 0.008f, 1f), new Vector3(88f, 0.014f, 8.2f), _matAct4ConcreteWarm, collider: false, castShadows: false);
            CreateBox("Deco_RunnerStrip_N", env, new Vector3(31.94f, 0.010f, 5.25f), new Vector3(88f, 0.016f, 0.30f), _matAct4Brass, collider: false, castShadows: false);
            CreateBox("Deco_RunnerStrip_S", env, new Vector3(31.94f, 0.010f, -3.25f), new Vector3(88f, 0.016f, 0.30f), _matAct4Brass, collider: false, castShadows: false);

            CreateBox("CeilingSlab", env, new Vector3(31.94f, 12.1f, 1f), new Vector3(92.12f, 0.2f, 34f), _matAct4ConcreteDark);
            BuildWestElevatorAnchorWall(env, -16f, 18f, 12.0f, false, _matAct4ConcreteWarm);
            CreateWallSegment("Wall_South", env, -14.125f, 78.125f, -16f, true, wallOverride: _matAct4ConcreteWarm);
            CreateWallSegment("Wall_North", env, -14.125f, 78.125f, 18f, true, wallOverride: _matAct4ConcreteWarm);

            // Soaring East Golden-Dawn Glass Curtain Wall (X = 78)
            CreateBox("Wall_East_Low", env, new Vector3(78f, 0.55f, 1f), new Vector3(WallT, 1.1f, 34f), _matAct4ConcreteWarm);
            CreateBox("LobbyEast_Glass", env, new Vector3(78f, 6.55f, 1f), new Vector3(0.08f, 10.9f, 33.4f), _matAct4DomeGlass, collider: true, castShadows: false);
            for (int m = 0; m < 8; m++)
                CreateBox($"Deco_EastMul_{m}", env, new Vector3(78f, 6.55f, -13.5f + m * 4.1f), new Vector3(0.28f, 10.9f, 0.28f), _matAct4Steel, collider: false, castShadows: true);

            // Monumental paired 12m limestone colonnade piers + coffered ceiling ribs down the 92m nave!
            for (int c = 0; c < 9; c++)
            {
                float px = -4f + c * 9.5f;
                CreateBox($"Col_N_{c}", env, new Vector3(px, 6.0f, 8.8f), new Vector3(1.4f, 12.0f, 1.4f), _matAct4ConcreteWarm);
                CreateBox($"Col_S_{c}", env, new Vector3(px, 6.0f, -6.8f), new Vector3(1.4f, 12.0f, 1.4f), _matAct4ConcreteWarm);
                CreateBox($"Deco_ColPlinthN_{c}", env, new Vector3(px, 0.30f, 8.8f), new Vector3(1.66f, 0.6f, 1.66f), _matAct4Brass, collider: false);
                CreateBox($"Deco_ColPlinthS_{c}", env, new Vector3(px, 0.30f, -6.8f), new Vector3(1.66f, 0.6f, 1.66f), _matAct4Brass, collider: false);
                CreateBox($"Deco_CofferBeam_{c}", env, new Vector3(px, 11.45f, 1f), new Vector3(1.05f, 0.90f, 33.6f), _matAct4ConcreteWarm, collider: false, castShadows: true);

                if (c % 2 == 1 && c < 8)
                {
                    CreateBox($"Planter_N_{c}", ctx.props, new Vector3(px + 4.75f, 0.30f, 11.2f), new Vector3(4.2f, 0.60f, 2.0f), _matAct4ConcreteDark);
                    CreateBox($"PlanterMoss_N_{c}", ctx.props, new Vector3(px + 4.75f, 0.63f, 11.2f), new Vector3(3.9f, 0.06f, 1.7f), _matAct4Moss, collider: false, castShadows: false);
                    if (_mdlConcourseBench != null)
                        SpawnAct4Model(_mdlConcourseBench, $"Bench_S_{c}", ctx.props, new Vector3(px + 4.75f, 0f, -9.2f), Quaternion.identity, 1.0f, collider: true, castShadows: true, convexCollider: true);
                    else
                        CreateBox($"Bench_S_{c}", ctx.props, new Vector3(px + 4.75f, 0.28f, -9.2f), new Vector3(3.6f, 0.56f, 0.90f), _matAct4ConcreteWarm);
                }
            }

            // Act 5 foreshadow: mysterious recessed EMPTY elevator frame waiting at far East-North end!
            var ghostLift = new GameObject("Deco_Act5GhostLiftFrame").transform;
            ghostLift.SetParent(env, false);
            ghostLift.position = new Vector3(76.2f, 0f, 12.6f);
            CreateBox("GhostLift_Back", ghostLift, new Vector3(0.18f, 1.6f, 0f), new Vector3(0.24f, 3.2f, 2.5f), _matAct4Dark);
            CreateBox("GhostLift_JambS", ghostLift, new Vector3(0f, 1.25f, -1.12f), new Vector3(0.38f, 2.5f, 0.24f), _matAct4Steel, collider: false);
            CreateBox("GhostLift_JambN", ghostLift, new Vector3(0f, 1.25f, 1.12f), new Vector3(0.38f, 2.5f, 0.24f), _matAct4Steel, collider: false);
            CreateBox("GhostLift_Head", ghostLift, new Vector3(0f, 2.55f, 0f), new Vector3(0.42f, 0.28f, 2.48f), _matAct4Steel, collider: false);
            CreateBox("GhostLift_SignGlow", ghostLift, new Vector3(-0.22f, 2.86f, 0f), new Vector3(0.06f, 0.16f, 0.72f), _matAct4BeaconAmber, collider: false, castShadows: false);

            // Ornate illuminated Double-Door FALSE EXIT Portal sliding down 92m!
            var portal = new GameObject("FalseExitPortal");
            portal.transform.SetParent(ctx.props, false);
            portal.transform.localPosition = new Vector3(18.0f, 0f, 1.0f);

            CreateBox("Portal_Blocker", portal.transform, new Vector3(0.18f, 2.1f, 0f), new Vector3(0.28f, 4.2f, 4.6f), _matAct4ConcreteDark);
            CreateBox("Portal_JambS", portal.transform, new Vector3(0f, 2.25f, -2.4f), new Vector3(0.68f, 4.5f, 0.44f), _matAct4Brass, collider: false, castShadows: true);
            CreateBox("Portal_JambN", portal.transform, new Vector3(0f, 2.25f, 2.4f), new Vector3(0.68f, 4.5f, 0.44f), _matAct4Brass, collider: false, castShadows: true);
            CreateBox("Portal_Canopy", portal.transform, new Vector3(-0.6f, 4.58f, 0f), new Vector3(1.85f, 0.36f, 5.6f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Portal_DoorDiv", portal.transform, new Vector3(-0.08f, 2.0f, 0f), new Vector3(0.14f, 4.0f, 0.14f), _matAct4Steel, collider: false);
            var glowRoot = new GameObject("Portal_GlowRoot");
            glowRoot.transform.SetParent(portal.transform, false);
            CreateBox("Portal_GlowL", glowRoot.transform, new Vector3(0.02f, 2.0f, -1.12f), new Vector3(0.06f, 3.85f, 2.00f), _matAct4ExitGlow, collider: false, castShadows: false);
            CreateBox("Portal_GlowR", glowRoot.transform, new Vector3(0.02f, 2.0f, 1.12f), new Vector3(0.06f, 3.85f, 2.00f), _matAct4ExitGlow, collider: false, castShadows: false);
            CreateBox("Portal_SignFrame", glowRoot.transform, new Vector3(-1.44f, 5.02f, 0f), new Vector3(0.10f, 0.60f, 3.2f), _matAct4FixtureHousing, collider: false, castShadows: false);
            CreateBox("Portal_SignBar", glowRoot.transform, new Vector3(-1.50f, 5.02f, 0f), new Vector3(0.06f, 0.38f, 2.90f), _matAct4ExitGlow, collider: false, castShadows: false);
            var sealedPanel = CreateBox("Portal_SealedPanel", portal.transform, new Vector3(-0.18f, 2.1f, 0f), new Vector3(0.22f, 4.2f, 4.64f), _matBrickWall, collider: false, castShadows: true);
            sealedPanel.SetActive(false);

            var beaconGo = new GameObject("Portal_Beacon");
            beaconGo.transform.SetParent(portal.transform, false);
            beaconGo.transform.localPosition = new Vector3(-1.2f, 3.8f, 0f);
            beaconGo.transform.localRotation = Quaternion.Euler(18f, -90f, 0f);
            var beacon = beaconGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                beacon, ArtPalette.Act4LightGolden, 42f, 22f, 96f, 56f,
                LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);

            portal.AddComponent<LockedDoorInteractable>().Configure("Exit — Out of Reach");
            var falseExit = ctx.props.gameObject.AddComponent<Floor18FalseExit>();
            falseExit.Configure(
                portal.transform,
                new[]
                {
                    new Vector3(18.0f, 0f, 1.0f),
                    new Vector3(36.0f, 0f, 1.0f),
                    new Vector3(54.0f, 0f, 1.0f),
                    new Vector3(68.5f, 0f, 1.0f),
                    new Vector3(76.0f, 0f, 1.0f)
                },
                glowRoot,
                sealedPanel,
                beacon);

            AddAct4SkyDomeAndCity(env, "golden", new Vector3(32f, 0f, 1f), innerR: 68f, outerR: 102f, seed: 1818);

            // ONLY 4 switches: 2 freestanding Standing Switches with guiding beams + 2 flush colonnade wall switches!
            Color gold = ArtPalette.Act4LightGolden;
            Color warm = ArtPalette.Act4LightDaylight;
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("West Concourse", ctx.zones, ctx.switches,
                new[] { new Vector3(-8f, 10.6f, 1f), new Vector3(8f, 10.6f, 1f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(-8.5f, 0f, 11.5f), 180f, warm, 110f, 28f, 144f, fixtureAttachY: 11.9f, beamHeight: 10.5f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("South Colonnade", ctx.zones, ctx.switches,
                new[] { new Vector3(18f, 10.6f, -6.8f), new Vector3(36f, 10.6f, -6.8f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(24.0f, 1.45f, -15.82f), Quaternion.identity, gold, 115f, 30f, 144f, fixtureAttachY: 11.9f));
            ctx.allSwitches.Add(BuildAct4ZoneAndSwitch("North Colonnade", ctx.zones, ctx.switches,
                new[] { new Vector3(32f, 10.6f, 8.8f), new Vector3(52f, 10.6f, 8.8f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(48.0f, 1.45f, 17.82f), Quaternion.Euler(0f, 180f, 0f), warm, 115f, 30f, 144f, fixtureAttachY: 11.9f));
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("East Overlook Pier", ctx.zones, ctx.switches,
                new[] { new Vector3(66f, 10.6f, 1f) },
                Act4MountStyle.HighBayPendant, 0f, new Vector3(71.5f, 0f, -10.5f), -90f, gold, 120f, 32f, 146f, fixtureAttachY: 11.9f, beamHeight: 10.5f));

            // 3 recessed industrial FLOOR fog grates along the East concourse (clear of FalseExitPortal keyframes!)
            ctx.allVents.Add(BuildFloorFogVent("FloorVent_F18_EastS", ctx.vents, new Vector3(64.0f, 0f, -10.5f), 4.2f));
            ctx.allVents.Add(BuildFloorFogVent("FloorVent_F18_EastN", ctx.vents, new Vector3(64.0f, 0f, 12.0f), 4.2f));
            ctx.allVents.Add(BuildFloorFogVent("FloorVent_F18_Prom", ctx.vents, new Vector3(71.5f, 0f, -3.5f), 4.2f));

            CreateAct4DayShaft(env, "GoldenShaft_01", new Vector3(74f, 10.0f, 1f), new Vector3(12f, 0f, 1f), gold, 88f, 96f, 58f);

            // Colossal 8-legged Giant Watcher entering from top to bottom, peeking across the Outer Lobby, and jumping out!
            var gwLobbyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Entities/Act4_GiantWatcher.prefab");
            var lobbyAc = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Animations/Act4GiantWatcher/AC_Act4_OuterLobbyWatcher.controller");
            if (gwLobbyPrefab != null)
            {
                var gw = (GameObject)PrefabUtility.InstantiatePrefab(gwLobbyPrefab, env);
                gw.name = "Act4_OuterLobbyWatcher";
                gw.transform.position = new Vector3(88.0f, 0.0f, 1.0f);
                gw.transform.rotation = Quaternion.Euler(0f, 270f, 0f);
                gw.transform.localScale = Vector3.one * 2.15f;
                var f15Ctrl = gw.GetComponent<AllOfTheLights.Entities.Act4GiantWatcherController>();
                if (f15Ctrl != null) f15Ctrl.enabled = false;
                var anim = gw.GetComponent<Animator>() ?? gw.GetComponentInChildren<Animator>();
                if (anim != null && lobbyAc != null) anim.runtimeAnimatorController = lobbyAc;
                var peekCtrl = gw.AddComponent<AllOfTheLights.Entities.Act4OuterLobbyWatcherController>();
                var so = new SerializedObject(peekCtrl);
                void SetAud(string pName, string pPath)
                {
                    var pr = so.FindProperty(pName);
                    var cl = AssetDatabase.LoadAssetAtPath<AudioClip>(pPath);
                    if (pr != null && cl != null) pr.objectReferenceValue = cl;
                }
                SetAud("breathClip", "Assets/_Project/Audio/SFX/SFX_WatcherBreath_368615.mp3");
                SetAud("impactSlamClip", "Assets/_Project/Audio/SFX/SFX_Act4to5_FallImpact_673424.mp3");
                SetAud("heavyCrashClip", "Assets/_Project/Audio/SFX/SFX_DoorCrash_244421.mp3");
                SetAud("windWhooshClip", "Assets/_Project/Audio/SFX/SFX_Act4to5_FallWhoosh_730959.mp3");
                SetAud("windSwellClip", "Assets/_Project/Audio/SFX/Act3to4/SFX_Act3to4_WindSwell_390740.mp3");
                SetAud("structureCreakClip", "Assets/_Project/Audio/SFX/SFX_Act4_WindMetalCreak_460505.mp3");
                SetAud("clawScrapeClip", "Assets/_Project/Audio/SFX/SFX_Act4to5_CableCreak_861827.mp3");
                SetAud("metalStressClip", "Assets/_Project/Audio/SFX/SFX_Act4to5_MetalSqueak_742598.mp3");
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_18.prefab");
        }

        // =========================================================================
        // FLOOR 19 (Act 4 Climax — Option B, Idea #7): FALSE GROUND FLOOR (3 sw)
        // Surreal vast 76m x 64m dusk mega-roof & solitary 48m helipad hovering
        // above a distant glittering metropolis. False 'G' ding -> Freefall!
        // =========================================================================
        private static GameObject BuildAndSaveFloor19Prefab()
        {
            UseAct4Theme(6.0f);
            var ctx = CreateFloorCtx("Floor_19_Layout");
            var env = ctx.env;

            // Huge West Winch Penthouse Apron (open-air standalone 3.2m Elevator Pylon!) + safety bridge to 48m Helipad!
            CreateBox("FloorSlab_Pent", env, new Vector3(-7.06f, -0.15f, -2f), new Vector3(14.12f, 0.3f, 28f), _matAct4FloorDark);
            BuildStandaloneElevatorCore(env, _matAct4ConcreteDark, -16f, 12f, railOpenWestEdge: true);
            BuildAct4Rail(env, "Rail_Pent_S", new Vector3(-14f, 0f, -15.8f), new Vector3(0.0f, 0f, -15.8f), 0f);
            BuildAct4Rail(env, "Rail_Pent_N", new Vector3(-14f, 0f, 11.8f), new Vector3(0.0f, 0f, 11.8f), 0f);
            BuildAct4Rail(env, "Rail_Pent_ES", new Vector3(0.0f, 0f, -15.8f), new Vector3(0.0f, 0f, -8.0f), 0f);
            BuildAct4Rail(env, "Rail_Pent_EN", new Vector3(0.0f, 0f,   4.0f), new Vector3(0.0f, 0f,  11.8f), 0f);

            // Wide steel-grating Safety Bridge seamlessly uniting Penthouse -> Helipad (impossible to fall off!)
            CreateBox("FloorSlab_PentBridge", env, new Vector3(3.0f, -0.096f, -2.0f), new Vector3(6.4f, 0.20f, 12.0f), _matAct4Grating);
            BuildAct4Rail(env, "Rail_PentBridge_S", new Vector3(0.0f, 0f, -8.0f), new Vector3(5.8f, 0f, -8.0f), 0f);
            BuildAct4Rail(env, "Rail_PentBridge_N", new Vector3(0.0f, 0f,  4.0f), new Vector3(5.8f, 0f,  4.0f), 0f);

            Vector3 heliC = new Vector3(24.0f, 0f, -2.0f);
            float heliR = 24.0f;
            BuildAct4Cylinder("FloorSlab_Helipad", env, new Vector3(heliC.x, -0.15f, heliC.z), heliR, 0.3f, Quaternion.identity, _matAct4FloorDark);
            CreateBox("Deco_HelipadPaint", env, new Vector3(heliC.x, 0.015f, heliC.z), new Vector3(30.0f, 0.012f, 30.0f), _matAct4Helipad, collider: false, castShadows: false);

            // Grounded amber/red perimeter strobe bollards ringing the vast rooftop edge!
            for (int i = 0; i < 16; i++)
            {
                float a0 = i * Mathf.PI * 2f / 16f;
                float a1 = (i + 1) * Mathf.PI * 2f / 16f;
                Vector3 p0 = heliC + new Vector3(Mathf.Cos(a0) * (heliR - 0.35f), 0f, Mathf.Sin(a0) * (heliR - 0.35f));
                Vector3 p1 = heliC + new Vector3(Mathf.Cos(a1) * (heliR - 0.35f), 0f, Mathf.Sin(a1) * (heliR - 0.35f));
                if (Mathf.Cos((a0 + a1) * 0.5f) > -0.78f)
                    BuildAct4Rail(env, $"Rail_Heli_{i}", p0, p1, 0f, collider: true);
                CreateBox($"Deco_HeliBollard_{i}", env, p0 + Vector3.up * 0.24f, new Vector3(0.28f, 0.48f, 0.28f), _matAct4FixtureHousing, collider: false, castShadows: false);
                CreateBox($"Deco_HeliBeacon_{i}", env, p0 + Vector3.up * 0.54f, new Vector3(0.24f, 0.14f, 0.24f),
                    i % 2 == 0 ? _matAct4BeaconAmber : _matAct4BeaconRed, collider: false, castShadows: false);
            }

            // Blender Hero Elevator Winch Machine (foreshadowing snapped cables!)
            if (_mdlWinchMachine != null)
                SpawnAct4Model(_mdlWinchMachine, "WinchMachine_Hero", env, new Vector3(-8.5f, 0f, 5.5f), Quaternion.Euler(0f, 90f, 0f), 1.0f, collider: true, castShadows: true);
            else
            {
                CreateBox("WinchHouse_Base", env, new Vector3(-8.5f, 0.35f, 5.5f), new Vector3(6.2f, 0.7f, 6.2f), _matAct4ConcreteDark);
                CreateBox("WinchHouse_Body", env, new Vector3(-8.5f, 2.2f, 5.5f), new Vector3(5.6f, 3.0f, 5.6f), _matAct4Steel);
            }

            // Blender Hero Staved Rooftop Water Tower with lattice legs, catwalk & ladder!
            if (_mdlWaterTower != null)
                SpawnAct4Model(_mdlWaterTower, "WaterTower_Hero", env, new Vector3(36.0f, 0f, -19.0f), Quaternion.Euler(0f, 32f, 0f), 1.05f, collider: false, castShadows: true);
            else
                BuildAct4Cylinder("Deco_WaterTower", env, new Vector3(36.0f, 8.2f, -19.0f), 2.8f, 4.4f, Quaternion.identity, _matAct4Rust, collider: false);

            // Large-scale Exit-Room-style repeating dusk Abyss Atrium Shaft + dense cloud/smoke sea far below!
            BuildLargeExitStyleAbyssShaft(env, "Act4_AbyssShaft_F19", heliC, innerW: 88f, innerD: 88f, topY: -2.0f, tiers: 24, isDusk: true);
            BuildAbyssHazeLayers(env, heliC, 280f, 280f, isDusk: true);
            CreateBox("HVAC_1", ctx.props, new Vector3(-8.5f, 0.75f, -12.0f), new Vector3(3.6f, 1.5f, 2.4f), _matAct4Steel);
            CreateBox("HVAC_2", ctx.props, new Vector3(38.5f, 0.75f, 11.5f), new Vector3(2.8f, 1.5f, 4.4f), _matAct4Rust);
            SpawnMannequin("F19_Mannequin_Edge", ctx.props, heliC + new Vector3(21.2f, 0f, 4.0f), -90f, 1);

            AddAct4SkyDomeAndCity(env, "dusk", heliC, innerR: 68f, outerR: 98f, seed: 1919);

            // ONLY 3 lonely rooftop Standing Switch beacons rising into the starry dusk sky!
            // Outdoor dusk (NO sunlight): ZERO fog vents, natural soft cobra-head lamps (zero black square shadows!).
            Color cold = ArtPalette.Act4LightColdSky;
            Color warm = ArtPalette.Act4LightDaylight;
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("Winch Machine House", ctx.zones, ctx.switches,
                new[] { new Vector3(-3.5f, 5.2f, 5.5f), new Vector3(-3.5f, 5.2f, -6.5f) },
                Act4MountStyle.LightPole, 0f, new Vector3(-3.2f, 0f, 3.2f), -135f, cold, 68f, 30f, 144f, beamHeight: 18f));
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("Helipad South Beacon", ctx.zones, ctx.switches,
                new[] { new Vector3(24.0f, 5.8f, -15.5f), new Vector3(13.5f, 5.8f, -12.0f) },
                Act4MountStyle.LightPole, 0f, new Vector3(24.0f, 0f, -20.5f), 0f, warm, 76f, 32f, 144f, beamHeight: 18f));
            ctx.allSwitches.Add(BuildAct4StandingZoneAndSwitch("Helipad Far East", ctx.zones, ctx.switches,
                new[] { new Vector3(37.5f, 5.8f, -2.0f), new Vector3(29.0f, 5.8f, 11.5f) },
                Act4MountStyle.LightPole, 0f, new Vector3(42.5f, 0f, -2.0f), -90f, cold, 76f, 32f, 144f, beamHeight: 18f));

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_19.prefab");
        }
    }
}

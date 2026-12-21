using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Generates crisp, palette-locked textures for Phase 2 Look-Dev:
    /// waxed corporate linoleum tiles, acoustic drop-ceiling grid, subtle plaster,
    /// hazard stripes, diegetic EXIT / STAIRS LOCKED signage, and a realistic flashlight cookie.
    /// </summary>
    public static class ArtAssetGenerator
    {
        public const string TexDir = "Assets/_Project/Textures";
        public const string PbrDir = "Assets/_Project/Textures/PBR";

        public struct PbrMapSet
        {
            public Texture2D Albedo;
            public Texture2D Normal;
        }

        public struct GeneratedTextures
        {
            public Texture2D FloorTiles;
            public Texture2D CeilingGrid;
            public Texture2D WallPlaster;
            public Texture2D HazardStripes;
            public Texture2D ExitSign;
            public Texture2D StairsLocked;
            public Texture2D HotelSign;
            public Texture2D FlashlightCookie;
            public Texture2D BloodStain;
            public Texture2D BloodPrints;

            // Real CC0 PBR maps (ambientCG 1K Albedo + NormalGL)
            public PbrMapSet PbrAct1Floor;
            public PbrMapSet PbrAct1Carpet;
            public PbrMapSet PbrAct1Wall;
            public PbrMapSet PbrAct1Ceiling;
            public PbrMapSet PbrAct1Steel;
            public PbrMapSet PbrAct1DoorWood;

            public PbrMapSet PbrAct2Wall;
            public PbrMapSet PbrAct2Floor;
            public PbrMapSet PbrAct2DirtyTiles;
            public PbrMapSet PbrAct2Rust;
            public PbrMapSet PbrAct2DarkMetal;
            public PbrMapSet PbrBrickWall;

            // Act 3 Lockdown Textures
            public Texture2D ChainLink;
            public Texture2D WoodPlanks;
            public Texture2D StairsOpen;
        }

        public static GeneratedTextures GenerateAll()
        {
            Directory.CreateDirectory(TexDir);

            string floorPath = $"{TexDir}/Tex_FloorTiles.png";
            string ceilingPath = $"{TexDir}/Tex_CeilingGrid.png";
            string wallPath = $"{TexDir}/Tex_WallPlaster.png";
            string hazardPath = $"{TexDir}/Tex_HazardStripes.png";
            string exitPath = $"{TexDir}/Tex_ExitSign.png";
            string stairsPath = $"{TexDir}/Tex_StairsLocked.png";
            string hotelPath = $"{TexDir}/Tex_HotelSign.png";
            string cookiePath = $"{TexDir}/Tex_FlashlightCookie.png";
            string bloodPath = $"{TexDir}/Tex_BloodStain.png";
            string printsPath = $"{TexDir}/Tex_BloodPrints.png";
            string chainPath = $"{TexDir}/Tex_ChainLink.png";
            string plankPath = $"{TexDir}/Tex_WoodPlanks.png";
            string stairsOpenPath = $"{TexDir}/Tex_StairsOpen.png";

            SavePng(floorPath, BuildFloorTiles(512));
            SavePng(ceilingPath, BuildCeilingGrid(512));
            SavePng(wallPath, BuildWallPlaster(512));
            SavePng(hazardPath, BuildHazardStripes(256));
            SavePng(exitPath, BuildSignTexture(512, 128, "EXIT", ArtPalette.WallTrimCharcoal, ArtPalette.SignalSafeExit, drawBorder: true));
            SavePng(stairsPath, BuildSignTexture(512, 128, "LOCKED", ArtPalette.WallTrimCharcoal, ArtPalette.SignalDanger, drawBorder: true));
            SavePng(stairsOpenPath, BuildSignTexture(512, 128, "STAIRS", ArtPalette.WallTrimCharcoal, ArtPalette.SignalSafeExit, drawBorder: true));
            SavePng(hotelPath, BuildSignTexture(512, 128, "HOTEL", ArtPalette.WallTrimCharcoal, ArtPalette.LightElevatorCabin, drawBorder: true));
            SavePng(cookiePath, BuildFlashlightCookie(256));
            SavePng(bloodPath, BuildBloodStainDecal(256));
            SavePng(printsPath, BuildBloodPrintsDecal(256));
            SavePng(chainPath, BuildChainLinkTexture(256));
            SavePng(plankPath, BuildWoodPlanksTexture(256));

            AssetDatabase.Refresh();

            ConfigureTexture(floorPath, TextureWrapMode.Repeat, isCookie: false);
            ConfigureTexture(ceilingPath, TextureWrapMode.Repeat, isCookie: false);
            ConfigureTexture(wallPath, TextureWrapMode.Repeat, isCookie: false);
            ConfigureTexture(hazardPath, TextureWrapMode.Repeat, isCookie: false);
            ConfigureTexture(exitPath, TextureWrapMode.Clamp, isCookie: false);
            ConfigureTexture(stairsPath, TextureWrapMode.Clamp, isCookie: false);
            ConfigureTexture(stairsOpenPath, TextureWrapMode.Clamp, isCookie: false);
            ConfigureTexture(hotelPath, TextureWrapMode.Clamp, isCookie: false);
            ConfigureTexture(cookiePath, TextureWrapMode.Clamp, isCookie: true);
            ConfigureTexture(bloodPath, TextureWrapMode.Clamp, isCookie: false, alphaIsTransparency: true);
            ConfigureTexture(printsPath, TextureWrapMode.Repeat, isCookie: false, alphaIsTransparency: true);
            ConfigureTexture(chainPath, TextureWrapMode.Repeat, isCookie: false, alphaIsTransparency: true);
            ConfigureTexture(plankPath, TextureWrapMode.Repeat, isCookie: false);

            return new GeneratedTextures
            {
                FloorTiles = AssetDatabase.LoadAssetAtPath<Texture2D>(floorPath),
                CeilingGrid = AssetDatabase.LoadAssetAtPath<Texture2D>(ceilingPath),
                WallPlaster = AssetDatabase.LoadAssetAtPath<Texture2D>(wallPath),
                HazardStripes = AssetDatabase.LoadAssetAtPath<Texture2D>(hazardPath),
                ExitSign = AssetDatabase.LoadAssetAtPath<Texture2D>(exitPath),
                StairsLocked = AssetDatabase.LoadAssetAtPath<Texture2D>(stairsPath),
                HotelSign = AssetDatabase.LoadAssetAtPath<Texture2D>(hotelPath),
                FlashlightCookie = AssetDatabase.LoadAssetAtPath<Texture2D>(cookiePath),
                BloodStain = AssetDatabase.LoadAssetAtPath<Texture2D>(bloodPath),
                BloodPrints = AssetDatabase.LoadAssetAtPath<Texture2D>(printsPath),

                PbrAct1Floor = LoadAndConfigurePbr("Tiles141"),
                PbrAct1Carpet = LoadAndConfigurePbr("Carpet012"),
                PbrAct1Wall = LoadAndConfigurePbr("Plaster003"),
                PbrAct1Ceiling = LoadAndConfigurePbr("OfficeCeiling001"),
                PbrAct1Steel = LoadAndConfigurePbr("Metal032"),
                PbrAct1DoorWood = LoadAndConfigurePbr("Wood051"),

                PbrAct2Wall = LoadAndConfigurePbr("Plaster002"),
                PbrAct2Floor = LoadAndConfigurePbr("Concrete033"),
                PbrAct2DirtyTiles = LoadAndConfigurePbr("Tiles107"),
                PbrAct2Rust = LoadAndConfigurePbr("Rust004"),
                PbrAct2DarkMetal = LoadAndConfigurePbr("Metal027"),
                PbrBrickWall = LoadAndConfigurePbr("Bricks059"),

                ChainLink = AssetDatabase.LoadAssetAtPath<Texture2D>(chainPath),
                WoodPlanks = AssetDatabase.LoadAssetAtPath<Texture2D>(plankPath),
                StairsOpen = AssetDatabase.LoadAssetAtPath<Texture2D>(stairsOpenPath)
            };
        }

        private static void SavePng(string path, Texture2D tex)
        {
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(path, png);
            Object.DestroyImmediate(tex);
        }

        private static PbrMapSet LoadAndConfigurePbr(string assetId)
        {
            string colPath = $"{PbrDir}/{assetId}/{assetId}_Color.jpg";
            string nrmPath = $"{PbrDir}/{assetId}/{assetId}_NormalGL.jpg";

            ConfigurePbrFile(colPath, isNormal: false);
            ConfigurePbrFile(nrmPath, isNormal: true);

            return new PbrMapSet
            {
                Albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(colPath),
                Normal = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath)
            };
        }

        private static void ConfigurePbrFile(string path, bool isNormal)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            bool dirty = false;
            TextureImporterType targetType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != targetType) { importer.textureType = targetType; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (importer.anisoLevel != 8) { importer.anisoLevel = 8; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (!isNormal && !importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
            if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; dirty = true; }

            if (dirty) importer.SaveAndReimport();
        }

        private static void ConfigureTexture(string path, TextureWrapMode wrap, bool isCookie, bool alphaIsTransparency = false)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            importer.wrapMode = wrap;
            importer.anisoLevel = isCookie ? 0 : 8;
            importer.mipmapEnabled = !isCookie;

            if (isCookie)
            {
                importer.textureType = TextureImporterType.Cookie;
                importer.alphaSource = TextureImporterAlphaSource.FromGrayScale;
                importer.alphaIsTransparency = false;
                importer.borderMipmap = true;
            }
            else
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = alphaIsTransparency;
            }

            importer.SaveAndReimport();
        }

        private static Texture2D BuildBloodStainDecal(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color core = ArtPalette.BloodStainDark;
            Color edge = ArtPalette.BloodStainEdge;

            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    // Elongated dried smear + organic uneven droplets
                    float distMain = Mathf.Sqrt(nx * nx * 0.65f + ny * ny * 1.45f);
                    float blob2 = Mathf.Sqrt((nx - 0.32f) * (nx - 0.32f) * 2.2f + (ny + 0.18f) * (ny + 0.18f) * 2.0f);
                    float blob3 = Mathf.Sqrt((nx + 0.38f) * (nx + 0.38f) * 2.8f + (ny - 0.22f) * (ny - 0.22f) * 2.4f);
                    float n = (Hash(x / 4, y / 4) - 0.5f) * 0.22f + (Hash(x / 10, y / 10) - 0.5f) * 0.28f;
                    float d = Mathf.Min(distMain, Mathf.Min(blob2, blob3)) + n;

                    float borderFade = Mathf.SmoothStep(0.96f, 0.62f, Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny)));
                    float alpha = Mathf.Clamp01(Mathf.SmoothStep(0.72f, 0.26f, d)) * borderFade * 0.88f;
                    Color c = Color.Lerp(edge, core, Mathf.SmoothStep(0.65f, 0.18f, d));
                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildBloodPrintsDecal(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color col = ArtPalette.BloodStainDark;

            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)(size - 1);
                    float a = 0f;
                    // Left & right staggered boot sole silhouettes
                    a = Mathf.Max(a, SoleMask(nx - 0.34f, ny - 0.26f));
                    a = Mathf.Max(a, SoleMask(nx - 0.66f, ny - 0.74f));
                    float grain = (Hash(x / 2, y / 2) - 0.5f) * 0.18f;
                    a = Mathf.Clamp01(a * (0.78f + grain));
                    tex.SetPixel(x, y, new Color(col.r, col.g, col.b, a * 0.88f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static float SoleMask(float dx, float dy)
        {
            // Forefoot oval + heel oval
            float fore = Mathf.Sqrt((dx / 0.085f) * (dx / 0.085f) + ((dy - 0.055f) / 0.095f) * ((dy - 0.055f) / 0.095f));
            float heel = Mathf.Sqrt((dx / 0.072f) * (dx / 0.072f) + ((dy + 0.085f) / 0.062f) * ((dy + 0.085f) / 0.062f));
            float mFore = Mathf.SmoothStep(1.05f, 0.72f, fore);
            float mHeel = Mathf.SmoothStep(1.05f, 0.72f, heel);
            return Mathf.Max(mFore, mHeel);
        }

        private static Texture2D BuildFloorTiles(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            int tilesPerSide = 4;
            int tilePx = size / tilesPerSide;

            Color baseCol = ArtPalette.FloorLinoleum;
            Color groutCol = Color.Lerp(ArtPalette.FloorLinoleum, ArtPalette.AmbientDarkGround, 0.55f);

            for (int y = 0; y < size; y++)
            {
                int ty = y / tilePx;
                int ly = y % tilePx;
                for (int x = 0; x < size; x++)
                {
                    int tx = x / tilePx;
                    int lx = x % tilePx;

                    bool isGrout = lx < 2 || ly < 2 || lx >= tilePx - 1 || ly >= tilePx - 1;
                    if (isGrout)
                    {
                        tex.SetPixel(x, y, groutCol);
                        continue;
                    }

                    // Subtle matte mineral tile variation + soft micro-grain (no plastic glossy bevel glare)
                    float tileShift = (((tx * 7 + ty * 13) % 5) - 2) * 0.011f;
                    float noise = (Hash(x, y) - 0.5f) * 0.032f;
                    float edgeBevel = (lx < 4 || ly < 4) ? 0.006f : 0f;

                    Color c = new Color(
                        Mathf.Clamp01(baseCol.r + tileShift + noise + edgeBevel),
                        Mathf.Clamp01(baseCol.g + tileShift + noise + edgeBevel),
                        Mathf.Clamp01(baseCol.b + tileShift + noise + edgeBevel),
                        1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildCeilingGrid(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            int panelX = size / 4;
            int panelY = size / 2;

            Color panelCol = ArtPalette.CeilingAcoustic;
            Color gridBar = Color.Lerp(ArtPalette.CeilingAcoustic, ArtPalette.WallTrimCharcoal, 0.42f);

            for (int y = 0; y < size; y++)
            {
                int ly = y % panelY;
                for (int x = 0; x < size; x++)
                {
                    int lx = x % panelX;
                    bool isBar = lx < 4 || ly < 4 || lx >= panelX - 3 || ly >= panelY - 3;
                    if (isBar)
                    {
                        tex.SetPixel(x, y, gridBar);
                        continue;
                    }

                    float speckle = (Hash(x / 2, y / 2) - 0.5f) * 0.035f;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(panelCol.r + speckle),
                        Mathf.Clamp01(panelCol.g + speckle),
                        Mathf.Clamp01(panelCol.b + speckle),
                        1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildWallPlaster(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color wall = ArtPalette.WallSterileWhite;
            Color seam = Color.Lerp(wall, ArtPalette.WallTrimCharcoal, 0.14f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Subtle Mirror's Edge / Portal vertical architectural wall panel seams
                    if (x % 256 < 2)
                    {
                        tex.SetPixel(x, y, seam);
                        continue;
                    }

                    // Subtle chalky matte plaster grain so light gradients diffuse organically across walls
                    float grain = (Hash(x, y) - 0.5f) * 0.026f;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(wall.r + grain),
                        Mathf.Clamp01(wall.g + grain),
                        Mathf.Clamp01(wall.b + grain),
                        1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildHazardStripes(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color yellow = ArtPalette.SignalWarning;
            Color dark = ArtPalette.WallTrimCharcoal;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int band = ((x + y) / 28) % 2;
                    tex.SetPixel(x, y, band == 0 ? yellow : dark);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildFlashlightCookie(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);

                    // Realistic LED tactical flashlight: bright soft center + subtle optic ring + feathered spill
                    float core = Mathf.SmoothStep(0.58f, 0.0f, r) * 0.82f;
                    float spill = Mathf.SmoothStep(0.96f, 0.28f, r) * 0.42f;
                    float opticRing = Mathf.Exp(-Mathf.Pow((r - 0.66f) / 0.08f, 2f)) * 0.14f;
                    float mask = Mathf.SmoothStep(1.0f, 0.88f, r);

                    float val = Mathf.Clamp01((core + spill + opticRing) * mask);
                    tex.SetPixel(x, y, new Color(val, val, val, val));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildSignTexture(int width, int height, string text, Color bg, Color fg, bool drawBorder)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool border = drawBorder && (x < 8 || x >= width - 8 || y < 8 || y >= height - 8);
                    tex.SetPixel(x, y, border ? fg : bg);
                }
            }

            // Crisp 5x7 pixel bitmap font scaled cleanly for industrial signage
            int scale = 11;
            int charW = 5 * scale;
            int spacing = 2 * scale;
            int totalW = text.Length * charW + Mathf.Max(0, text.Length - 1) * spacing;
            int startX = (width - totalW) / 2;
            int startY = (height - 7 * scale) / 2;

            for (int c = 0; c < text.Length; c++)
            {
                if (!Font5x7.TryGetValue(char.ToUpperInvariant(text[c]), out string[] rows))
                    continue;

                int ox = startX + c * (charW + spacing);
                for (int r = 0; r < 7; r++)
                {
                    // Texture Y=0 is bottom, row 0 is top
                    int pyBase = startY + (6 - r) * scale;
                    for (int col = 0; col < 5; col++)
                    {
                        if (rows[r][col] != '#') continue;
                        int pxBase = ox + col * scale;
                        for (int sy = 0; sy < scale; sy++)
                            for (int sx = 0; sx < scale; sx++)
                                if (pxBase + sx >= 0 && pxBase + sx < width && pyBase + sy >= 0 && pyBase + sy < height)
                                    tex.SetPixel(pxBase + sx, pyBase + sy, fg);
                    }
                }
            }

            tex.Apply();
            return tex;
        }

        private static float Hash(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7fffffff) / 2147483647f;
        }

        private static Texture2D BuildChainLinkTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color wire = ArtPalette.ChainLinkSteel;
            int cell = 32;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int d1 = (x + y) % cell;
                    int d2 = ((x - y) % cell + cell) % cell;
                    bool onWire = d1 < 6 || d1 >= cell - 2 || d2 < 6 || d2 >= cell - 2;
                    if (onWire)
                    {
                        float shade = 0.78f + 0.22f * ((d1 == 1 || d2 == 1) ? 1f : 0.4f);
                        tex.SetPixel(x, y, new Color(wire.r * shade, wire.g * shade, wire.b * shade, 1f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildWoodPlanksTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color baseWood = ArtPalette.PlankTimberTint;
            for (int y = 0; y < size; y++)
            {
                int plank = y / 64;
                int ly = y % 64;
                float plankTone = ((plank * 17) % 5 - 2) * 0.04f;
                bool seam = ly < 3 || ly >= 62;
                for (int x = 0; x < size; x++)
                {
                    if (seam)
                    {
                        tex.SetPixel(x, y, new Color(0.14f, 0.10f, 0.07f, 1f));
                        continue;
                    }
                    float grain = Mathf.Sin((y + plank * 13) * 0.55f + Hash(x / 16, y / 2) * 2.2f) * 0.045f;
                    float noise = (Hash(x / 2, y) - 0.5f) * 0.05f;
                    float d = plankTone + grain + noise;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(baseWood.r + d),
                        Mathf.Clamp01(baseWood.g + d * 0.85f),
                        Mathf.Clamp01(baseWood.b + d * 0.72f),
                        1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static readonly Dictionary<char, string[]> Font5x7 = new Dictionary<char, string[]>
        {
            ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
            ['X'] = new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" },
            ['I'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "#####" },
            ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
            ['L'] = new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
            ['O'] = new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['C'] = new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." },
            ['K'] = new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
            ['D'] = new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
            ['H'] = new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['S'] = new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
            ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['R'] = new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" }
        };
    }
}

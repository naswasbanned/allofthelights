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

            SavePng(floorPath, BuildFloorTiles(512));
            SavePng(ceilingPath, BuildCeilingGrid(512));
            SavePng(wallPath, BuildWallPlaster(512));
            SavePng(hazardPath, BuildHazardStripes(256));
            SavePng(exitPath, BuildSignTexture(512, 128, "EXIT", ArtPalette.WallTrimCharcoal, ArtPalette.SignalSafeExit, drawBorder: true));
            SavePng(stairsPath, BuildSignTexture(512, 128, "LOCKED", ArtPalette.WallTrimCharcoal, ArtPalette.SignalDanger, drawBorder: true));
            SavePng(hotelPath, BuildSignTexture(512, 128, "HOTEL", ArtPalette.WallTrimCharcoal, ArtPalette.LightElevatorCabin, drawBorder: true));
            SavePng(cookiePath, BuildFlashlightCookie(256));

            AssetDatabase.Refresh();

            ConfigureTexture(floorPath, TextureWrapMode.Repeat, isCookie: false);
            ConfigureTexture(ceilingPath, TextureWrapMode.Repeat, isCookie: false);
            ConfigureTexture(wallPath, TextureWrapMode.Repeat, isCookie: false);
            ConfigureTexture(hazardPath, TextureWrapMode.Repeat, isCookie: false);
            ConfigureTexture(exitPath, TextureWrapMode.Clamp, isCookie: false);
            ConfigureTexture(stairsPath, TextureWrapMode.Clamp, isCookie: false);
            ConfigureTexture(hotelPath, TextureWrapMode.Clamp, isCookie: false);
            ConfigureTexture(cookiePath, TextureWrapMode.Clamp, isCookie: true);

            return new GeneratedTextures
            {
                FloorTiles = AssetDatabase.LoadAssetAtPath<Texture2D>(floorPath),
                CeilingGrid = AssetDatabase.LoadAssetAtPath<Texture2D>(ceilingPath),
                WallPlaster = AssetDatabase.LoadAssetAtPath<Texture2D>(wallPath),
                HazardStripes = AssetDatabase.LoadAssetAtPath<Texture2D>(hazardPath),
                ExitSign = AssetDatabase.LoadAssetAtPath<Texture2D>(exitPath),
                StairsLocked = AssetDatabase.LoadAssetAtPath<Texture2D>(stairsPath),
                HotelSign = AssetDatabase.LoadAssetAtPath<Texture2D>(hotelPath),
                FlashlightCookie = AssetDatabase.LoadAssetAtPath<Texture2D>(cookiePath)
            };
        }

        private static void SavePng(string path, Texture2D tex)
        {
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(path, png);
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureTexture(string path, TextureWrapMode wrap, bool isCookie)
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
            }

            importer.SaveAndReimport();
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
            ['H'] = new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" }
        };
    }
}

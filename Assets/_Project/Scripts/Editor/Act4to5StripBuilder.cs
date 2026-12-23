using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Reusable Editor builder that compiles the 16 approved Act 1-4 HD captures (1280x720)
    /// into TWO high-resolution compressed vertical strips (StripA: Act 4 & 3, StripB: Act 2 & 1
    /// ending with Hotel Lobby — 1024x4096 each = 1024x512 per frame, 4x sharper!) plus a
    /// slower parallax depth strip inside Assets/_Project/Resources/Cutscenes/Act4to5/.
    ///
    /// Menu: All of the Lights -> Build Act 4-5 Scroll Strip & Act 5 Textures
    /// </summary>
    public static class Act4to5StripBuilder
    {
        public const string CaptureDir = "Assets/_Project/Cutscenes/Act4to5";
        public const string ResourceStripDir = "Assets/_Project/Resources/Cutscenes/Act4to5";
        public const string StripDataAssetPath = "Assets/_Project/Cutscenes/Act4to5/Act4to5StripData.asset";
        public const string Act5TexDir = "Assets/_Project/Textures/Act5";
        public const string PreviewPath = "Screenshots/Act4to5_StripPreview.png";

        // Reverse order approved by user: Act 4 first -> Act 3 -> Act 2 -> Act 1 ending with Hotel Lobby!
        public static readonly string[] ReverseFiles =
        {
            "act4_04_f19_helipad.png",
            "act4_03_f16_skybridges.png",
            "act4_02_f15_observatory.png",
            "act4_01_f14_atrium.png",
            "act3_04_f12_spiral.png",
            "act3_03_f11_cages.png",
            "act3_02_f10_watcher.png",
            "act3_01_f10_barricade.png",
            "act2_04_fake_lobby.png",
            "act2_03_f9_collapse.png",
            "act2_02_f7_darkness.png",
            "act2_01_f5_uncanny.png",
            "act1_04_f4_foyer.png",
            "act1_03_f3_corridor.png",
            "act1_02_f1_office.png",
            "act1_01_lobby.png",
        };

        [MenuItem("All of the Lights/Build Act 4-5 Scroll Strip & Act 5 Textures")]
        public static void BuildAllMenu()
        {
            string res = BuildAll();
            Debug.Log($"[Act4to5StripBuilder] {res}");
        }

        public static string BuildAll()
        {
            Directory.CreateDirectory(ResourceStripDir);
            Directory.CreateDirectory(Act5TexDir);
            Directory.CreateDirectory("Screenshots");

            string stripMsg = BuildDualHDStrips();
            string texMsg = BuildAct5Textures();

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureStripImporter($"{ResourceStripDir}/Act4to5_StripA.png", 4096);
            ConfigureStripImporter($"{ResourceStripDir}/Act4to5_StripB.png", 4096);
            ConfigureStripImporter($"{ResourceStripDir}/Act4to5_ParallaxStrip.png", 1024);
            ConfigureColorTexImporter($"{Act5TexDir}/Act5_YellowCarpet_Color.png", 1024);
            ConfigureColorTexImporter($"{Act5TexDir}/Act5_YellowWallpaper_Color.png", 1024);
            ConfigureColorTexImporter($"{Act5TexDir}/Act5_YellowCeiling_Color.png", 512);

            AssetDatabase.SaveAssets();
            return $"{stripMsg} | {texMsg}";
        }

        private static string BuildDualHDStrips()
        {
            const int W = 1024;
            const int H = 4096;
            const int perStrip = 8;
            const int sliceH = H / perStrip; // 512 px crisp HD per frame!
            int total = ReverseFiles.Length;
            var avgColors = new Color[total];

            long bytesA = BuildHalfStrip(0, perStrip, W, H, sliceH, "Act4to5_StripA.png", avgColors);
            long bytesB = BuildHalfStrip(perStrip, perStrip, W, H, sliceH, "Act4to5_StripB.png", avgColors);

            // Build softer vertical atmospheric parallax strip (512x1024) from StripA+StripB sample
            const int PW = 512;
            const int PH = 1024;
            var paraPix = new Color32[PW * PH];
            for (int py = 0; py < PH; py++)
            {
                float t = py / (float)(PH - 1);
                float si = t * total;
                int i0 = Mathf.FloorToInt(si) % total;
                int i1 = (i0 + 1) % total;
                Color c = Color.Lerp(avgColors[i0], avgColors[i1], si - Mathf.Floor(si));
                for (int px = 0; px < PW; px++)
                {
                    float u = px / (float)(PW - 1);
                    float streak = 0.62f + 0.38f * Mathf.Sin(u * Mathf.PI * 6f + t * 2.5f) * Mathf.Sin(u * Mathf.PI);
                    float edge = Mathf.Sin(u * Mathf.PI);
                    float m = streak * (0.35f + 0.65f * edge) * 0.52f;
                    paraPix[py * PW + px] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * m * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * m * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * m * 255f), 0, 255),
                        255);
                }
            }
            var paraTex = new Texture2D(PW, PH, TextureFormat.RGB24, false);
            paraTex.SetPixels32(paraPix);
            paraTex.Apply();
            string paraPath = Path.Combine(ResourceStripDir, "Act4to5_ParallaxStrip.png");
            File.WriteAllBytes(paraPath, paraTex.EncodeToPNG());
            long bytesP = new FileInfo(paraPath).Length;
            UnityEngine.Object.DestroyImmediate(paraTex);

            // Create / update StripData asset
            var data = AssetDatabase.LoadAssetAtPath<Act4to5StripData>(StripDataAssetPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<Act4to5StripData>();
                AssetDatabase.CreateAsset(data, StripDataAssetPath);
            }
            data.orderedFileNames = (string[])ReverseFiles.Clone();
            data.sliceAverageColors = avgColors;
            EditorUtility.SetDirty(data);

            return $"StripA={bytesA / 1024}KB, StripB={bytesB / 1024}KB, Parallax={bytesP / 1024}KB (1024x512 HD/frame)";
        }

        private static long BuildHalfStrip(int startIdx, int count, int W, int H, int sliceH, string outName, Color[] avgColors)
        {
            var outPix = new Color32[W * H];
            const int slabBandPx = 22; // Dark concrete shaft floor-slab seam between each floor!

            for (int localIdx = 0; localIdx < count; localIdx++)
            {
                int i = startIdx + localIdx;
                string fname = ReverseFiles[i];
                string full = Path.Combine(CaptureDir, fname);
                if (!File.Exists(full))
                    throw new FileNotFoundException($"Missing capture file: {full}");

                var src = new Texture2D(2, 2, TextureFormat.RGB24, false);
                src.LoadImage(File.ReadAllBytes(full), markNonReadable: false);
                int sw = src.width;
                int sh = src.height;
                var sp = src.GetPixels32();

                bool trimRight = fname == "act1_02_f1_office.png" || fname == "act4_01_f14_atrium.png" || fname == "act4_04_f19_helipad.png";
                int effSw = trimRight ? Mathf.RoundToInt(sw * 0.94f) : sw;

                // Subtle luminance lift only for pitch-dark shots (Watcher & Spiral)
                float lumSum = 0f;
                for (int p = 0; p < sp.Length; p += 13)
                    lumSum += (0.2126f * sp[p].r + 0.7152f * sp[p].g + 0.0722f * sp[p].b) / 255f;
                float avgLum = lumSum / Mathf.Max(1, sp.Length / 13);
                float boost = avgLum < 0.085f ? 1.48f : 1.0f;
                float lift = avgLum < 0.085f ? 0.01f : 0.0f;

                float ar = 0f, ag = 0f, ab = 0f;
                int samples = 0;

                // Pack index localIdx=0 at TOP (highest y -> Unity v=1) down to localIdx=7 at BOTTOM (v=0)
                int yBase = H - (localIdx + 1) * sliceH;

                for (int dy = 0; dy < sliceH; dy++)
                {
                    // Soft concrete floor-slab divider darkness near top/bottom edge of each floor opening!
                    float edgeDist = Mathf.Min(dy, sliceH - 1 - dy);
                    float slabShade = edgeDist < slabBandPx
                        ? Mathf.SmoothStep(0.06f, 1.0f, edgeDist / (float)slabBandPx)
                        : 1.0f;

                    float sv = dy / (float)(sliceH - 1);
                    int row = (yBase + dy) * W;
                    for (int dx = 0; dx < W; dx++)
                    {
                        float su = dx / (float)(W - 1);
                        Color c = SampleBilinear(sp, sw, sh, su * (effSw - 1), sv * (sh - 1));
                        float r = Mathf.Clamp01(c.r * boost + lift);
                        float g = Mathf.Clamp01(c.g * boost + lift);
                        float b = Mathf.Clamp01(c.b * boost + lift);

                        if ((dx & 15) == 0 && (dy & 15) == 0)
                        {
                            ar += r; ag += g; ab += b; samples++;
                        }

                        // Subtle dark door-edge ambient occlusion inside the concrete shaft
                        float xN = Mathf.Abs(su * 2f - 1f);
                        float xShade = xN > 0.80f ? Mathf.Lerp(1.0f, 0.35f, (xN - 0.80f) / 0.20f) : 1.0f;
                        float s = slabShade * xShade;

                        outPix[row + dx] = new Color32(
                            (byte)Mathf.Clamp(Mathf.RoundToInt(r * s * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(g * s * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(b * s * 255f), 0, 255),
                            255);
                    }
                }

                avgColors[i] = new Color(ar / samples, ag / samples, ab / samples, 1f);
                UnityEngine.Object.DestroyImmediate(src);
            }

            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.SetPixels32(outPix);
            tex.Apply();
            string outPath = Path.Combine(ResourceStripDir, outName);
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            long len = new FileInfo(outPath).Length;
            UnityEngine.Object.DestroyImmediate(tex);
            return len;
        }

        private static string BuildAct5Textures()
        {
            BuildRecoloredTexture(
                "Assets/_Project/Textures/PBR/Carpet012/Carpet012_Color.jpg",
                Path.Combine(Act5TexDir, "Act5_YellowCarpet_Color.png"),
                1024,
                (lum, u, v) =>
                {
                    float ln = Mathf.Clamp01((lum - 0.09f) / 0.36f);
                    ln = 0.28f + 0.72f * ln;
                    float damp = 0.85f + 0.22f * SeamlessDamp(u, v);
                    float crev = Mathf.Clamp01(1f - ln);
                    float r = Mathf.Clamp01(ln * damp * 0.86f * (1f - 0.20f * crev) + crev * 0.09f);
                    float g = Mathf.Clamp01(ln * damp * 0.76f * (1f - 0.22f * crev) + crev * 0.07f);
                    float b = Mathf.Clamp01(ln * damp * 0.26f * (1f - 0.26f * crev) + crev * 0.01f);
                    return new Color(r, g, b, 1f);
                });

            BuildRecoloredTexture(
                "Assets/_Project/Textures/PBR/Plaster002/Plaster002_Color.jpg",
                Path.Combine(Act5TexDir, "Act5_YellowWallpaper_Color.png"),
                1024,
                (lum, u, v) =>
                {
                    float ln = Mathf.Clamp01(0.76f + (lum - 0.78f) * 1.45f);
                    float seamU = Mathf.Repeat(u * 4f, 1f);
                    float seam = 1f - 0.035f * Mathf.Exp(-Mathf.Pow(seamU * 52f, 2f));
                    float age = 0.91f + 0.12f * SeamlessDamp(u, v);
                    float m = ln * seam * age;
                    return new Color(Mathf.Clamp01(m * 0.90f), Mathf.Clamp01(m * 0.85f), Mathf.Clamp01(m * 0.45f), 1f);
                });

            BuildRecoloredTexture(
                "Assets/_Project/Textures/PBR/OfficeCeiling001/OfficeCeiling001_Color.jpg",
                Path.Combine(Act5TexDir, "Act5_YellowCeiling_Color.png"),
                512,
                (lum, u, v) =>
                {
                    float m = Mathf.Clamp01(0.32f + lum * 0.68f);
                    return new Color(Mathf.Clamp01(m * 0.80f), Mathf.Clamp01(m * 0.75f), Mathf.Clamp01(m * 0.39f), 1f);
                });

            return "Act5 textures updated";
        }

        private static float SeamlessDamp(float u, float v)
        {
            const float tau = Mathf.PI * 2f;
            return Mathf.Clamp01(
                0.5f
                + 0.22f * Mathf.Sin(tau * u + 0.4f) * Mathf.Cos(tau * v - 0.8f)
                + 0.16f * Mathf.Sin(2f * tau * u - 1.2f) * Mathf.Sin(tau * v + 1.1f)
                + 0.12f * Mathf.Cos(tau * (u + v) + 2.0f));
        }

        private static void BuildRecoloredTexture(string srcPath, string dstPath, int size, Func<float, float, float, Color> mapFn)
        {
            var src = new Texture2D(2, 2, TextureFormat.RGB24, false);
            src.LoadImage(File.ReadAllBytes(srcPath), markNonReadable: false);
            int sw = src.width, sh = src.height;
            var sp = src.GetPixels32();

            var dst = new Texture2D(size, size, TextureFormat.RGB24, false);
            var dp = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    Color c = SampleBilinear(sp, sw, sh, u * (sw - 1), v * (sh - 1));
                    float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                    Color mapped = mapFn(lum, u, v);
                    dp[y * size + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(mapped.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(mapped.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(mapped.b * 255f), 0, 255),
                        255);
                }
            }
            dst.SetPixels32(dp);
            dst.Apply();
            File.WriteAllBytes(dstPath, dst.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(src);
            UnityEngine.Object.DestroyImmediate(dst);
        }

        private static Color SampleBilinear(Color32[] pix, int w, int h, float x, float y)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(x), 0, w - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(y), 0, h - 1);
            int x1 = Mathf.Min(x0 + 1, w - 1);
            int y1 = Mathf.Min(y0 + 1, h - 1);
            float tx = Mathf.Clamp01(x - x0);
            float ty = Mathf.Clamp01(y - y0);

            Color32 c00 = pix[y0 * w + x0];
            Color32 c10 = pix[y0 * w + x1];
            Color32 c01 = pix[y1 * w + x0];
            Color32 c11 = pix[y1 * w + x1];

            float r = Mathf.Lerp(Mathf.Lerp(c00.r, c10.r, tx), Mathf.Lerp(c01.r, c11.r, tx), ty) / 255f;
            float g = Mathf.Lerp(Mathf.Lerp(c00.g, c10.g, tx), Mathf.Lerp(c01.g, c11.g, tx), ty) / 255f;
            float b = Mathf.Lerp(Mathf.Lerp(c00.b, c10.b, tx), Mathf.Lerp(c01.b, c11.b, tx), ty) / 255f;
            return new Color(r, g, b, 1f);
        }

        private static void ConfigureStripImporter(string assetPath, int maxSize)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapModeU = TextureWrapMode.Clamp;
            imp.wrapModeV = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 4;
            imp.mipmapEnabled = true;
            imp.isReadable = false;
            imp.maxTextureSize = maxSize;
            imp.textureCompression = TextureImporterCompression.Compressed;
            imp.SaveAndReimport();
        }

        private static void ConfigureColorTexImporter(string assetPath, int maxSize)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.mipmapEnabled = true;
            imp.isReadable = false;
            imp.maxTextureSize = maxSize;
            imp.textureCompression = TextureImporterCompression.Compressed;
            imp.SaveAndReimport();
        }
    }
}

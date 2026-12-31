using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using U = AllOfTheLights.Editor.Act5RealmGeometryUtil;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Builds the Act 6 Limitless Pure-White Expanse & Wave 1 Shader/Texture Test Floor:
    ///   - Generates procedural seamless Wave 1 PBR textures (TEX-20 Sterile White Architecture, TEX-21 3-Lift Skins)
    ///   - Wires Wave 1 custom URP shaders (SHD-03 Act7_ThermalWhitening, SHD-04A Act7_PurgeBeam, SHD-04B Act7_WhiteBurnDissolve)
    ///   - Builds Unity prefabs for all 4 Wave 1 Blender FBXs (3D-32, 3D-33, 3D-34A, 3D-34B)
    ///   - Builds Floor_Act6_TestLab.prefab (420m limitless pure-white expanse + Act 6 F1 3-Lift Threshold Plot +
    ///     Interactive Thermal Whitening Pavilion + Interactive Purge Beam & Dissolve Gantry + Material Swatch Gallery)
    ///   - Registers FloorDef_29_Act6_TestLab.asset into GameLoopManager.floorSequence (accessible via [Tab] Floor Preview!)
    ///
    /// Menu: All of the Lights -> Build Act 6 Limitless Test Floor & Wave 1 Shaders
    /// </summary>
    public static class Act6TestLabBuilder
    {
        private const string TexDir     = "Assets/_Project/Textures/Act6_7";
        private const string MatDir     = "Assets/_Project/Materials/Act6_7";
        private const string ModelDir   = "Assets/_Project/Models/Act6_7";
        private const string PropDir    = "Assets/_Project/Prefabs/Act6_7";
        private const string FloorDir   = "Assets/_Project/Prefabs/Floors";
        private const string CfgDir     = "Assets/_Project/ScriptableObjects";
        private const string DefDir     = "Assets/_Project/ScriptableObjects/Floors";
        private const string ScenePath  = "Assets/_Project/Scenes/Greybox_CoreLoop.unity";

        [MenuItem("All of the Lights/Build Act 6 Limitless Test Floor & Wave 1 Shaders")]
        public static void BuildMenu()
        {
            string msg = BuildAll();
            Debug.Log($"[Act6TestLabBuilder] {msg}");
        }

        public static string BuildAll()
        {
            EnsureDir(TexDir);
            EnsureDir(MatDir);
            EnsureDir(PropDir);

            // 1. Generate Wave 1 Seamless PBR Textures (TEX-20 & TEX-21)
            GenerateWave1Textures();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureWave1TextureImporters();

            // 2. Build Realm of The Light Materials & Wave 1 Shader Materials
            var mats = BuildWave1Materials();

            // 3. Build Unity Prop Prefabs from Blender Wave 1 FBXs (3D-32, 3D-33, 3D-34A, 3D-34B)
            var prefabs = BuildWave1PropPrefabs(mats);

            // 4. Build Limitless Pure-White Act 6 Testing Floor + FloorDefinitionSO
            var def = BuildAct6TestFloor(mats, prefabs);

            // 5. Append FloorDef_29_Act6_TestLab to GameLoopManager.floorSequence (non-destructive!)
            WireTestFloorIntoSequence(def);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            return $"Built Act 6 Limitless Test Floor ({def.floorDisplayCode} · {def.floorTitle}), 4 Wave 1 prop prefabs, TEX-20/21 textures & SHD-03/04 materials!";
        }

        private static void EnsureDir(string assetPath)
        {
            string full = Path.GetFullPath(assetPath);
            if (!Directory.Exists(full)) Directory.CreateDirectory(full);
        }

        // =====================================================================
        // 1. PROCEDURAL SEAMLESS WAVE 1 TEXTURES (TEX-20 & TEX-21)
        // =====================================================================
        private static void GenerateWave1Textures()
        {
            // TEX-20A: Crisp 1024x1024 Seamless Architectural Ceramic Wall Panel (ultra-sharp close-up!)
            WritePng($"{TexDir}/Tex_Act6_CeramicPanel_Albedo.png", 1024, 1024, t =>
            {
                Color baseCol = new Color(0.958f, 0.965f, 0.976f, 1f);
                Color seamCol = new Color(0.865f, 0.880f, 0.900f, 1f);
                Color hiCol   = new Color(0.988f, 0.992f, 0.998f, 1f);
                for (int y = 0; y < 1024; y++)
                {
                    for (int x = 0; x < 1024; x++)
                    {
                        float micro = (Mathf.PerlinNoise(x * 0.025f, y * 0.025f) - 0.5f) * 0.008f;
                        bool seam = (x < 3 || x > 1021 || y < 3 || y > 1021 || (x >= 510 && x <= 513));
                        bool bevelHi = (x == 4 || y == 4 || x == 514);
                        Color c = seam ? seamCol : (bevelHi ? hiCol : new Color(baseCol.r + micro, baseCol.g + micro, baseCol.b + micro, 1f));
                        t.SetPixel(x, y, c);
                    }
                }
            });

            WritePng($"{TexDir}/Tex_Act6_CeramicPanel_Normal.png", 1024, 1024, t =>
            {
                Color flat = new Color(0.5f, 0.5f, 1.0f, 1f);
                for (int y = 0; y < 1024; y++)
                {
                    for (int x = 0; x < 1024; x++)
                    {
                        float nx = 0.5f, ny = 0.5f;
                        if (x == 2 || x == 510) nx = 0.34f;
                        else if (x == 4 || x == 513) nx = 0.66f;
                        if (y == 2) ny = 0.34f;
                        else if (y == 4) ny = 0.66f;
                        t.SetPixel(x, y, (nx == 0.5f && ny == 0.5f) ? flat : new Color(nx, ny, 0.97f, 1f));
                    }
                }
            });

            // TEX-20B: Seamless Anodized Porcelain Horizon Floor Tile (512x512 Albedo + Normal)
            // Ultra-clean subtle expansion lines so the limitless white floor gives speed/depth cues without breaking infinity!
            WritePng($"{TexDir}/Tex_Act6_PorcelainFloor_Albedo.png", 512, 512, t =>
            {
                Color baseCol = new Color(0.955f, 0.963f, 0.976f, 1f);
                Color seamCol = new Color(0.878f, 0.892f, 0.912f, 1f);
                for (int y = 0; y < 512; y++)
                {
                    for (int x = 0; x < 512; x++)
                    {
                        float sheen = (Mathf.PerlinNoise(x * 0.015f, y * 0.015f) - 0.5f) * 0.016f;
                        bool seam = (x < 2 || y < 2 || (x == 256) || (y == 256));
                        Color c = seam ? seamCol : new Color(baseCol.r + sheen, baseCol.g + sheen, baseCol.b + sheen, 1f);
                        t.SetPixel(x, y, c);
                    }
                }
            });

            WritePng($"{TexDir}/Tex_Act6_PorcelainFloor_Normal.png", 512, 512, t =>
            {
                Color flat = new Color(0.5f, 0.5f, 1.0f, 1f);
                for (int y = 0; y < 512; y++)
                {
                    for (int x = 0; x < 512; x++)
                    {
                        float nx = 0.5f, ny = 0.5f;
                        if (x == 1 || x == 255) nx = 0.36f;
                        else if (x == 3 || x == 257) nx = 0.64f;
                        if (y == 1 || y == 255) ny = 0.36f;
                        else if (y == 3 || y == 257) ny = 0.64f;
                        t.SetPixel(x, y, (nx == 0.5f && ny == 0.5f) ? flat : new Color(nx, ny, 0.98f, 1f));
                    }
                }
            });

            // TEX-20C: Frosted Light Diffuser Grid
            WritePng($"{TexDir}/Tex_Act6_FrostedDiffuser_Albedo.png", 256, 256, t =>
            {
                for (int y = 0; y < 256; y++)
                {
                    for (int x = 0; x < 256; x++)
                    {
                        bool rib = (x % 32 == 0 || y % 32 == 0);
                        float frost = Mathf.PerlinNoise(x * 0.18f, y * 0.18f) * 0.04f;
                        Color c = rib
                            ? new Color(0.84f, 0.89f, 0.94f, 1f)
                            : new Color(0.95f + frost, 0.97f + frost * 0.7f, 1.0f, 1f);
                        t.SetPixel(x, y, c);
                    }
                }
            });

            // TEX-21A: Stark Crimson/White Light Lift Lock Plate ("CONTAMINATED — ACCESS DENIED")
            WritePng($"{TexDir}/Tex_Act6_ContaminatedPlate.png", 1024, 256, t =>
            {
                U.FillRect(t, 0, 0, 1024, 256, new Color(0.09f, 0.01f, 0.015f, 1f));
                Color red = new Color(0.92f, 0.08f, 0.10f, 1f);
                Color bright = new Color(0.98f, 0.88f, 0.88f, 1f);
                U.FillRect(t, 12, 12, 1000, 10, red);
                U.FillRect(t, 12, 234, 1000, 10, red);
                U.FillRect(t, 12, 12, 10, 232, red);
                U.FillRect(t, 1002, 12, 10, 232, red);
                U.DrawPixelText(t, "CONTAMINATED", 184, 132, 9, red);
                U.DrawPixelText(t, "LIGHT LIFT LOCKED - PURIFICATION REQUIRED", 74, 52, 4, bright);
            });

            // TEX-21B: Limbus Neutral-to-Cracked Dual-Polarity Surface (Pearl White with Spreading Dark-Ink Veins)
            WritePng($"{TexDir}/Tex_Act6_LimbusCracks_Albedo.png", 512, 512, t =>
            {
                Color pearl = new Color(0.86f, 0.88f, 0.91f, 1f);
                Color ink   = new Color(0.05f, 0.055f, 0.07f, 1f);
                for (int y = 0; y < 512; y++)
                {
                    for (int x = 0; x < 512; x++)
                    {
                        float u = x / 512f, v = y / 512f;
                        float n1 = Mathf.Abs(Mathf.PerlinNoise(u * 6.5f + 1.2f, v * 6.5f + 2.7f) - 0.5f);
                        float n2 = Mathf.Abs(Mathf.PerlinNoise(u * 15f + 7.1f, v * 15f + 3.4f) - 0.5f);
                        float crack = Mathf.Clamp01(1f - Mathf.Min(n1 * 18f, n2 * 14f + 0.25f));
                        // Fade cracks softly toward upper edge so top stays cleaner pearl and lower spreads dark veins
                        float bias = Mathf.Clamp01(1.15f - v * 0.95f);
                        float m = Mathf.SmoothStep(0.35f, 0.88f, crack * bias);
                        t.SetPixel(x, y, Color.Lerp(pearl, ink, m));
                    }
                }
            });

            // Signage plaques for Test Lab zones
            WritePng($"{TexDir}/Tex_Act6_Label_Thermal.png", 512, 128, t =>
            {
                U.FillRect(t, 0, 0, 512, 128, new Color(0.95f, 0.97f, 0.99f, 1f));
                U.FillRect(t, 8, 8, 496, 5, new Color(0.18f, 0.22f, 0.28f, 1f));
                U.DrawPixelText(t, "SHD-03 THERMAL WHITENING", 24, 72, 3, new Color(0.10f, 0.14f, 0.20f, 1f));
                U.DrawPixelText(t, "USE 3D-32 SWITCH [E]", 64, 30, 3, new Color(0.24f, 0.36f, 0.52f, 1f));
            });

            WritePng($"{TexDir}/Tex_Act6_Label_Purge.png", 512, 128, t =>
            {
                U.FillRect(t, 0, 0, 512, 128, new Color(0.95f, 0.97f, 0.99f, 1f));
                U.FillRect(t, 8, 8, 496, 5, new Color(0.18f, 0.22f, 0.28f, 1f));
                U.DrawPixelText(t, "SHD-04 PURGE BEAM + DISSOLVE", 14, 72, 3, new Color(0.10f, 0.14f, 0.20f, 1f));
                U.DrawPixelText(t, "USE 3D-34A PRISM [E]", 68, 30, 3, new Color(0.24f, 0.36f, 0.52f, 1f));
            });

            // Overhead Digital Display Readouts matching the original Limbus Lift's '000?' display!
            WritePng($"{TexDir}/Tex_Act6_Display_Dark.png", 512, 192, t =>
            {
                U.FillRect(t, 0, 0, 512, 192, new Color(0.03f, 0.025f, 0.03f, 1f));
                Color crim = new Color(0.96f, 0.22f, 0.24f, 1f);
                U.DrawPixelText(t, "NOX", 164, 54, 12, crim);
            });

            WritePng($"{TexDir}/Tex_Act6_Display_Light.png", 512, 192, t =>
            {
                U.FillRect(t, 0, 0, 512, 192, new Color(0.94f, 0.96f, 0.99f, 1f));
                Color red = new Color(0.86f, 0.10f, 0.12f, 1f);
                U.DrawPixelText(t, "LUX", 164, 54, 12, red);
            });
        }

        private static void WritePng(string assetPath, int w, int h, System.Action<Texture2D> paint)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            paint(tex);
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(assetPath), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureWave1TextureImporters()
        {
            string[] normals = {
                $"{TexDir}/Tex_Act6_CeramicPanel_Normal.png",
                $"{TexDir}/Tex_Act6_PorcelainFloor_Normal.png"
            };
            foreach (string p in normals)
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti == null) continue;
                ti.textureType = TextureImporterType.NormalMap;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Trilinear;
                ti.SaveAndReimport();
            }

            string[] albedos = {
                $"{TexDir}/Tex_Act6_CeramicPanel_Albedo.png",
                $"{TexDir}/Tex_Act6_PorcelainFloor_Albedo.png",
                $"{TexDir}/Tex_Act6_FrostedDiffuser_Albedo.png",
                $"{TexDir}/Tex_Act6_ContaminatedPlate.png",
                $"{TexDir}/Tex_Act6_LimbusCracks_Albedo.png",
                $"{TexDir}/Tex_Act6_Label_Thermal.png",
                $"{TexDir}/Tex_Act6_Label_Purge.png",
                $"{TexDir}/Tex_Act6_Display_Dark.png",
                $"{TexDir}/Tex_Act6_Display_Light.png"
            };
            foreach (string p in albedos)
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.wrapMode = p.Contains("Plate") || p.Contains("Label") || p.Contains("Display") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Trilinear;
                ti.anisoLevel = 8;
                ti.SaveAndReimport();
            }
        }

        // =====================================================================
        // 2. MATERIALS LIBRARY (WAVE 1 PROPS + TEX-20/21 + SHD-03/04)
        // =====================================================================
        private struct Wave1Mats
        {
            public Material ceramicWhite;
            public Material satinPlatinum;
            public Material polishedChrome;
            public Material recessSlate;
            public Material tactileGrip;
            public Material opticPrism;
            public Material emissivePure;
            public Material emissiveHeat;

            public Material porcelainFloor;
            public Material ceramicWall;
            public Material frostedDiffuser;
            public Material contaminatedPlate;
            public Material limbusCracks;
            public Material darkLiftObsidian;
            public Material darkLiftRecess;
            public Material darkLiftPanel;
            public Material darkLiftTrimCrimson;
            public Material darkLiftLantern;
            public Material darkLiftCeilEmit;
            public Material darkLiftMirror;
            public Material darkLiftDisplay;

            public Material lightLiftLanternRed;
            public Material lightLiftLanternOpen;
            public Material lightLiftCeilEmit;
            public Material lightLiftMirror;
            public Material lightLiftDisplay;

            public Material seamDarkTear;
            public Material seamLightCore;

            public Material thermalWall;
            public Material thermalFloor;
            public Material purgeBeam;
            public Material whiteBurnDissolve;

            public Material labelThermal;
            public Material labelPurge;
        }

        private static Material MakeUrpLit(string path, Color color, float smoothness, float metallic,
            string baseMapPath = null, string normalMapPath = null, Vector2? tiling = null, float bumpScale = 0.5f,
            Color? emission = null, bool transparent = false)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(lit);
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = lit;
            }

            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);

            if (!string.IsNullOrEmpty(baseMapPath))
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(baseMapPath);
                m.SetTexture("_BaseMap", tex);
                if (tiling.HasValue) m.SetTextureScale("_BaseMap", tiling.Value);
            }
            else
            {
                m.SetTexture("_BaseMap", null);
            }

            if (!string.IsNullOrEmpty(normalMapPath))
            {
                var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(normalMapPath);
                m.SetTexture("_BumpMap", nrm);
                m.SetFloat("_BumpScale", bumpScale);
                if (tiling.HasValue) m.SetTextureScale("_BumpMap", tiling.Value);
                m.EnableKeyword("_NORMALMAP");
            }
            else
            {
                m.SetTexture("_BumpMap", null);
                m.DisableKeyword("_NORMALMAP");
            }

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

            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                // Crucial URP fix: bind _EmissionMap to base texture when present so ONLY bright letters/details glow (never wash out dark sign backgrounds!)
                if (!string.IsNullOrEmpty(baseMapPath))
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(baseMapPath);
                    m.SetTexture("_EmissionMap", tex);
                    if (tiling.HasValue) m.SetTextureScale("_EmissionMap", tiling.Value);
                }
                else
                {
                    m.SetTexture("_EmissionMap", null);
                }
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
                m.SetTexture("_EmissionMap", null);
            }

            EditorUtility.SetDirty(m);
            return m;
        }

        private static Wave1Mats BuildWave1Materials()
        {
            var r = new Wave1Mats();

            // Shared Realm of The Light Prop PBR Materials (matches Blender slot names)
            r.ceramicWhite   = MakeUrpLit($"{MatDir}/Mat_Light_CeramicWhite.mat",   new Color(0.95f, 0.96f, 0.98f), 0.68f, 0.00f);
            r.satinPlatinum  = MakeUrpLit($"{MatDir}/Mat_Light_SatinPlatinum.mat",  new Color(0.84f, 0.87f, 0.91f), 0.78f, 0.84f);
            r.polishedChrome = MakeUrpLit($"{MatDir}/Mat_Light_PolishedChrome.mat", new Color(0.93f, 0.95f, 0.98f), 0.92f, 0.95f);
            r.recessSlate    = MakeUrpLit($"{MatDir}/Mat_Light_RecessSlate.mat",    new Color(0.11f, 0.13f, 0.16f), 0.42f, 0.35f);
            r.tactileGrip    = MakeUrpLit($"{MatDir}/Mat_Light_TactileGrip.mat",    new Color(0.18f, 0.21f, 0.25f), 0.24f, 0.05f);
            r.opticPrism     = MakeUrpLit($"{MatDir}/Mat_Light_OpticPrism.mat",     new Color(0.84f, 0.95f, 1.00f, 0.56f), 0.95f, 0.08f,
                                          emission: new Color(0.72f, 0.91f, 1.0f) * 0.45f, transparent: true);
            r.emissivePure   = MakeUrpLit($"{MatDir}/Mat_Light_EmissivePure.mat",   new Color(0.96f, 0.99f, 1.00f), 0.85f, 0.00f,
                                          emission: new Color(0.92f, 0.98f, 1.00f) * 2.2f);
            r.emissiveHeat   = MakeUrpLit($"{MatDir}/Mat_Light_EmissiveHeat.mat",   new Color(1.00f, 0.88f, 0.65f), 0.80f, 0.00f,
                                          emission: new Color(1.00f, 0.74f, 0.36f) * 2.4f);

            // TEX-20 & TEX-21 Architectural Materials
            r.porcelainFloor    = MakeUrpLit($"{MatDir}/Mat_Act6_AnodizedPorcelain.mat", new Color(0.965f, 0.972f, 0.985f), 0.46f, 0.04f,
                                             $"{TexDir}/Tex_Act6_PorcelainFloor_Albedo.png", $"{TexDir}/Tex_Act6_PorcelainFloor_Normal.png", new Vector2(80f, 80f), 0.22f);
            r.ceramicWall       = MakeUrpLit($"{MatDir}/Mat_Act6_SeamlessCeramic.mat",   new Color(0.960f, 0.968f, 0.980f), 0.38f, 0.00f,
                                             $"{TexDir}/Tex_Act6_CeramicPanel_Albedo.png", $"{TexDir}/Tex_Act6_CeramicPanel_Normal.png", new Vector2(2f, 2f), 0.38f);
            r.frostedDiffuser   = MakeUrpLit($"{MatDir}/Mat_Act6_FrostedDiffuser.mat",   Color.white, 0.62f, 0.00f,
                                             $"{TexDir}/Tex_Act6_FrostedDiffuser_Albedo.png", null, new Vector2(2f, 2f), 0f,
                                             emission: new Color(0.90f, 0.95f, 1.00f) * 1.15f);
            r.contaminatedPlate = MakeUrpLit($"{MatDir}/Mat_Act6_ContaminatedPlate.mat", Color.white, 0.45f, 0.05f,
                                             $"{TexDir}/Tex_Act6_ContaminatedPlate.png", null, Vector2.one, 0f,
                                             emission: new Color(1.45f, 1.35f, 1.35f));
            r.limbusCracks      = MakeUrpLit($"{MatDir}/Mat_Act6_LimbusCracks.mat",      Color.white, 0.42f, 0.08f,
                                             $"{TexDir}/Tex_Act6_LimbusCracks_Albedo.png", null, new Vector2(1f, 2f), 0f);
            r.darkLiftObsidian     = MakeUrpLit($"{MatDir}/Mat_Act6_DarkLiftObsidian.mat",    new Color(0.055f, 0.060f, 0.072f), 0.36f, 0.25f);
            r.darkLiftRecess       = MakeUrpLit($"{MatDir}/Mat_Act6_DarkLiftRecess.mat",      new Color(0.025f, 0.028f, 0.036f), 0.18f, 0.12f);
            r.darkLiftPanel        = MakeUrpLit($"{MatDir}/Mat_Act6_DarkLiftPanel.mat",       new Color(0.115f, 0.125f, 0.148f), 0.56f, 0.72f);
            r.darkLiftTrimCrimson  = MakeUrpLit($"{MatDir}/Mat_Act6_DarkLiftTrimCrimson.mat", new Color(0.56f,  0.11f,  0.13f),  0.68f, 0.78f);
            r.darkLiftLantern      = MakeUrpLit($"{MatDir}/Mat_Act6_DarkLiftLantern.mat",     new Color(0.95f,  0.18f,  0.20f),  0.85f, 0.05f,
                                                emission: new Color(0.95f, 0.14f, 0.16f) * 1.45f);
            r.darkLiftCeilEmit     = MakeUrpLit($"{MatDir}/Mat_Act6_DarkLiftCeilEmit.mat",    new Color(0.45f,  0.16f,  0.16f),  0.30f, 0.00f,
                                                emission: new Color(0.55f, 0.14f, 0.14f) * 0.95f);
            r.darkLiftMirror       = MakeUrpLit($"{MatDir}/Mat_Act6_DarkLiftMirror.mat",      new Color(0.08f,  0.09f,  0.11f),  0.94f, 0.92f);
            r.darkLiftDisplay      = MakeUrpLit($"{MatDir}/Mat_Act6_DarkLiftDisplay.mat",     Color.white, 0.45f, 0.05f,
                                                $"{TexDir}/Tex_Act6_Display_Dark.png", null, Vector2.one, 0f,
                                                emission: new Color(1.65f, 1.35f, 1.35f));

            r.lightLiftLanternRed  = MakeUrpLit($"{MatDir}/Mat_Act6_LightLiftLanternRed.mat",  new Color(0.95f,  0.12f,  0.14f),  0.85f, 0.05f,
                                                emission: new Color(0.92f, 0.10f, 0.12f) * 1.45f);
            r.lightLiftLanternOpen = MakeUrpLit($"{MatDir}/Mat_Act6_LightLiftLanternOpen.mat", new Color(0.84f,  1.00f,  0.94f),  0.85f, 0.05f,
                                                emission: new Color(0.55f, 1.00f, 0.88f) * 1.95f);
            r.lightLiftCeilEmit    = MakeUrpLit($"{MatDir}/Mat_Act6_LightLiftCeilEmit.mat",    new Color(0.98f,  0.99f,  1.00f),  0.40f, 0.00f,
                                                emission: new Color(0.95f, 0.98f, 1.00f) * 1.65f);
            r.lightLiftMirror      = MakeUrpLit($"{MatDir}/Mat_Act6_LightLiftMirror.mat",      new Color(0.92f,  0.95f,  0.98f),  0.96f, 0.94f);
            r.lightLiftDisplay     = MakeUrpLit($"{MatDir}/Mat_Act6_LightLiftDisplay.mat",     Color.white, 0.45f, 0.05f,
                                                $"{TexDir}/Tex_Act6_Display_Light.png", null, Vector2.one, 0f,
                                                emission: new Color(1.15f, 1.15f, 1.18f));

            r.seamDarkTear         = MakeUrpLit($"{MatDir}/Mat_Act6_SeamDarkTear.mat",         new Color(0.004f, 0.004f, 0.006f), 0.02f, 0.00f);
            r.seamLightCore        = MakeUrpLit($"{MatDir}/Mat_Act6_SeamLightCore.mat",        new Color(1.00f,  0.995f, 0.980f), 0.90f, 0.00f,
                                                emission: new Color(1.00f, 0.97f, 0.90f) * 4.20f);

            // SHD-03: Thermal Whitening Shader Materials (Dark concrete/plaster -> 100% shadowless pure white!)
            Shader shdThermal = Shader.Find("AllOfTheLights/Act7_ThermalWhitening");
            r.thermalWall = CreateCustomMat($"{MatDir}/Mat_SHD03_ThermalWall.mat", shdThermal, m =>
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/PBR/Plaster003_1K-JPG_Color.jpg")
                       ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Tex_Act6_CeramicPanel_Albedo.png");
                var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/PBR/Plaster003_1K-JPG_NormalGL.jpg")
                       ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Tex_Act6_CeramicPanel_Normal.png");
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", new Vector2(2.5f, 1.5f));
                m.SetTexture("_BumpMap", nrm);
                m.SetColor("_BaseColor", new Color(0.24f, 0.25f, 0.28f, 1f));
                m.SetFloat("_BumpScale", 0.75f);
                m.SetFloat("_Smoothness", 0.22f);
                m.SetFloat("_WhiteningProgress", 0.0f);
                m.SetColor("_WhiteTargetColor", new Color(0.965f, 0.975f, 0.990f, 1f));
                m.SetColor("_EdgeGlowColor", new Color(0.84f, 0.95f, 1.0f, 1f));
                m.SetFloat("_EdgeGlowIntensity", 1.55f);
                m.SetFloat("_WaveMaxRadius", 14.5f);
                m.SetFloat("_WaveBandWidth", 2.0f);
                m.SetFloat("_ShadowlessStrength", 0.92f);
            });

            r.thermalFloor = CreateCustomMat($"{MatDir}/Mat_SHD03_ThermalFloor.mat", shdThermal, m =>
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/PBR/Concrete033_1K-JPG_Color.jpg")
                       ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Tex_Act6_PorcelainFloor_Albedo.png");
                var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/PBR/Concrete033_1K-JPG_NormalGL.jpg")
                       ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Tex_Act6_PorcelainFloor_Normal.png");
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", new Vector2(3.5f, 3.5f));
                m.SetTexture("_BumpMap", nrm);
                m.SetColor("_BaseColor", new Color(0.20f, 0.21f, 0.23f, 1f));
                m.SetFloat("_BumpScale", 0.65f);
                m.SetFloat("_Smoothness", 0.28f);
                m.SetFloat("_WhiteningProgress", 0.0f);
                m.SetColor("_WhiteTargetColor", new Color(0.965f, 0.975f, 0.990f, 1f));
                m.SetColor("_EdgeGlowColor", new Color(0.84f, 0.95f, 1.0f, 1f));
                m.SetFloat("_EdgeGlowIntensity", 1.55f);
                m.SetFloat("_WaveMaxRadius", 14.5f);
                m.SetFloat("_WaveBandWidth", 2.0f);
                m.SetFloat("_ShadowlessStrength", 0.92f);
            });

            // SHD-04A & SHD-04B: Purge Beam + White-Burn Dissolve
            r.purgeBeam = CreateCustomMat($"{MatDir}/Mat_SHD04_PurgeBeam.mat", Shader.Find("AllOfTheLights/Act7_PurgeBeam"), m =>
            {
                m.SetColor("_CoreColor", new Color(1.0f, 0.995f, 0.985f, 1f));
                m.SetColor("_OuterColor", new Color(0.18f, 0.66f, 0.98f, 1f));
                m.SetColor("_RimTint", new Color(0.06f, 0.30f, 0.66f, 1f));
                m.SetFloat("_BeamIntensity", 2.8f);
                m.SetFloat("_PulseSpeed", 7.0f);
                m.SetFloat("_FresnelPower", 2.4f);
                m.SetFloat("_EndFade", 0.06f);
            });

            r.whiteBurnDissolve = CreateCustomMat($"{MatDir}/Mat_SHD04_WhiteBurnDissolve.mat", Shader.Find("AllOfTheLights/Act7_WhiteBurnDissolve"), m =>
            {
                m.SetColor("_BaseColor", new Color(0.04f, 0.045f, 0.06f, 1f));
                m.SetFloat("_Smoothness", 0.25f);
                m.SetFloat("_DissolveAmount", 0.0f);
                m.SetFloat("_NoiseScale", 5.8f);
                m.SetFloat("_EdgeWidth", 0.16f);
                m.SetColor("_BurnCoreColor", new Color(1.0f, 0.99f, 0.97f, 1f));
                m.SetColor("_BurnEdgeColor", new Color(0.72f, 0.93f, 1.0f, 1f));
                m.SetFloat("_BurnEmission", 3.0f);
            });

            r.labelThermal = MakeUrpLit($"{MatDir}/Mat_Act6_Label_Thermal.mat", Color.white, 0.25f, 0f, $"{TexDir}/Tex_Act6_Label_Thermal.png");
            r.labelPurge   = MakeUrpLit($"{MatDir}/Mat_Act6_Label_Purge.mat",   Color.white, 0.25f, 0f, $"{TexDir}/Tex_Act6_Label_Purge.png");

            return r;
        }

        private static Material CreateCustomMat(string path, Shader shd, System.Action<Material> setup)
        {
            if (shd == null) shd = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shd);
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = shd;
            }
            setup(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        // =====================================================================
        // 3. UNITY PROP PREFABS FROM WAVE 1 BLENDER FBXs
        // =====================================================================
        private struct Wave1Prefabs
        {
            public GameObject thermalSwitch;
            public GameObject lightDesignator;
            public GameObject relayPrism;
            public GameObject ceilingEmitter;
        }

        private static Wave1Prefabs BuildWave1PropPrefabs(Wave1Mats mats)
        {
            var matMap = new Dictionary<string, Material>
            {
                { "Mat_Light_CeramicWhite",   mats.ceramicWhite },
                { "Mat_Light_SatinPlatinum",  mats.satinPlatinum },
                { "Mat_Light_PolishedChrome", mats.polishedChrome },
                { "Mat_Light_RecessSlate",    mats.recessSlate },
                { "Mat_Light_TactileGrip",    mats.tactileGrip },
                { "Mat_Light_OpticPrism",     mats.opticPrism },
                { "Mat_Light_EmissivePure",   mats.emissivePure },
                { "Mat_Light_EmissiveHeat",   mats.emissiveHeat },
            };

            var p = new Wave1Prefabs();
            p.thermalSwitch   = BuildSinglePropPrefab("Prop_Act7_ThermalSwitch",       matMap);
            p.lightDesignator = BuildSinglePropPrefab("Prop_Act7_LightDesignator",     matMap);
            p.relayPrism      = BuildSinglePropPrefab("Prop_Act7_RelayPrism",          matMap);
            p.ceilingEmitter  = BuildSinglePropPrefab("Prop_Act7_CeilingPurgeEmitter", matMap);
            return p;
        }

        private static GameObject BuildSinglePropPrefab(string propName, Dictionary<string, Material> matMap)
        {
            string fbxPath = $"{ModelDir}/{propName}.fbx";
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer != null)
            {
                importer.globalScale = 1.0f;
                importer.importNormals = ModelImporterNormals.Import;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.SaveAndReimport();
            }

            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null)
            {
                Debug.LogError($"[Act6TestLabBuilder] Missing FBX at {fbxPath}!");
                return null;
            }

            var wrapper = new GameObject(propName);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, wrapper.transform);
            inst.name = "Model";
            // Preserve the FBX importer's native Z-up -> Y-up root rotation cleanly inside an identity prefab root!
            if (Mathf.Abs(inst.transform.localEulerAngles.x) < 1f)
                inst.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            foreach (var r in wrapper.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    foreach (var kv in matMap)
                    {
                        if (shared[i].name.StartsWith(kv.Key))
                        {
                            shared[i] = kv.Value;
                            changed = true;
                            break;
                        }
                    }
                }
                if (changed) r.sharedMaterials = shared;

                bool isPrism = r.gameObject.name.Contains("Prism") || r.gameObject.name.Contains("CondenserLens");
                r.shadowCastingMode = isPrism ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }

            string prefabPath = $"{PropDir}/{propName}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(wrapper, prefabPath);
            Object.DestroyImmediate(wrapper);
            return prefab;
        }

        // =====================================================================
        // 4. LIMITLESS PURE-WHITE ACT 6 TESTING FLOOR (Floor_Act6_TestLab)
        // =====================================================================
        private static FloorDefinitionSO BuildAct6TestFloor(Wave1Mats mats, Wave1Prefabs prefabs)
        {
            var root = new GameObject("Floor_Act6_TestLab");
            var fir = root.AddComponent<FloorInstanceRoot>();

            // Patch #8/#9: 2-tier graphics profile (pure-white clinical ambient — NEVER inherit dark Poolrooms teal!)
            var tierProf = root.AddComponent<FloorGraphicsTierProfile>();
            var soTier = new SerializedObject(tierProf);
            var pBoost = soTier.FindProperty("highTierSmoothnessBoost");
            if (pBoost != null) pBoost.floatValue = 1.10f;
            var pOvrAmb = soTier.FindProperty("overrideAmbientOnHighTiers");
            if (pOvrAmb != null) pOvrAmb.boolValue = false;
            void SetCol(string prop, Color c) { var p = soTier.FindProperty(prop); if (p != null) p.colorValue = c; }
            SetCol("lowAmbientSky",      new Color(0.95f, 0.96f, 0.98f));
            SetCol("lowAmbientEquator",  new Color(0.88f, 0.90f, 0.93f));
            SetCol("lowAmbientGround",   new Color(0.80f, 0.83f, 0.86f));
            SetCol("recAmbientSky",      new Color(0.95f, 0.96f, 0.98f));
            SetCol("recAmbientEquator",  new Color(0.88f, 0.90f, 0.93f));
            SetCol("recAmbientGround",   new Color(0.80f, 0.83f, 0.86f));
            SetCol("bestAmbientSky",     new Color(0.95f, 0.96f, 0.98f));
            SetCol("bestAmbientEquator", new Color(0.88f, 0.90f, 0.93f));
            SetCol("bestAmbientGround",  new Color(0.80f, 0.83f, 0.86f));
            soTier.ApplyModifiedPropertiesWithoutUndo();

            var floors   = U.MakeChild(root.transform, "Geometry/Floors");
            var arch     = U.MakeChild(root.transform, "Geometry/Architecture");
            var lifts    = U.MakeChild(root.transform, "Act6_ThreeLiftsPlot");
            var zoneTherm= U.MakeChild(root.transform, "TestZone_ThermalWhitening_SHD03");
            var zonePurge= U.MakeChild(root.transform, "TestZone_PurgeBeam_SHD04");
            var gallery  = U.MakeChild(root.transform, "TestZone_MaterialGallery_TEX20_21");
            var lights   = U.MakeChild(root.transform, "Lights");

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.position = new Vector3(0f, 0.05f, 0f);
            spawn.rotation = Quaternion.Euler(0f, 180f, 0f); // Faces -Z (locked Light Lift LUX); turning 180 faces open Dark Lift NOX!

            // -----------------------------------------------------------------
            // A. LIMITLESS PURE-WHITE EXPANSE FLOOR (ONE SINGLE SEAMLESS 420m x 420m SLAB!)
            // Persistent Elevator is hidden (hidePersistentElevator = true), so ZERO cabin cutout seams!
            // -----------------------------------------------------------------
            MakeExpanseSlab("FloorSlab_Expanse_Limitless", floors, new Vector3(0f, -0.25f, 0f), new Vector3(420f, 0.50f, 420f), mats.porcelainFloor, new Vector2(84f, 84f));

            // Distant minimalist white horizon monoliths fading gracefully into pure-white Linear fog (infinite scale cues!)
            Vector3[] monolithCoords = {
                new Vector3(-42f, 14f,  52f), new Vector3(42f, 14f,  52f),
                new Vector3(-68f, 18f,  88f), new Vector3(68f, 18f,  88f),
                new Vector3(-28f, 16f,  96f), new Vector3(28f, 16f,  96f),
                new Vector3(-56f, 12f,  10f), new Vector3(56f, 12f,  10f),
                new Vector3(-44f, 15f, -46f), new Vector3(44f, 15f, -46f),
                new Vector3(0f,   22f, 112f), new Vector3(0f,  20f, -96f),
            };
            for (int i = 0; i < monolithCoords.Length; i++)
            {
                Vector3 mc = monolithCoords[i];
                U.CreateBox($"HorizonMonolith_{i:00}", arch, mc, new Vector3(2.2f, mc.y * 2f, 2.2f), mats.ceramicWall, false, true);
            }

            // -----------------------------------------------------------------
            // B. ACT 6 F1 — TWO OPPOSING LIFTS FACE-TO-FACE (NO PHYSICAL LIMBUS LIFT!)
            // South (Z = -8.5, facing +Z): LIGHT LIFT (LUX) — Sealed + Red CONTAMINATED
            // North (Z = +8.5, facing -Z): DARK LIFT  (NOX) — Open inviting crimson cabin
            // Player spawns dead-center at (0, 0, 0) between the two opposing choices!
            // -----------------------------------------------------------------
            // 1) LIGHT LIFT (Lux) — South side at (0, 0, -8.5), facing +Z (yaw -90) directly toward Dark Lift!
            // Initially SEALED SHUT (CONTAMINATED plate ON, cabin light OFF); unlocks & opens right after Limbus appears!
            var lightLift = BuildSiblingElevatorMonolith(
                lifts, "Act6_LightLift_Lux", new Vector3(0f, 0f, -8.50f), -90f,
                outerShellMat:   mats.ceramicWall,
                facadeMat:       mats.satinPlatinum,
                accentTrimMat:   mats.polishedChrome,
                wallPanelMat:    mats.ceramicWhite,
                darkRecessMat:   mats.satinPlatinum,
                floorMat:        mats.ceramicWhite,
                doorLeafMat:     mats.ceramicWhite,
                mirrorMat:       mats.lightLiftMirror,
                ceilEmitMat:     mats.lightLiftCeilEmit,
                lanternMat:      mats.lightLiftLanternRed,
                displayMat:      mats.lightLiftDisplay,
                doorsOpen:       false,
                lockPlateMat:    mats.contaminatedPlate,
                addCabinSpot:    true,
                cabinLightColor: new Color(0.95f, 0.98f, 1.00f),
                cabinLightInt:   8.5f,
                cabinLightInitiallyOn: false
            );

            // 2) DARK LIFT (Nox) — North side at (0, 0, +8.5), facing -Z (yaw +90) directly toward Light Lift!
            // Initially OPEN so the player walks toward it; closes off-camera after Limbus bars the doorway!
            var darkLift = BuildSiblingElevatorMonolith(
                lifts, "Act6_DarkLift_Nox", new Vector3(0f, 0f, 8.50f), 90f,
                outerShellMat:   mats.darkLiftObsidian,
                facadeMat:       mats.darkLiftPanel,
                accentTrimMat:   mats.darkLiftTrimCrimson,
                wallPanelMat:    mats.darkLiftPanel,
                darkRecessMat:   mats.darkLiftRecess,
                floorMat:        mats.darkLiftRecess,
                doorLeafMat:     mats.darkLiftPanel,
                mirrorMat:       mats.darkLiftMirror,
                ceilEmitMat:     mats.darkLiftCeilEmit,
                lanternMat:      mats.darkLiftLantern,
                displayMat:      mats.darkLiftDisplay,
                doorsOpen:       true,
                lockPlateMat:    null,
                addCabinSpot:    true,
                cabinLightColor: new Color(0.95f, 0.36f, 0.32f),
                cabinLightInt:   7.5f,
                cabinLightInitiallyOn: true
            );

            // 3) Limbus Cutscene Actor (starts HIDDEN for pure surprise; plays exact exported Blender DoorwayBar clip!)
            var blockAc = BuildLimbusBlockAnimatorController();
            var limbusGo = SpawnTrioStandIn(lifts, "Assets/Characters/SuitMannequin/Prefabs/Limbus_Trio.prefab", "Act6Plot_Limbus_InterceptRef", new Vector3(-0.82f, 0f, 6.62f), 164f);
            if (limbusGo != null)
            {
                var anim = limbusGo.GetComponentInChildren<Animator>(true);
                if (anim != null && blockAc != null)
                {
                    anim.runtimeAnimatorController = blockAc;
                    anim.applyRootMotion = false;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }
                limbusGo.SetActive(false);
            }

            // 4) Dual-Polarity Vertical Seam VFX at (-0.82, 0, 6.62) — starts hidden, tears open on Limbus entry!
            var seamRoot = U.MakeChild(lifts, "FX_Limbus_VerticalSeam");
            seamRoot.localPosition = new Vector3(-0.82f, 0f, 6.62f);
            seamRoot.localRotation = Quaternion.Euler(0f, 164f, 0f);
            var seamDarkTear = U.CreateBox("FX_Seam_DarkTear", seamRoot, new Vector3(0f, 1.24f, 0f), new Vector3(0.78f, 2.38f, 0.04f), mats.seamDarkTear, false, false);
            var seamLightCore = U.CreateBox("FX_Seam_LightCore", seamRoot, new Vector3(0f, 1.26f, 0.01f), new Vector3(0.24f, 2.48f, 0.06f), mats.seamLightCore, false, false);
            var seamFloorPulse = U.CreateCylinder("FX_Seam_FloorPulse", seamRoot, new Vector3(0f, 0.012f, 0f), 0.65f, 0.012f, mats.seamLightCore, false, false);
            seamDarkTear.SetActive(false);
            seamLightCore.SetActive(false);
            seamFloorPulse.SetActive(false);

            // 5) Wire Act6ThresholdCutsceneController onto Floor Root
            var cutsceneCtrl = root.AddComponent<Act6ThresholdCutsceneController>();
            var dingClip  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_ElevatorDing.wav");
            var slideClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_ElevatorDoorSlide_843022.mp3");
            cutsceneCtrl.Configure(
                darkLift.doorLeft, darkLift.doorRight, darkLift.doorLeftCol, darkLift.doorRightCol, darkLift.cabinLight,
                lightLift.doorLeft, lightLift.doorRight, lightLift.doorLeftCol, lightLift.doorRightCol,
                lightLift.contaminatedPlate, lightLift.lanternRenderer, lightLift.callRingRenderer, mats.lightLiftLanternOpen, lightLift.cabinLight,
                limbusGo, seamDarkTear, seamLightCore, seamFloorPulse,
                dingClip, slideClip);

            // -----------------------------------------------------------------
            // C. TEST ZONE 1 — THERMAL WHITENING PAVILION (SHD-03 + 3D-32, Far NW Wing X = -32, Z = +22)
            // Kept cleanly far off the central Light <-> Dark axis so the two-lift confrontation is 100% pure!
            // -----------------------------------------------------------------
            var thermCenter = new Vector3(-32.0f, 0f, 22.0f);
            var thermalRenderers = new List<Renderer>();

            // Pavilion floor (+0.015m above expanse -> zero Z-fighting!)
            var tFloor = U.CreateBox("ThermalPavilion_Floor", zoneTherm, thermCenter + new Vector3(0f, 0.015f, 0f), new Vector3(9.0f, 0.03f, 8.0f), mats.thermalFloor, true, true);
            thermalRenderers.Add(tFloor.GetComponent<Renderer>());

            // Back Wall, West Wall, East Wall, Ceiling Canopy (open South front facing player!)
            var tWallN = U.CreateBox("Wall_Thermal_North", zoneTherm, thermCenter + new Vector3(0f, 1.9f, 4.0f), new Vector3(9.0f, 3.8f, 0.24f), mats.thermalWall, true, true);
            var tWallW = U.CreateBox("Wall_Thermal_West",  zoneTherm, thermCenter + new Vector3(-4.5f, 1.9f, 0f), new Vector3(0.24f, 3.8f, 8.0f), mats.thermalWall, true, true);
            var tWallE = U.CreateBox("Wall_Thermal_East",  zoneTherm, thermCenter + new Vector3( 4.5f, 1.9f, 0f), new Vector3(0.24f, 3.8f, 8.0f), mats.thermalWall, true, true);
            var tCeil  = U.CreateBox("CeilingSlab_Thermal", zoneTherm, thermCenter + new Vector3(0f, 3.92f, 0f), new Vector3(9.24f, 0.24f, 8.24f), mats.thermalWall, true, true);
            // Front right entry pillar where 3D-32 Thermal Switch mounts flush!
            var tPillar = U.CreateBox("Wall_Thermal_SwitchPillar", zoneTherm, thermCenter + new Vector3(3.4f, 1.9f, -3.88f), new Vector3(1.1f, 3.8f, 0.24f), mats.thermalWall, true, true);

            thermalRenderers.Add(tWallN.GetComponent<Renderer>());
            thermalRenderers.Add(tWallW.GetComponent<Renderer>());
            thermalRenderers.Add(tWallE.GetComponent<Renderer>());
            thermalRenderers.Add(tCeil.GetComponent<Renderer>());
            thermalRenderers.Add(tPillar.GetComponent<Renderer>());

            // Add sample dark architectural blocks + office props inside pavilion so player sees shadows & textures bleach to pure white!
            var tDesk = U.CreateBox("ThermalTest_DeskBlock", zoneTherm, thermCenter + new Vector3(-1.4f, 0.42f, 1.4f), new Vector3(2.2f, 0.84f, 1.0f), mats.thermalWall, true, true);
            var tCube = U.CreateBox("ThermalTest_Column",    zoneTherm, thermCenter + new Vector3( 1.6f, 1.35f, 1.8f), new Vector3(0.75f, 2.7f, 0.75f), mats.thermalWall, true, true);
            thermalRenderers.Add(tDesk.GetComponent<Renderer>());
            thermalRenderers.Add(tCube.GetComponent<Renderer>());

            // Signage plaque above Thermal Pavilion
            BuildSignQuad("Label_ThermalZone", zoneTherm, thermCenter + new Vector3(0f, 3.35f, -4.02f), Quaternion.identity, new Vector2(3.6f, 0.9f), mats.labelThermal);

            // Mount Blender 3D-32 Thermal Switch flush on South face of Wall_Thermal_SwitchPillar (Z = 30.0 - 3.88 - 0.12 = 26.00)
            if (prefabs.thermalSwitch != null)
            {
                var swObj = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.thermalSwitch, zoneTherm);
                swObj.name = "Interactive_ThermalSwitch_3D32";
                // Face South (-Z) cleanly toward player! (In Blender -Y front -> Unity +Z front, so Yaw 180 faces -Z!)
                swObj.transform.localPosition = thermCenter + new Vector3(3.4f, 1.32f, -4.00f);
                swObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var trig = swObj.AddComponent<BoxCollider>();
                trig.isTrigger = true;
                trig.center = new Vector3(0f, 0f, 0.04f);
                trig.size = new Vector3(0.32f, 0.42f, 0.24f);

                var swCtrl = swObj.AddComponent<Act6ShaderTestSwitch>();
                Transform actuator = FindDeepChild(swObj.transform, "TS_Actuator_Pivot");
                Renderer statusLens = FindDeepChild(swObj.transform, "TS_StatusLens")?.GetComponent<Renderer>();
                Renderer leverGlow  = FindDeepChild(swObj.transform, "TS_LeverGlowCore")?.GetComponent<Renderer>();
                var clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_SwitchClick_A.wav");
                swCtrl.Configure(actuator, statusLens, leverGlow, thermalRenderers, maxRadius: 14.5f, clickClip: clickClip);
            }

            // -----------------------------------------------------------------
            // D. TEST ZONE 2 — PURGE BEAM & DISSOLVE GANTRY (SHD-04 + 3D-33 + 3D-34A/B, Far NE Wing X = +32, Z = +22)
            // -----------------------------------------------------------------
            var purgeCenter = new Vector3(32.0f, 0f, 22.0f);

            // Sleek white architectural gantry portal supporting Ceiling Purge Emitter (H = 6.2m)
            U.CreateBox("PurgeGantry_PillarL", zonePurge, purgeCenter + new Vector3(-3.4f, 3.1f, 0f), new Vector3(0.45f, 6.2f, 0.45f), mats.ceramicWall, true, true);
            U.CreateBox("PurgeGantry_PillarR", zonePurge, purgeCenter + new Vector3( 3.4f, 3.1f, 0f), new Vector3(0.45f, 6.2f, 0.45f), mats.ceramicWall, true, true);
            U.CreateBox("PurgeGantry_BeamTop", zonePurge, purgeCenter + new Vector3( 0.0f, 6.32f, 0f), new Vector3(7.4f, 0.36f, 2.2f), mats.ceramicWall, true, true);
            // Place sign cleanly ABOVE the gantry header so Ceiling Purge Emitter underneath is 100% unobstructed!
            BuildSignQuad("Label_PurgeZone", zonePurge, purgeCenter + new Vector3(0f, 7.05f, -1.08f), Quaternion.identity, new Vector2(3.8f, 0.95f), mats.labelPurge);

            // Circular dark-slate containment target pad (+0.015m above floor)
            var pad = U.CreateCylinder("PurgeTarget_Pad", zonePurge, purgeCenter + new Vector3(0f, 0.015f, 0f), 1.65f, 0.03f, mats.recessSlate, true, true);
            U.CreateCylinder("PurgeTarget_TrimRing", zonePurge, purgeCenter + new Vector3(0f, 0.010f, 0f), 1.82f, 0.02f, mats.satinPlatinum, false, true);

            // Mount Blender 3D-34B Ceiling Purge Emitter Turret flush on underside of Gantry Beam (Y = 6.14m!)
            Renderer emitterChargeRing = null;
            Renderer emitterAperture = null;
            if (prefabs.ceilingEmitter != null)
            {
                var emObj = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.ceilingEmitter, zonePurge);
                emObj.name = "CeilingPurgeEmitter_3D34B";
                emObj.transform.localPosition = purgeCenter + new Vector3(0f, 6.14f, 0f);
                emObj.transform.localRotation = Quaternion.identity;
                emitterChargeRing = FindDeepChild(emObj.transform, "CPE_ChargeStatusRing")?.GetComponent<Renderer>();
                emitterAperture   = FindDeepChild(emObj.transform, "CPE_BeamApertureCore")?.GetComponent<Renderer>();
            }

            // Volumetric Purge Beam cylinder (SHD-04A) spanning cleanly from Emitter Aperture (Y=5.74) down to Target Pad (Y=0.03)
            var beamGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beamGo.name = "PurgeBeam_Column_SHD04";
            beamGo.transform.SetParent(zonePurge, false);
            beamGo.transform.localPosition = purgeCenter + new Vector3(0f, 2.88f, 0f);
            beamGo.transform.localScale = new Vector3(1.15f, 2.86f, 1.15f);
            Object.DestroyImmediate(beamGo.GetComponent<Collider>());
            var beamRend = beamGo.GetComponent<Renderer>();
            beamRend.sharedMaterial = mats.purgeBeam;
            beamRend.shadowCastingMode = ShadowCastingMode.Off;
            beamRend.receiveShadows = false;
            beamRend.enabled = false; // Activated on [E] press!

            // Target Dark Entity Mannequin standing dead-center under Purge Emitter with SHD-04B White-Burn Dissolve!
            var dissolveRenderers = new List<Renderer>();
            var manPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Props/Prop_Mannequin_02_HeadArmsPedestal.prefab")
                         ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Props/Prop_Mannequin_01_TripodArms.prefab");
            if (manPrefab != null)
            {
                var targetEnt = (GameObject)PrefabUtility.InstantiatePrefab(manPrefab, zonePurge);
                targetEnt.name = "PurgeTarget_DarkMannequin_SHD04";
                targetEnt.transform.localPosition = purgeCenter + new Vector3(0f, 0.03f, 0f);
                targetEnt.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                foreach (var mr in targetEnt.GetComponentsInChildren<Renderer>(true))
                {
                    var ms = new Material[mr.sharedMaterials.Length];
                    for (int k = 0; k < ms.Length; k++) ms[k] = mats.whiteBurnDissolve;
                    mr.sharedMaterials = ms;
                    dissolveRenderers.Add(mr);
                }
            }
            else
            {
                var fallback = U.CreateCylinder("PurgeTarget_EntityFallback", zonePurge, purgeCenter + new Vector3(0f, 0.95f, 0f), 0.35f, 1.85f, mats.whiteBurnDissolve, true, true);
                dissolveRenderers.Add(fallback.GetComponent<Renderer>());
            }

            // Inspection Plinth for Blender 3D-33 Light Designator Flashlight (right side, leaving center sightline 100% open!)
            U.CreateBox("Plinth_LightDesignator", zonePurge, purgeCenter + new Vector3(2.35f, 0.55f, -4.0f), new Vector3(0.55f, 1.10f, 0.55f), mats.ceramicWall, true, true);
            Renderer designatorOverheat = null;
            var designatorCharges = new List<Renderer>();
            if (prefabs.lightDesignator != null)
            {
                var ldObj = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.lightDesignator, zonePurge);
                ldObj.name = "Showcase_LightDesignator_3D33";
                ldObj.transform.localPosition = purgeCenter + new Vector3(2.35f, 1.24f, -4.0f);
                ldObj.transform.localRotation = Quaternion.Euler(-14f, -24f, 0f);
                designatorOverheat = FindDeepChild(ldObj.transform, "LD_OverheatCoreGlow")?.GetComponent<Renderer>();
                for (int s = 0; s < 3; s++)
                {
                    var seg = FindDeepChild(ldObj.transform, $"LD_ChargeSeg_Glow_{s}")?.GetComponent<Renderer>();
                    if (seg != null) designatorCharges.Add(seg);
                }
            }

            // Pedestal + Interactive Blender 3D-34A Relay Prism Receiver (left side, framing center Purge Beam cleanly!)
            U.CreateBox("Plinth_RelayPrism", zonePurge, purgeCenter + new Vector3(-2.35f, 0.48f, -4.0f), new Vector3(0.62f, 0.96f, 0.62f), mats.ceramicWall, true, true);
            if (prefabs.relayPrism != null)
            {
                var rpObj = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.relayPrism, zonePurge);
                rpObj.name = "Interactive_RelayPrism_3D34A";
                rpObj.transform.localPosition = purgeCenter + new Vector3(-2.35f, 0.96f, -4.0f);
                rpObj.transform.localRotation = Quaternion.identity;
                var trig = rpObj.AddComponent<BoxCollider>();
                trig.isTrigger = true;
                trig.center = new Vector3(0f, 0.36f, 0f);
                trig.size = new Vector3(0.68f, 0.85f, 0.68f);

                var station = rpObj.AddComponent<Act6PurgeBeamTestStation>();
                Transform gimbal = FindDeepChild(rpObj.transform, "RP_Gimbal_Pivot");
                Renderer core    = FindDeepChild(rpObj.transform, "RP_CrystalInnerCore")?.GetComponent<Renderer>();
                station.Configure(gimbal, core, emitterChargeRing, emitterAperture, designatorOverheat, designatorCharges, beamRend, dissolveRenderers);
            }

            // -----------------------------------------------------------------
            // E. TEST ZONE 3 — WAVE 1 MATERIAL & TEXTURE SWATCH GALLERY (TEX-20 & TEX-21, Z = +39m, X = 0)
            // -----------------------------------------------------------------
            (string name, Material mat)[] swatches = {
                ("Swatch_TEX20_CeramicPanel",    mats.ceramicWall),
                ("Swatch_TEX20_PorcelainFloor",  mats.porcelainFloor),
                ("Swatch_TEX20_FrostedDiffuser", mats.frostedDiffuser),
                ("Swatch_Light_SatinPlatinum",   mats.satinPlatinum),
                ("Swatch_TEX21_Contaminated",    mats.contaminatedPlate),
                ("Swatch_TEX21_LimbusCracks",    mats.limbusCracks),
            };
            for (int i = 0; i < swatches.Length; i++)
            {
                float sx = (i - 2.5f) * 2.15f;
                Vector3 pos = new Vector3(sx, 1.35f, 36.0f);
                U.CreateBox($"{swatches[i].name}_Frame", gallery, pos + new Vector3(0f, 0f, 0.08f), new Vector3(1.72f, 2.52f, 0.12f), mats.satinPlatinum, true, true);
                U.CreateBox(swatches[i].name,            gallery, pos, new Vector3(1.58f, 2.38f, 0.08f), swatches[i].mat, false, true);
            }

            // -----------------------------------------------------------------
            // F. LIGHTING & DETERMINISTIC PURE-WHITE STUDIO REFLECTION PROBE (Patch #1 & #9)
            // -----------------------------------------------------------------
            // 1 Clean Directional Sun shining laterally from -X (yaw 92) so BOTH opposing lift facades (+Z LUX & -Z NOX) get balanced daylight!
            U.AddAct5DirectionalSun(lights, "Act6_PureWhite_Sun", Quaternion.Euler(48f, 92f, 0f), new Color(1.0f, 0.995f, 0.988f), 2.15f, 0.52f);

            // 1 Large Seamless Custom Studio Cubemap Reflection Probe centered on the face-to-face arena (zero frame-0 black cubemap, zero seams!)
            var whiteCubemap = BuildPureWhiteStudioCubemap();
            var rpGo = new GameObject("Act6_Plaza_ReflectionProbe");
            rpGo.transform.SetParent(root.transform, false);
            rpGo.transform.localPosition = new Vector3(0f, 12f, 0f);
            var probe = rpGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = whiteCubemap;
            probe.boxProjection = true;
            probe.size = new Vector3(140f, 36f, 140f);
            probe.intensity = 0.95f;

            // Quiet sterile clinical room tone
            U.AddFloorAmbienceAudio(root.transform, "Act6_SterileHorizonTone", "Assets/_Project/Audio/SFX/SFX_Act5_FluorescentHum_119838.mp3", 0.06f);

            fir.SetReferences(new List<LightSwitch>(), new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn);

            string prefabPath = $"{FloorDir}/Floor_Act6_TestLab.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            // FloorConfigSO
            string cfgPath = $"{CfgDir}/FloorConfig_Act6_TestLab.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(cfgPath) ?? ScriptableObject.CreateInstance<FloorConfigSO>();
            cfg.presetName = "Act6_TestLab (Limitless White Expanse & Wave 1 Shader Lab)";
            cfg.description = "Infinite pure-white expanse plotting Act 6 threshold with live SHD-03, SHD-04, TEX-20/21 & Wave 1 3D props.";
            cfg.walkSpeed = 3.8f; cfg.sprintSpeed = 6.6f; cfg.crouchSpeed = 2.0f;
            cfg.standHeight = 1.8f; cfg.standCameraY = 1.62f;
            cfg.ambientLitSky     = new Color(0.95f, 0.96f, 0.98f);
            cfg.ambientLitEquator = new Color(0.88f, 0.90f, 0.93f);
            cfg.ambientLitGround  = new Color(0.80f, 0.83f, 0.86f);
            cfg.ambientDarkSky     = cfg.ambientLitSky;
            cfg.ambientDarkEquator = cfg.ambientLitEquator;
            cfg.ambientDarkGround  = cfg.ambientLitGround;
            cfg.moonlightIntensity = 0f; cfg.flashlightIntensity = 36f; cfg.flashlightRange = 24f; cfg.flashlightSpotAngle = 55f;
            if (!AssetDatabase.Contains(cfg)) AssetDatabase.CreateAsset(cfg, cfgPath);
            EditorUtility.SetDirty(cfg);

            // FloorDefinitionSO
            string defPath = $"{DefDir}/FloorDef_29_Act6_TestLab.asset";
            var def = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(defPath) ?? ScriptableObject.CreateInstance<FloorDefinitionSO>();
            def.floorId = "act6_test_lab";
            def.floorDisplayCode = "000?";
            def.floorTitle = "Act 6 · Limitless White Test Lab";
            def.description = "Limitless pure-white Act 6 plotting ground + live Wave 1 Shader (SHD-03/04), Texture (TEX-20/21) & 3D Prop sandbox.";
            def.isSafeLobby = true;
            def.enableFog = false;
            def.preserveDaylightOnEscape = true;
            def.useFloorFogMode = false;
            def.outdoorFogMood = OutdoorFogMood.PureWhite;
            def.clearPlayerAreaOutdoorFog = true;
            def.outdoorFogStartDistance = 28f;
            def.outdoorFogEndDistance = 128f;
            def.useIndoorDistanceFog = false;
            def.postFilterPreset = FloorPostFilterPreset.InfiniteWhiteAtrium;
            def.hidePersistentElevator = true;
            def.useRelocatingElevator = false;
            def.elevatorHasEntryAnchor = false;
            def.floorConfig = cfg;
            def.layoutPrefab = prefab;
            def.panelButtonLabel = "000?";
            def.hiddenUntilUnlocked = true;
            def.overrideSpawnPoint = true;
            def.spawnWorldPosition = new Vector3(0f, 0.05f, 0.0f);
            def.spawnYaw = 180f;
            def.watcherMode = WatcherMode.None;
            if (!AssetDatabase.Contains(def)) AssetDatabase.CreateAsset(def, defPath);
            EditorUtility.SetDirty(def);

            return def;
        }

        private static Cubemap BuildPureWhiteStudioCubemap()
        {
            string path = $"{TexDir}/Cubemap_Act6_PureWhiteStudio.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);

            int size = 64;
            var cm = new Cubemap(size, TextureFormat.RGBAHalf, true);
            Color zenith  = new Color(1.08f, 1.10f, 1.14f, 1f);
            Color horizon = new Color(0.94f, 0.96f, 0.99f, 1f);
            Color ground  = new Color(0.84f, 0.87f, 0.91f, 1f);

            CubemapFace[] faces = {
                CubemapFace.PositiveX, CubemapFace.NegativeX,
                CubemapFace.PositiveY, CubemapFace.NegativeY,
                CubemapFace.PositiveZ, CubemapFace.NegativeZ
            };
            foreach (var face in faces)
            {
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    float v = (y + 0.5f) / size * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f;
                        Vector3 dir = face switch
                        {
                            CubemapFace.PositiveX => new Vector3( 1f, -v, -u),
                            CubemapFace.NegativeX => new Vector3(-1f, -v,  u),
                            CubemapFace.PositiveY => new Vector3( u,  1f,  v),
                            CubemapFace.NegativeY => new Vector3( u, -1f, -v),
                            CubemapFace.PositiveZ => new Vector3( u, -v,  1f),
                            _                     => new Vector3(-u, -v, -1f),
                        };
                        dir.Normalize();
                        Color c = dir.y >= 0f
                            ? Color.Lerp(horizon, zenith, Mathf.Pow(dir.y, 0.65f))
                            : Color.Lerp(horizon, ground, Mathf.Pow(-dir.y, 0.75f));
                        pixels[y * size + x] = c;
                    }
                }
                cm.SetPixels(pixels, face);
            }
            cm.Apply(true, true);
            AssetDatabase.CreateAsset(cm, path);
            EditorUtility.SetDirty(cm);
            return cm;
        }

        private static void MakeExpanseSlab(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, Vector2 tiling)
        {
            var go = U.CreateBox(name, parent, pos, size, mat, true, true);
            var r = go.GetComponent<Renderer>();
            // Apply per-slab tiling cleanly via MaterialPropertyBlock? Wait: keep uniform world scale via UV or matching shared mat.
            // Unity's Cube stretches UVs by scale; use our clean tiling on the main North slab and keep consistent material!
            r.sharedMaterial = mat;
        }

        private static GameObject SpawnTrioStandIn(Transform parent, string prefabPath, string name, Vector3 pos, float yaw)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (pf == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            go.name = name;
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        private static RuntimeAnimatorController BuildLimbusBlockAnimatorController()
        {
            const string fbxPath = "Assets/Characters/SuitMannequin/Animations/Anim_Limbus_DoorwayBar.fbx";
            const string acPath = "Assets/Characters/SuitMannequin/Animations/AC_Limbus_Act6Block.controller";

            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer != null)
            {
                importer.importAnimation = true;
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.clipAnimations = new ModelImporterClipAnimation[0];
                importer.SaveAndReimport();

                var clips = importer.defaultClipAnimations;
                if (clips != null && clips.Length > 0)
                {
                    clips[0].name = "Limbus_DoorwayBar";
                    clips[0].loopTime = true;
                    clips[0].lockRootRotation = true;
                    clips[0].lockRootHeightY = true;
                    clips[0].lockRootPositionXZ = true;
                    clips[0].keepOriginalOrientation = true;
                    clips[0].keepOriginalPositionY = true;
                    clips[0].keepOriginalPositionXZ = true;
                    importer.clipAnimations = clips;
                    importer.SaveAndReimport();
                }
            }

            AnimationClip clip = null;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip ac && !ac.name.StartsWith("__preview__"))
                {
                    clip = ac;
                    break;
                }
            }
            if (clip == null)
            {
                Debug.LogWarning($"[Act6TestLabBuilder] Could not find AnimationClip in {fbxPath}");
                return null;
            }

            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(acPath);
            if (existing != null) AssetDatabase.DeleteAsset(acPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(acPath);
            var sm = controller.layers[0].stateMachine;
            var state = sm.AddState("DoorwayBar");
            state.motion = clip;
            sm.defaultState = state;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private struct LiftHandles
        {
            public Transform doorLeft;
            public Transform doorRight;
            public Collider doorLeftCol;
            public Collider doorRightCol;
            public GameObject contaminatedPlate;
            public Renderer lanternRenderer;
            public Renderer callRingRenderer;
            public Light cabinLight;
        }

        /// <summary>
        /// Builds a 1:1 architectural sibling of the Original Persistent (Limbus) Elevator from ElevatorBuilder.cs:
        /// exact monolith shell, recessed 3-panel wainscot cabin, floor border inlay, grooved sill plate,
        /// standoff handrails, framed rear mirror, 2x2 coffered backlit ceiling, exterior portal + accent trim,
        /// multi-part sliding doors (open or sealed), exterior call station, hall lantern & framed digital display!
        /// Local +X faces doorway front (rotated by worldYaw = -90 to face +Z).
        /// </summary>
        private static LiftHandles BuildSiblingElevatorMonolith(
            Transform parent, string name, Vector3 worldPos, float worldYaw,
            Material outerShellMat, Material facadeMat, Material accentTrimMat,
            Material wallPanelMat, Material darkRecessMat, Material floorMat,
            Material doorLeafMat, Material mirrorMat, Material ceilEmitMat,
            Material lanternMat, Material displayMat,
            bool doorsOpen, Material lockPlateMat,
            bool addCabinSpot, Color cabinLightColor, float cabinLightInt,
            bool cabinLightInitiallyOn = true)
        {
            var handles = new LiftHandles();
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = worldPos;
            root.localRotation = Quaternion.Euler(0f, worldYaw, 0f);

            var arch = new GameObject("CabinArchitecture").transform;
            arch.SetParent(root, false);

            // 1. Flush Outer Monolith Shell (matches Center Limbus Lift 3.60m x 3.70m x 3.28m exact footprint!)
            // In local space (+X front = 1.40, back = -1.64, sides Z = ±1.68)
            U.CreateBox($"{name}_ShellPillarL", arch, new Vector3(1.40f, 1.85f, -1.44f), new Vector3(0.24f, 3.70f, 0.72f), outerShellMat, true, true);
            U.CreateBox($"{name}_ShellPillarR", arch, new Vector3(1.40f, 1.85f,  1.44f), new Vector3(0.24f, 3.70f, 0.72f), outerShellMat, true, true);
            U.CreateBox($"{name}_ShellHeader",  arch, new Vector3(1.40f, 3.05f,  0.00f), new Vector3(0.236f, 1.30f, 2.16f), outerShellMat, true, true);
            U.CreateBox($"{name}_ShellBack",    arch, new Vector3(-1.64f, 1.85f, 0.00f), new Vector3(0.24f, 3.70f, 3.60f), outerShellMat, true, true);
            U.CreateBox($"{name}_ShellSideL",   arch, new Vector3(-0.12f, 1.85f, -1.68f), new Vector3(2.80f, 3.70f, 0.24f), outerShellMat, true, true);
            U.CreateBox($"{name}_ShellSideR",   arch, new Vector3(-0.12f, 1.85f,  1.68f), new Vector3(2.80f, 3.70f, 0.24f), outerShellMat, true, true);
            U.CreateBox($"{name}_ShellTop",     arch, new Vector3(-0.12f, 3.76f,  0.00f), new Vector3(3.36f, 0.16f, 3.68f), outerShellMat, true, true);

            // 2. Structural Airtight Cabin Shell (floor raised +6mm above expanse slab -> zero Z-fighting!)
            U.CreateBox("CabinFloor",     arch, new Vector3(-0.12f, 0.003f, 0f),    new Vector3(2.96f, 0.006f, 3.12f), floorMat, true, true);
            U.CreateBox("CabinCeiling",   arch, new Vector3(-0.12f, 3.16f,  0f),    new Vector3(2.96f, 0.20f,  3.12f), darkRecessMat, true, true);
            U.CreateBox("CabinBackWall",  arch, new Vector3(-1.50f, 1.56f,  0f),    new Vector3(0.16f, 3.12f,  3.12f), darkRecessMat, true, true);
            U.CreateBox("CabinSouthWall", arch, new Vector3(-0.05f, 1.56f, -1.53f), new Vector3(2.92f, 3.12f,  0.14f), darkRecessMat, true, true);
            U.CreateBox("CabinNorthWall", arch, new Vector3(-0.05f, 1.56f,  1.53f), new Vector3(2.92f, 3.12f,  0.14f), darkRecessMat, true, true);

            // Perimeter Floor Trim Inlay & Grooved Doorway Threshold Sill Plate
            U.CreateBox("FloorInlay_W", arch, new Vector3(-1.26f, 0.010f,  0f),     new Vector3(0.032f, 0.006f, 2.52f), accentTrimMat, false, false);
            U.CreateBox("FloorInlay_E", arch, new Vector3( 1.10f, 0.010f,  0f),     new Vector3(0.032f, 0.006f, 2.52f), accentTrimMat, false, false);
            U.CreateBox("FloorInlay_S", arch, new Vector3(-0.08f, 0.010f, -1.245f), new Vector3(2.33f,  0.006f, 0.032f), accentTrimMat, false, false);
            U.CreateBox("FloorInlay_N", arch, new Vector3(-0.08f, 0.010f,  1.245f), new Vector3(2.33f,  0.006f, 0.032f), accentTrimMat, false, false);

            U.CreateBox("CabinThresholdPlate", arch, new Vector3(1.42f, 0.008f, 0f), new Vector3(0.32f, 0.012f, 2.04f), facadeMat, false, true);
            for (int g = 0; g < 3; g++)
                U.CreateBox($"SillGroove_{g + 1}", arch, new Vector3(1.34f + g * 0.07f, 0.015f, 0f), new Vector3(0.016f, 0.004f, 1.98f), darkRecessMat, false, false);

            // 3. Corner Pilasters, 3-Tier Modular Interior Wall Panels, Mirror & Handrails
            U.CreateBox("Pilaster_SW", arch, new Vector3(-1.39f, 1.53f, -1.44f), new Vector3(0.11f, 3.06f, 0.11f), darkRecessMat, false, true);
            U.CreateBox("Pilaster_NW", arch, new Vector3(-1.39f, 1.53f,  1.44f), new Vector3(0.11f, 3.06f, 0.11f), darkRecessMat, false, true);
            U.CreateBox("Pilaster_SE", arch, new Vector3( 1.28f, 1.53f, -1.44f), new Vector3(0.11f, 3.06f, 0.11f), darkRecessMat, false, true);
            U.CreateBox("Pilaster_NE", arch, new Vector3( 1.28f, 1.53f,  1.44f), new Vector3(0.11f, 3.06f, 0.11f), darkRecessMat, false, true);

            float[] backZs = { -0.95f, 0f, 0.95f };
            for (int i = 0; i < 3; i++)
                U.CreateBox($"BackPanel_{i + 1}", arch, new Vector3(-1.40f, 1.41f, backZs[i]), new Vector3(0.045f, 2.46f, 0.91f), wallPanelMat, false, true);
            U.CreateBox("BackKick",     arch, new Vector3(-1.39f, 0.08f, 0f), new Vector3(0.06f,  0.16f,  2.84f), darkRecessMat, false, true);
            U.CreateBox("BackTrimLow",  arch, new Vector3(-1.38f, 0.17f, 0f), new Vector3(0.065f, 0.022f, 2.84f), accentTrimMat, false, true);
            U.CreateBox("BackTrimHigh", arch, new Vector3(-1.38f, 2.65f, 0f), new Vector3(0.065f, 0.024f, 2.84f), accentTrimMat, false, true);
            U.CreateBox("BackFrieze",   arch, new Vector3(-1.39f, 2.86f, 0f), new Vector3(0.07f,  0.40f,  2.84f), darkRecessMat, false, true);

            // Framed Rear Architectural Mirror (Glass uses castShadows: false per Patch #1!)
            U.CreateBox("RearMirror_Backing", arch, new Vector3(-1.372f, 1.78f,  0f),     new Vector3(0.016f, 1.42f, 0.88f), darkRecessMat, false, false);
            U.CreateBox("RearMirror_Glass",   arch, new Vector3(-1.358f, 1.78f,  0f),     new Vector3(0.012f, 1.38f, 0.84f), mirrorMat,     false, false);
            U.CreateBox("RearMirror_TrimL",   arch, new Vector3(-1.356f, 1.78f, -0.435f), new Vector3(0.024f, 1.44f, 0.03f), accentTrimMat, false, false);
            U.CreateBox("RearMirror_TrimR",   arch, new Vector3(-1.356f, 1.78f,  0.435f), new Vector3(0.024f, 1.44f, 0.03f), accentTrimMat, false, false);
            U.CreateBox("RearMirror_TrimT",   arch, new Vector3(-1.356f, 2.49f,  0f),     new Vector3(0.024f, 0.03f, 0.90f), accentTrimMat, false, false);
            U.CreateBox("RearMirror_TrimB",   arch, new Vector3(-1.356f, 1.07f,  0f),     new Vector3(0.024f, 0.03f, 0.90f), accentTrimMat, false, false);

            // Side Walls + Handrails
            float[] sideXs = { -0.92f, -0.05f, 0.82f };
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "South" : "North";
                for (int i = 0; i < 3; i++)
                    U.CreateBox($"{tag}Panel_{i + 1}", arch, new Vector3(sideXs[i], 1.41f, side * 1.45f), new Vector3(0.84f, 2.46f, 0.045f), wallPanelMat, false, true);
                U.CreateBox($"{tag}Kick",     arch, new Vector3(-0.05f, 0.08f, side * 1.445f), new Vector3(2.68f, 0.16f,  0.06f), darkRecessMat, false, true);
                U.CreateBox($"{tag}TrimLow",  arch, new Vector3(-0.05f, 0.17f, side * 1.435f), new Vector3(2.68f, 0.022f, 0.065f), accentTrimMat, false, true);
                U.CreateBox($"{tag}TrimHigh", arch, new Vector3(-0.05f, 2.65f, side * 1.435f), new Vector3(2.68f, 0.024f, 0.065f), accentTrimMat, false, true);
                U.CreateBox($"{tag}Frieze",   arch, new Vector3(-0.05f, 2.86f, side * 1.440f), new Vector3(2.68f, 0.40f,  0.07f), darkRecessMat, false, true);
                // Side Handrail Bar + Standoffs
                U.CreateBox($"{tag}Handrail", arch, new Vector3(-0.08f, 0.94f, side * 1.35f),  new Vector3(2.28f, 0.036f, 0.036f), accentTrimMat, false, true);
            }
            U.CreateBox("BackHandrail", arch, new Vector3(-1.30f, 0.94f, 0f), new Vector3(0.036f, 0.036f, 2.48f), accentTrimMat, false, true);

            // 4. Coffered 2x2 Backlit Ceiling
            U.CreateBox("CeilSoffit_W",  arch, new Vector3(-1.26f, 3.035f,  0f),    new Vector3(0.46f, 0.07f,  2.96f), darkRecessMat, false, true);
            U.CreateBox("CeilSoffit_E",  arch, new Vector3( 1.16f, 3.035f,  0f),    new Vector3(0.46f, 0.07f,  2.96f), darkRecessMat, false, true);
            U.CreateBox("CeilSoffit_S",  arch, new Vector3(-0.05f, 3.035f, -1.26f), new Vector3(2.00f, 0.07f,  0.46f), darkRecessMat, false, true);
            U.CreateBox("CeilSoffit_N",  arch, new Vector3(-0.05f, 3.035f,  1.26f), new Vector3(2.00f, 0.07f,  0.46f), darkRecessMat, false, true);
            U.CreateBox("CeilMullion_X", arch, new Vector3(-0.05f, 3.028f,  0f),    new Vector3(2.02f, 0.055f, 0.09f), facadeMat,     false, true);
            U.CreateBox("CeilMullion_Z", arch, new Vector3(-0.05f, 3.028f,  0f),    new Vector3(0.09f, 0.055f, 2.02f), facadeMat,     false, true);
            float[] cxOff = { -0.54f, 0.44f };
            float[] czOff = { -0.54f, 0.54f };
            for (int ix = 0; ix < 2; ix++)
                for (int iz = 0; iz < 2; iz++)
                    U.CreateBox($"CeilDiffuser_{ix}_{iz}", arch, new Vector3(cxOff[ix], 3.048f, czOff[iz]), new Vector3(0.86f, 0.03f, 0.90f), ceilEmitMat, false, false);

            // 5. Front Portal Facade, Accent Trim, Interior Return Jambs & Multi-Part Sliding Doors
            U.CreateBox("Facade_L",      arch, new Vector3(1.50f, 1.22f, -1.06f), new Vector3(0.31f,  2.44f,  0.14f), facadeMat,     false, true);
            U.CreateBox("Facade_R",      arch, new Vector3(1.50f, 1.22f,  1.06f), new Vector3(0.31f,  2.44f,  0.14f), facadeMat,     false, true);
            U.CreateBox("Facade_Top",    arch, new Vector3(1.50f, 2.475f, 0.00f), new Vector3(0.316f, 0.164f, 2.26f), facadeMat,     false, true);
            U.CreateBox("FacadeTrim_L",  arch, new Vector3(1.66f, 1.20f, -1.11f), new Vector3(0.018f, 2.40f,  0.032f), accentTrimMat, false, true);
            U.CreateBox("FacadeTrim_R",  arch, new Vector3(1.66f, 1.20f,  1.11f), new Vector3(0.018f, 2.40f,  0.032f), accentTrimMat, false, true);
            U.CreateBox("FacadeTrim_T",  arch, new Vector3(1.66f, 2.42f,  0.00f), new Vector3(0.018f, 0.032f, 2.25f), accentTrimMat, false, true);

            U.CreateBox("InteriorJamb_L",      arch, new Vector3(1.25f, 1.53f, -1.27f), new Vector3(0.14f, 3.06f, 0.48f), wallPanelMat,  true, true);
            U.CreateBox("InteriorJamb_R",      arch, new Vector3(1.25f, 1.53f,  1.27f), new Vector3(0.14f, 3.06f, 0.48f), wallPanelMat,  true, true);
            U.CreateBox("InteriorHeaderTrack", arch, new Vector3(1.30f, 2.74f,  0.00f), new Vector3(0.22f, 0.66f, 2.12f), darkRecessMat, false, true);

            float doorZ = doorsOpen ? 1.26f : 0.505f;
            for (int side = -1; side <= 1; side += 2)
            {
                string dName = side < 0 ? "Door_Left" : "Door_Right";
                var dRoot = new GameObject(dName).transform;
                dRoot.SetParent(root, false);
                dRoot.localPosition = new Vector3(1.42f, 1.20f, side * doorZ);
                var leaf = U.CreateBox($"{dName}_Leaf", dRoot, Vector3.zero, new Vector3(0.075f, 2.38f, 0.99f), doorLeafMat, true, true);
                var leafCol = leaf.GetComponent<Collider>();
                if (leafCol != null) leafCol.enabled = !doorsOpen;
                U.CreateBox($"{dName}_KickBand",  dRoot, new Vector3(0.040f, -1.06f, 0f),      new Vector3(0.010f, 0.20f, 0.97f), darkRecessMat, false, false);
                U.CreateBox($"{dName}_TrimLine",  dRoot, new Vector3(0.042f, -0.94f, 0f),      new Vector3(0.012f, 0.022f, 0.97f), accentTrimMat, false, false);
                U.CreateBox($"{dName}_SealStrip", dRoot, new Vector3(0.000f,  0.00f, -side * 0.495f), new Vector3(0.082f, 2.38f, 0.018f), darkRecessMat, false, false);

                if (side < 0) { handles.doorLeft = dRoot; handles.doorLeftCol = leafCol; }
                else          { handles.doorRight = dRoot; handles.doorRightCol = leafCol; }
            }

            // 6. Exterior Hall Lantern, Framed Overhead Digital Display & Exterior Call Button Station (exact match to Limbus Lift!)
            U.CreateBox("HallLantern_Frame", arch, new Vector3(1.655f, 2.55f, 0f), new Vector3(0.026f, 0.09f,  0.50f), darkRecessMat, false, true);
            var lanternObj = U.CreateBox("HallLantern_Lens",  arch, new Vector3(1.668f, 2.55f, 0f), new Vector3(0.028f, 0.055f, 0.44f), lanternMat,    false, false);
            handles.lanternRenderer = lanternObj.GetComponent<Renderer>();

            // Overhead Digital Floor Indicator Box (Y = 2.86m, matches Limbus Lift '000?' housing!)
            U.CreateBox("Indicator_BoxFrame",  arch, new Vector3(1.62f, 2.86f, 0f), new Vector3(0.11f, 0.38f, 0.96f), facadeMat,     false, true);
            U.CreateBox("Indicator_TrimRim",   arch, new Vector3(1.66f, 2.86f, 0f), new Vector3(0.04f, 0.34f, 0.92f), accentTrimMat, false, true);
            BuildSignQuad("Indicator_Readout", arch, new Vector3(1.685f, 2.86f, 0f), Quaternion.Euler(0f, -90f, 0f), new Vector2(0.86f, 0.30f), displayMat);

            // Exterior Call Button Plate on left jamb (matches Limbus Lift call button!)
            U.CreateBox("CallStation_Plate",  arch, new Vector3(1.53f, 1.22f, -1.30f), new Vector3(0.03f, 0.22f, 0.14f), facadeMat,     false, true);
            var callRingObj = U.CreateBox("CallStation_Ring",   arch, new Vector3(1.55f, 1.22f, -1.30f), new Vector3(0.02f, 0.06f, 0.06f), lanternMat,    false, false);
            handles.callRingRenderer = callRingObj.GetComponent<Renderer>();
            U.CreateBox("CallStation_Button", arch, new Vector3(1.56f, 1.22f, -1.30f), new Vector3(0.02f, 0.04f, 0.04f), darkRecessMat, false, false);

            if (lockPlateMat != null)
            {
                // Stark glowing CONTAMINATED warning plate across Light Lift's sealed doors!
                handles.contaminatedPlate = BuildSignQuad($"{name}_ContaminatedPlate", arch, new Vector3(1.50f, 1.48f, 0f), Quaternion.Euler(0f, -90f, 0f), new Vector2(1.88f, 0.47f), lockPlateMat);
            }

            if (addCabinSpot)
            {
                // Zero-leak downward Cabin Spot (unscaled parent, shadows Soft, usePipelineSettings=false per Patch #1!)
                var lGo = new GameObject($"{name}_CabinLight");
                lGo.transform.SetParent(root, false);
                lGo.transform.localPosition = new Vector3(0f, 2.94f, 0f);
                lGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var spot = lGo.AddComponent<Light>();
                LightingStandards.ApplyZeroLeakSpot(
                    spot, cabinLightColor, cabinLightInt, 6.4f,
                    LightingStandards.CabinSpotAngle, LightingStandards.CabinInnerSpotAngle,
                    LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
                spot.enabled = cabinLightInitiallyOn;
                handles.cabinLight = spot;
            }

            return handles;
        }

        private static GameObject BuildSignQuad(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector2 size, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = localPos;
            q.transform.localRotation = localRot;
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return q;
        }

        private static Transform FindDeepChild(Transform root, string exactName)
        {
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeepChild(root.GetChild(i), exactName);
                if (found != null) return found;
            }
            return null;
        }

        private static void WireTestFloorIntoSequence(FloorDefinitionSO testDef)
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
                if (d != null && d.floorId == testDef.floorId)
                {
                    existingIdx = i;
                    break;
                }
            }

            if (existingIdx >= 0)
            {
                seq.GetArrayElementAtIndex(existingIdx).objectReferenceValue = testDef;
            }
            else
            {
                seq.arraySize++;
                seq.GetArrayElementAtIndex(seq.arraySize - 1).objectReferenceValue = testDef;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Builds the hero overhauled Elevator sanctuary cabin using the user-supplied modular OBJ meshes
    /// and PBR brushed-steel textures (Assets/_Project/Models/ElevatorPanel & Textures/Elevator).
    /// Strictly obeys AGENTS.md Patch #1 (Zero Light Leaks) & Patch #2 (Anti-Z-Fighting).
    /// </summary>
    public static partial class GreyboxCoreLoopBuilder
    {
        private const string ElevModelDir = "Assets/_Project/Models/ElevatorPanel";
        private const string ElevTexDir = "Assets/_Project/Textures/Elevator";

        private struct ElevatorAssets
        {
            public Mesh topCap;
            public Mesh rowSegment;
            public Mesh bottomCap;
            public Mesh bezel;
            public Mesh cap;

            public Texture2D steelAlbedo;
            public Texture2D steelMetalSmooth;
            public Texture2D steelNormal;
            public Texture2D capAlbedo;

            public Material matPanelSteel;
            public Material matWallSteel;
            public Material matChromeBezel;
            public Material matButtonCap;
            public Material matLedRing;
            public Material matBrassTrim;
            public Material matDarkRecess;
            public Material matFloorStone;
            public Material matMirrorGlass;
            public Material matCeilLight;
            public Material matLantern;
        }

        private static ElevatorAssets PrepareElevatorAssets()
        {
            var a = new ElevatorAssets();

            // 1. Configure PBR textures from uploaded zip
            string steelAlbPath = $"{ElevTexDir}/BrushedSteel_Albedo.png";
            string steelMsPath = $"{ElevTexDir}/BrushedSteel_MetallicSmoothness.png";
            string steelNrmPath = $"{ElevTexDir}/BrushedSteel_Normal.png";
            string capAlbPath = $"{ElevTexDir}/ButtonCap_Albedo.png";

            ConfigureElevTexture(steelAlbPath, isNormal: false, isLinear: false);
            ConfigureElevTexture(steelMsPath, isNormal: false, isLinear: true);
            ConfigureElevTexture(steelNrmPath, isNormal: true, isLinear: true);
            ConfigureElevTexture(capAlbPath, isNormal: false, isLinear: false);

            a.steelAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(steelAlbPath);
            a.steelMetalSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>(steelMsPath);
            a.steelNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(steelNrmPath);
            a.capAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(capAlbPath);

            // 2. Configure & load uploaded modular OBJ meshes (disable auto material creation)
            a.topCap = LoadElevMesh($"{ElevModelDir}/Panel_TopCap.obj");
            a.rowSegment = LoadElevMesh($"{ElevModelDir}/Panel_RowSegment.obj");
            a.bottomCap = LoadElevMesh($"{ElevModelDir}/Panel_BottomCap.obj");
            a.bezel = LoadElevMesh($"{ElevModelDir}/Button_Bezel.obj");
            a.cap = LoadElevMesh($"{ElevModelDir}/Button_Cap_Pressable.obj");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

            // 3. Dedicated hero elevator PBR materials
            a.matPanelSteel = CreateOrUpdatePackedMetalMat(
                $"{MatDir}/Mat_ElevatorPanelSteel.mat", urpLit,
                ArtPalette.ElevatorSteel, a.steelAlbedo, a.steelMetalSmooth, a.steelNormal,
                bumpScale: 0.55f, tiling: new Vector2(1f, 1f), metallicMul: 0.86f, smoothnessMul: 0.86f);

            a.matWallSteel = CreateOrUpdatePackedMetalMat(
                $"{MatDir}/Mat_ElevatorWallSteel.mat", urpLit,
                ArtPalette.ElevatorSteel, a.steelAlbedo, a.steelMetalSmooth, a.steelNormal,
                bumpScale: 0.48f, tiling: new Vector2(1.5f, 1.8f), metallicMul: 0.62f, smoothnessMul: 0.72f);

            a.matChromeBezel = CreateOrUpdateMat(
                $"{MatDir}/Mat_ElevatorChromeBezel.mat", urpLit,
                ArtPalette.ElevatorChrome, smoothness: 0.84f, metallic: 0.92f);

            a.matButtonCap = CreateOrUpdateMat(
                $"{MatDir}/Mat_ElevatorButtonCap.mat", urpLit,
                Color.white, smoothness: 0.46f, metallic: 0.16f, enableEmission: true, baseMap: a.capAlbedo);
            a.matButtonCap.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(a.matButtonCap);

            a.matLedRing = CreateOrUpdateMat(
                $"{MatDir}/Mat_ElevatorLedRing.mat", urpLit,
                ArtPalette.ElevatorDarkRecess, smoothness: 0.42f, metallic: 0.08f, enableEmission: true);
            a.matLedRing.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(a.matLedRing);

            a.matBrassTrim = CreateOrUpdateMat(
                $"{MatDir}/Mat_ElevatorBrassTrim.mat", urpLit,
                ArtPalette.ElevatorBrassTrim, smoothness: 0.62f, metallic: 0.82f,
                normalMap: a.steelNormal, bumpScale: 0.25f, tiling: new Vector2(2f, 2f));

            a.matDarkRecess = CreateOrUpdateMat(
                $"{MatDir}/Mat_ElevatorDarkRecess.mat", urpLit,
                ArtPalette.ElevatorDarkRecess, smoothness: 0.30f, metallic: 0.32f,
                normalMap: _tex.PbrAct2DarkMetal.Normal, bumpScale: 0.28f, tiling: new Vector2(2f, 2f));

            a.matFloorStone = CreateOrUpdateMat(
                $"{MatDir}/Mat_ElevatorFloorStone.mat", urpLit,
                ArtPalette.ElevatorFloorStone, smoothness: 0.24f, metallic: 0.04f,
                baseMap: _tex.PbrAct2DirtyTiles.Albedo, normalMap: _tex.PbrAct2DirtyTiles.Normal,
                bumpScale: 0.26f, tiling: new Vector2(3.5f, 3.5f), matteDiffuse: true);

            a.matMirrorGlass = CreateOrUpdateMat(
                $"{MatDir}/Mat_ElevatorMirrorGlass.mat", urpLit,
                ArtPalette.ElevatorMirrorTint, smoothness: 0.92f, metallic: 0.78f,
                transparent: true, enableEmission: true);
            a.matMirrorGlass.SetColor("_EmissionColor", ArtPalette.ElevatorMirrorEmit);
            EditorUtility.SetDirty(a.matMirrorGlass);

            a.matCeilLight = CreateOrUpdateMat(
                $"{MatDir}/Mat_ElevatorCeilLight.mat", urpLit,
                ArtPalette.LightElevatorCabin, smoothness: 0.18f, metallic: 0f, enableEmission: true, matteDiffuse: true);
            a.matCeilLight.SetColor("_EmissionColor", ArtPalette.LightElevatorCabin * 1.85f);
            EditorUtility.SetDirty(a.matCeilLight);

            a.matLantern = CreateOrUpdateMat(
                $"{MatDir}/Mat_ElevatorLantern.mat", urpLit,
                ArtPalette.LightElevatorCabin, smoothness: 0.2f, metallic: 0f, enableEmission: true, matteDiffuse: true);
            a.matLantern.SetColor("_EmissionColor", ArtPalette.LightElevatorCabin * 0.6f);
            EditorUtility.SetDirty(a.matLantern);

            // Upgrade global _matElevator brushed-steel tint too so exterior door frames across floors match seamlessly
            if (_matElevator != null && a.steelAlbedo != null)
            {
                _matElevator.SetTexture("_BaseMap", a.steelAlbedo);
                _matElevator.SetTexture("_BumpMap", a.steelNormal);
                _matElevator.SetFloat("_BumpScale", 0.35f);
                _matElevator.EnableKeyword("_NORMALMAP");
                EditorUtility.SetDirty(_matElevator);
            }

            return a;
        }

        private static void ConfigureElevTexture(string assetPath, bool isNormal, bool isLinear)
        {
            if (!File.Exists(assetPath)) return;
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool dirty = false;
            var targetType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != targetType) { importer.textureType = targetType; dirty = true; }
            if (importer.sRGBTexture == isLinear) { importer.sRGBTexture = !isLinear; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; dirty = true; }
            if (importer.anisoLevel < 4) { importer.anisoLevel = 4; dirty = true; }

            if (dirty) importer.SaveAndReimport();
        }

        private static Mesh LoadElevMesh(string assetPath)
        {
            if (!File.Exists(assetPath))
            {
                Debug.LogError($"[ElevatorBuilder] Missing OBJ model: {assetPath}");
                return null;
            }
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
                {
                    importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    dirty = true;
                }
                if (!importer.isReadable) { importer.isReadable = true; dirty = true; }
                if (dirty) importer.SaveAndReimport();
            }

            var objs = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < objs.Length; i++)
            {
                if (objs[i] is Mesh m) return m;
            }
            Debug.LogError($"[ElevatorBuilder] Could not extract Mesh from {assetPath}");
            return null;
        }

        private static Material CreateOrUpdatePackedMetalMat(
            string path,
            Shader shader,
            Color tint,
            Texture2D albedo,
            Texture2D metallicGlossMap,
            Texture2D normalMap,
            float bumpScale,
            Vector2 tiling,
            float metallicMul,
            float smoothnessMul)
        {
            var mat = CreateOrUpdateCustomMat(path, shader);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", metallicMul);
            mat.SetFloat("_Smoothness", smoothnessMul);
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
            mat.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");

            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (metallicGlossMap != null)
            {
                mat.SetTexture("_MetallicGlossMap", metallicGlossMap);
                mat.SetTextureScale("_MetallicGlossMap", tiling);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (normalMap != null)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static ElevatorController BuildPersistentElevator(Transform parent, FloorConfigSO preset, List<FloorDefinitionSO> floorSequence)
        {
            var a = PrepareElevatorAssets();

            var root = new GameObject("Elevator");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(-15.5f, 0f, -6.0f);

            var arch = new GameObject("CabinArchitecture").transform;
            arch.SetParent(root.transform, false);

            // =========================================================================
            // 1. STRUCTURAL AIRTIGHT SHELL (All TwoSided shadow casters -> 0 leaks!)
            // Floor ends strictly west of X = -14.12m (local 1.38m) per Patch #2.
            // =========================================================================
            CreateBox("CabinFloor", arch, new Vector3(-0.12f, -0.1f, 0f), new Vector3(2.96f, 0.2f, 3.4f), a.matFloorStone);
            CreateBox("CabinCeiling", arch, new Vector3(-0.12f, 3.16f, 0f), new Vector3(2.96f, 0.2f, 3.4f), a.matDarkRecess);
            CreateBox("CabinBackWall", arch, new Vector3(-1.55f, 1.56f, 0f), new Vector3(0.2f, 3.12f, 3.4f), a.matDarkRecess);
            CreateBox("CabinSouthWall", arch, new Vector3(-0.05f, 1.56f, -1.6f), new Vector3(2.92f, 3.12f, 0.2f), a.matDarkRecess);
            CreateBox("CabinNorthWall", arch, new Vector3(-0.05f, 1.56f, 1.6f), new Vector3(2.92f, 3.12f, 0.2f), a.matDarkRecess);

            // Floor Brass Perimeter Inlay Border (Y = 0.004m, non-overlapping with floor!)
            CreateBox("FloorInlay_W", arch, new Vector3(-1.26f, 0.004f, 0f), new Vector3(0.032f, 0.008f, 2.52f), a.matBrassTrim, collider: false);
            CreateBox("FloorInlay_E", arch, new Vector3(1.10f, 0.004f, 0f), new Vector3(0.032f, 0.008f, 2.52f), a.matBrassTrim, collider: false);
            CreateBox("FloorInlay_S", arch, new Vector3(-0.08f, 0.004f, -1.245f), new Vector3(2.33f, 0.008f, 0.032f), a.matBrassTrim, collider: false);
            CreateBox("FloorInlay_N", arch, new Vector3(-0.08f, 0.004f, 1.245f), new Vector3(2.33f, 0.008f, 0.032f), a.matBrassTrim, collider: false);

            // Grooved Doorway Threshold Sill Plate (bridges CabinFloor to hallway cleanly!)
            CreateBox("CabinThresholdPlate", arch, new Vector3(1.42f, 0.004f, 0f), new Vector3(0.32f, 0.008f, 2.04f), a.matPanelSteel, collider: false);
            for (int g = 0; g < 3; g++)
            {
                float gx = 1.34f + g * 0.07f;
                CreateBox($"SillGroove_{g + 1}", arch, new Vector3(gx, 0.009f, 0f), new Vector3(0.016f, 0.004f, 1.98f), a.matDarkRecess, collider: false);
            }

            // =========================================================================
            // 2. THREE-TIER VERTICAL WAINSCOT + BRUSHED STEEL WALL PANELS
            // =========================================================================
            // Corner Pilasters (seal wall junctions with crisp architectural shadows)
            CreateBox("Pilaster_SW", arch, new Vector3(-1.41f, 1.53f, -1.46f), new Vector3(0.11f, 3.06f, 0.11f), a.matDarkRecess, collider: false);
            CreateBox("Pilaster_NW", arch, new Vector3(-1.41f, 1.53f, 1.46f), new Vector3(0.11f, 3.06f, 0.11f), a.matDarkRecess, collider: false);
            CreateBox("Pilaster_SE", arch, new Vector3(1.30f, 1.53f, -1.46f), new Vector3(0.11f, 3.06f, 0.11f), a.matDarkRecess, collider: false);
            CreateBox("Pilaster_NE", arch, new Vector3(1.30f, 1.53f, 1.46f), new Vector3(0.11f, 3.06f, 0.11f), a.matDarkRecess, collider: false);

            // Back Wall (3 modular brushed-steel panels separated by dark reveals!)
            float[] backZs = { -0.95f, 0f, 0.95f };
            for (int i = 0; i < 3; i++)
            {
                CreateBox($"BackSteelPanel_{i + 1}", arch, new Vector3(-1.425f, 1.41f, backZs[i]), new Vector3(0.045f, 2.46f, 0.91f), a.matWallSteel, collider: false);
            }
            // Lower Kick Baseboard + Brass Datum Line + Upper Frieze
            CreateBox("BackKick", arch, new Vector3(-1.42f, 0.08f, 0f), new Vector3(0.06f, 0.16f, 2.86f), a.matDarkRecess, collider: false);
            CreateBox("BackBrassLow", arch, new Vector3(-1.41f, 0.17f, 0f), new Vector3(0.065f, 0.022f, 2.86f), a.matBrassTrim, collider: false);
            CreateBox("BackBrassHigh", arch, new Vector3(-1.41f, 2.65f, 0f), new Vector3(0.065f, 0.024f, 2.86f), a.matBrassTrim, collider: false);
            CreateBox("BackFrieze", arch, new Vector3(-1.415f, 2.86f, 0f), new Vector3(0.07f, 0.40f, 2.86f), a.matDarkRecess, collider: false);

            // Rear Wall Framed Architectural Mirror (centerpiece!)
            CreateBox("RearMirror_Backing", arch, new Vector3(-1.398f, 1.78f, 0f), new Vector3(0.016f, 1.42f, 0.88f), a.matDarkRecess, collider: false);
            CreateBox("RearMirror_Glass", arch, new Vector3(-1.384f, 1.78f, 0f), new Vector3(0.012f, 1.38f, 0.84f), a.matMirrorGlass, collider: false, castShadows: false);
            CreateBox("RearMirror_TrimL", arch, new Vector3(-1.382f, 1.78f, -0.435f), new Vector3(0.024f, 1.44f, 0.03f), a.matBrassTrim, collider: false);
            CreateBox("RearMirror_TrimR", arch, new Vector3(-1.382f, 1.78f, 0.435f), new Vector3(0.024f, 1.44f, 0.03f), a.matBrassTrim, collider: false);
            CreateBox("RearMirror_TrimT", arch, new Vector3(-1.382f, 2.49f, 0f), new Vector3(0.024f, 0.03f, 0.90f), a.matBrassTrim, collider: false);
            CreateBox("RearMirror_TrimB", arch, new Vector3(-1.382f, 1.07f, 0f), new Vector3(0.024f, 0.03f, 0.90f), a.matBrassTrim, collider: false);

            // Side Walls (South & North: 3 modular brushed-steel panels + brass datum + dark frieze)
            float[] sideXs = { -0.92f, -0.05f, 0.82f };
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "South" : "North";
                float zBase = side * 1.475f;
                for (int i = 0; i < 3; i++)
                {
                    CreateBox($"{tag}SteelPanel_{i + 1}", arch, new Vector3(sideXs[i], 1.41f, zBase), new Vector3(0.84f, 2.46f, 0.045f), a.matWallSteel, collider: false);
                }
                CreateBox($"{tag}Kick", arch, new Vector3(-0.05f, 0.08f, side * 1.47f), new Vector3(2.68f, 0.16f, 0.06f), a.matDarkRecess, collider: false);
                CreateBox($"{tag}BrassLow", arch, new Vector3(-0.05f, 0.17f, side * 1.46f), new Vector3(2.68f, 0.022f, 0.065f), a.matBrassTrim, collider: false);
                CreateBox($"{tag}BrassHigh", arch, new Vector3(-0.05f, 2.65f, side * 1.46f), new Vector3(2.68f, 0.024f, 0.065f), a.matBrassTrim, collider: false);
                CreateBox($"{tag}Frieze", arch, new Vector3(-0.05f, 2.86f, side * 1.465f), new Vector3(2.68f, 0.40f, 0.07f), a.matDarkRecess, collider: false);
            }

            // Satin Brass Handrails with Standoff Brackets
            BuildHandrailZ(arch, "Handrail_Back", -1.32f, 0.94f, -1.24f, 1.24f, -1.40f, a.matBrassTrim, a.matChromeBezel);
            BuildHandrailX(arch, "Handrail_North", 1.38f, 0.94f, -1.24f, 1.06f, 1.46f, a.matBrassTrim, a.matChromeBezel);
            // South rail stops clear of front-right COP console!
            BuildHandrailX(arch, "Handrail_South", -1.38f, 0.94f, -1.24f, 0.72f, -1.46f, a.matBrassTrim, a.matChromeBezel);

            // =========================================================================
            // 3. COFFERED BACKLIT CEILING + EMERGENCY HATCH + INTERCOM GRILLE
            // =========================================================================
            CreateBox("CeilSoffit_W", arch, new Vector3(-1.26f, 3.035f, 0f), new Vector3(0.46f, 0.07f, 3.00f), a.matDarkRecess, collider: false);
            CreateBox("CeilSoffit_E", arch, new Vector3(1.16f, 3.035f, 0f), new Vector3(0.46f, 0.07f, 3.00f), a.matDarkRecess, collider: false);
            CreateBox("CeilSoffit_S", arch, new Vector3(-0.05f, 3.035f, -1.28f), new Vector3(2.00f, 0.07f, 0.46f), a.matDarkRecess, collider: false);
            CreateBox("CeilSoffit_N", arch, new Vector3(-0.05f, 3.035f, 1.28f), new Vector3(2.00f, 0.07f, 0.46f), a.matDarkRecess, collider: false);
            // Crossed Brushed-Steel Ceiling Mullions creating 2x2 warm backlit hotel coffer panels!
            CreateBox("CeilMullion_X", arch, new Vector3(-0.05f, 3.028f, 0f), new Vector3(2.02f, 0.055f, 0.09f), a.matPanelSteel, collider: false);
            CreateBox("CeilMullion_Z", arch, new Vector3(-0.05f, 3.028f, 0f), new Vector3(0.09f, 0.055f, 2.02f), a.matPanelSteel, collider: false);
            float[] cxOff = { -0.54f, 0.44f };
            float[] czOff = { -0.54f, 0.54f };
            for (int ix = 0; ix < 2; ix++)
            {
                for (int iz = 0; iz < 2; iz++)
                {
                    CreateBox($"CeilDiffuser_{ix}_{iz}", arch, new Vector3(cxOff[ix], 3.048f, czOff[iz]), new Vector3(0.86f, 0.03f, 0.90f), a.matCeilLight, collider: false);
                }
            }
            // Subtle Ceiling Escape Hatch Outline (rear soffit — creepy horror detail!)
            CreateBox("EscapeHatch_Frame", arch, new Vector3(-0.85f, 3.005f, -1.24f), new Vector3(0.68f, 0.012f, 0.36f), a.matPanelSteel, collider: false);
            CreateBox("EscapeHatch_Seam", arch, new Vector3(-0.85f, 3.001f, -1.24f), new Vector3(0.60f, 0.010f, 0.28f), a.matDarkRecess, collider: false);

            // =========================================================================
            // 4. FRONT PORTAL, MULTI-PART SLIDING DOORS & INTERIOR RETURN JAMBS
            // Bottom of Facade_Top strictly at Y = 2.393m (7mm below Header_Elevator 2.400m -> zero Z-fighting!)
            // =========================================================================
            CreateBox("Facade_L", arch, new Vector3(1.50f, 1.22f, -1.06f), new Vector3(0.31f, 2.44f, 0.14f), a.matPanelSteel, collider: false);
            CreateBox("Facade_R", arch, new Vector3(1.50f, 1.22f, 1.06f), new Vector3(0.31f, 2.44f, 0.14f), a.matPanelSteel, collider: false);
            CreateBox("Facade_Top", arch, new Vector3(1.50f, 2.475f, 0f), new Vector3(0.316f, 0.164f, 2.26f), a.matPanelSteel, collider: false);
            // Brass accent trim framing the exterior doorway
            CreateBox("FacadeBrass_L", arch, new Vector3(1.66f, 1.20f, -1.11f), new Vector3(0.018f, 2.40f, 0.032f), a.matBrassTrim, collider: false);
            CreateBox("FacadeBrass_R", arch, new Vector3(1.66f, 1.20f, 1.11f), new Vector3(0.018f, 2.40f, 0.032f), a.matBrassTrim, collider: false);
            CreateBox("FacadeBrass_T", arch, new Vector3(1.66f, 2.42f, 0f), new Vector3(0.018f, 0.032f, 2.25f), a.matBrassTrim, collider: false);

            // Fixed Interior Return Columns flanking the doorway pocket (clear of sliding doors at X = 1.37..1.47!)
            CreateBox("InteriorJamb_L", arch, new Vector3(1.25f, 1.53f, -1.27f), new Vector3(0.14f, 3.06f, 0.48f), a.matWallSteel);
            CreateBox("InteriorJamb_R", arch, new Vector3(1.25f, 1.53f, 1.27f), new Vector3(0.14f, 3.06f, 0.48f), a.matWallSteel);
            CreateBox("InteriorHeaderTrack", arch, new Vector3(1.30f, 2.74f, 0f), new Vector3(0.22f, 0.66f, 2.12f), a.matDarkRecess, collider: false);
            CreateBox("InteriorHeaderBrass", arch, new Vector3(1.186f, 2.42f, 0f), new Vector3(0.02f, 0.026f, 2.08f), a.matBrassTrim, collider: false);

            // Multi-part Sliding Doors (structural brushed steel leaf + recessed center band + dark rubber center seal!)
            var leftDoor = BuildDetailedDoorLeaf("Door_Left", root.transform, new Vector3(1.42f, 1.2f, -1.26f), isLeft: true, a);
            var rightDoor = BuildDetailedDoorLeaf("Door_Right", root.transform, new Vector3(1.42f, 1.2f, 1.26f), isLeft: false, a);

            // =========================================================================
            // 5. EXTERIOR HALL CALL STATION + HALL LANTERN
            // =========================================================================
            var hallLantern = CreateBox("HallLantern_Lens", arch, new Vector3(1.665f, 2.55f, 0f), new Vector3(0.03f, 0.055f, 0.44f), a.matLantern, collider: false);
            CreateBox("HallLantern_Frame", arch, new Vector3(1.655f, 2.55f, 0f), new Vector3(0.026f, 0.09f, 0.50f), a.matDarkRecess, collider: false);

            BuildExteriorCallStation(arch, new Vector3(1.64f, 1.22f, -1.30f), a);

            // =========================================================================
            // 6. SAFE ZONE, CABIN SPOTLIGHT & BOX-PROJECTED REFLECTION PROBE
            // =========================================================================
            var safeZoneGo = new GameObject("ElevatorSafeZone");
            safeZoneGo.transform.SetParent(root.transform, false);
            safeZoneGo.transform.localPosition = new Vector3(-0.15f, 1.5f, 0f);
            var safeBox = safeZoneGo.AddComponent<BoxCollider>();
            safeBox.isTrigger = true;
            safeBox.size = new Vector3(2.85f, 3.0f, 3.0f);

            var lightGo = new GameObject("CabinLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.94f, 0f);
            lightGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var cabinLight = lightGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                cabinLight,
                ArtPalette.LightElevatorCabin,
                11.8f,
                6.4f,
                LightingStandards.CabinSpotAngle,
                LightingStandards.CabinInnerSpotAngle,
                LightShadows.Soft,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);

            // Local ReflectionProbe (0 FPS runtime cost!) gives brushed steel & chrome authentic warm metallic highlights
            var probeGo = new GameObject("CabinReflectionProbe");
            probeGo.transform.SetParent(root.transform, false);
            probeGo.transform.localPosition = new Vector3(-0.1f, 1.6f, 0f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.boxProjection = true;
            probe.size = new Vector3(3.0f, 3.2f, 3.2f);
            probe.resolution = 128;
            probe.intensity = 0.85f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = ArtPalette.ElevatorDarkRecess;

            // =========================================================================
            // 7. FRAMED DIGITAL FLOOR INDICATORS (Interior & Exterior)
            // =========================================================================
            var indicators = new List<ElevatorIndicatorDisplay>
            {
                BuildFloorIndicator("Indicator_Exterior", root.transform, new Vector3(1.66f, 2.78f, 0f), Quaternion.Euler(0f, -90f, 0f), a),
                BuildFloorIndicator("Indicator_Interior", root.transform, new Vector3(1.18f, 2.72f, 0f), Quaternion.Euler(0f, 90f, 0f), a)
            };

            // =========================================================================
            // 8. HERO MODULAR CAR OPERATING PANEL (COP) — Uploaded OBJ Meshes!
            // Mounted directly on the front-right interior return column facing -X into cabin.
            // =========================================================================
            var controller = root.AddComponent<ElevatorController>();
            var copPanel = BuildModularCOP(root.transform, controller, floorSequence, a);

            // Through-wall highlight shell (unchanged gameplay readability)
            var highlightRenderers = new List<Renderer>();
            var hlShell = CreateBox("ThroughWallHighlight_Shell", root.transform, new Vector3(1.38f, 1.25f, 0f), new Vector3(0.35f, 2.5f, 2.2f), _matHighlight, collider: false);
            highlightRenderers.Add(hlShell.GetComponent<Renderer>());

            controller.Configure(
                leftDoor, rightDoor,
                new Vector3(1.42f, 1.2f, -1.26f), new Vector3(1.42f, 1.2f, -0.51f),
                new Vector3(1.42f, 1.2f, 1.26f), new Vector3(1.42f, 1.2f, 0.51f),
                safeBox, copPanel, highlightRenderers, indicators,
                hallLantern.GetComponent<Renderer>(), cabinLight, preset);

            return controller;
        }

        private static Transform BuildDetailedDoorLeaf(string name, Transform parent, Vector3 localPos, bool isLeft, ElevatorAssets a)
        {
            var leaf = CreateBox(name, parent, localPos, new Vector3(0.10f, 2.4f, 1.02f), a.matWallSteel);
            // Clean architectural hotel door detailing: dark center rubber astragal seal, lower kickplate + brass line, outer vertical edge reveal
            float edgeSign = isLeft ? 1f : -1f;
            CreateBox("RubberSeal", leaf.transform, new Vector3(0f, 0f, edgeSign * 0.495f), new Vector3(1.02f, 1.0f, 0.018f), a.matDarkRecess, collider: false);
            CreateBox("DoorTrim_Bot", leaf.transform, new Vector3(0f, -0.46f, 0f), new Vector3(1.08f, 0.06f, 0.98f), a.matDarkRecess, collider: false);
            CreateBox("DoorBrassLine", leaf.transform, new Vector3(0f, -0.41f, 0f), new Vector3(1.10f, 0.012f, 0.98f), a.matBrassTrim, collider: false);
            CreateBox("DoorBrassTop", leaf.transform, new Vector3(0f, 0.465f, 0f), new Vector3(1.08f, 0.010f, 0.98f), a.matBrassTrim, collider: false);
            CreateBox("DoorOuterReveal", leaf.transform, new Vector3(0f, 0.02f, -edgeSign * 0.47f), new Vector3(1.05f, 0.88f, 0.018f), a.matDarkRecess, collider: false);
            return leaf.transform;
        }

        private static void BuildHandrailZ(Transform parent, string name, float x, float y, float zMin, float zMax, float wallX, Material railMat, Material bracketMat)
        {
            float len = Mathf.Abs(zMax - zMin);
            float mid = (zMin + zMax) * 0.5f;
            CreateBox(name, parent, new Vector3(x, y, mid), new Vector3(0.042f, 0.036f, len), railMat, collider: false);
            for (int i = 0; i < 4; i++)
            {
                float z = Mathf.Lerp(zMin + 0.18f, zMax - 0.18f, i / 3f);
                float bx = (x + wallX) * 0.5f;
                CreateBox($"{name}_Brk_{i}", parent, new Vector3(bx, y, z), new Vector3(Mathf.Abs(x - wallX), 0.022f, 0.028f), bracketMat, collider: false);
            }
        }

        private static void BuildHandrailX(Transform parent, string name, float z, float y, float xMin, float xMax, float wallZ, Material railMat, Material bracketMat)
        {
            float len = Mathf.Abs(xMax - xMin);
            float mid = (xMin + xMax) * 0.5f;
            CreateBox(name, parent, new Vector3(mid, y, z), new Vector3(len, 0.036f, 0.042f), railMat, collider: false);
            for (int i = 0; i < 3; i++)
            {
                float x = Mathf.Lerp(xMin + 0.18f, xMax - 0.18f, i / 2f);
                float bz = (z + wallZ) * 0.5f;
                CreateBox($"{name}_Brk_{i}", parent, new Vector3(x, y, bz), new Vector3(0.028f, 0.022f, Mathf.Abs(z - wallZ)), bracketMat, collider: false);
            }
        }

        private static void BuildExteriorCallStation(Transform parent, Vector3 localPos, ElevatorAssets a)
        {
            var go = new GameObject("ExteriorCallStation");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); // Faces +X out into lobby/hallway
            go.transform.localScale = Vector3.one * 1.25f;

            SpawnStaticObj("Call_TopCap", go.transform, a.topCap, a.matPanelSteel, new Vector3(0f, 0.028f, 0f));
            SpawnStaticObj("Call_Row", go.transform, a.rowSegment, a.matPanelSteel, Vector3.zero);
            SpawnStaticObj("Call_BottomCap", go.transform, a.bottomCap, a.matPanelSteel, new Vector3(0f, -0.028f, 0f));
            SpawnStaticObj("Call_Bezel", go.transform, a.bezel, a.matChromeBezel, new Vector3(0f, 0f, 0.012f));
            SpawnStaticObj("Call_Cap", go.transform, a.cap, a.matButtonCap, new Vector3(0f, 0f, 0.0128f));

            var led = CreateBox("Call_Led", go.transform, new Vector3(0f, 0.026f, 0.0138f), new Vector3(0.018f, 0.006f, 0.003f), a.matLantern, collider: false);
            var callMpb = new MaterialPropertyBlock();
            callMpb.SetColor("_BaseColor", ArtPalette.ElevatorButtonAmber);
            callMpb.SetColor("_EmissionColor", ArtPalette.ElevatorButtonAmber * 1.45f);
            led.GetComponent<Renderer>().SetPropertyBlock(callMpb);
        }

        private static ModularElevatorPanel BuildModularCOP(Transform parent, ElevatorController controller, List<FloorDefinitionSO> floorSequence, ElevatorAssets a)
        {
            // Dark recessed bezel backing plate flush on front face of InteriorJamb_L (X = 1.178f, Z = -1.26f)
            var copRoot = new GameObject("CarOperatingPanel_COP");
            copRoot.transform.SetParent(parent, false);
            copRoot.transform.localPosition = new Vector3(1.176f, 1.56f, -1.26f);
            copRoot.transform.localRotation = Quaternion.Euler(0f, -90f, 0f); // Local +Z faces -X straight into cabin!

            // Slim brushed-steel & brass decorative surround framing the modular panel (sized for L..9 + Act 3 rows!)
            CreateBox("COP_BackingFrame", copRoot.transform, new Vector3(0f, -0.22f, -0.010f), new Vector3(0.32f, 1.24f, 0.022f), a.matDarkRecess, collider: true, castShadows: false);
            CreateBox("COP_TrimL", copRoot.transform, new Vector3(-0.162f, -0.22f, -0.004f), new Vector3(0.010f, 1.25f, 0.026f), a.matBrassTrim, collider: false);
            CreateBox("COP_TrimR", copRoot.transform, new Vector3(0.162f, -0.22f, -0.004f), new Vector3(0.010f, 1.25f, 0.026f), a.matBrassTrim, collider: false);
            CreateBox("COP_TrimT", copRoot.transform, new Vector3(0f, 0.405f, -0.004f), new Vector3(0.334f, 0.012f, 0.026f), a.matBrassTrim, collider: false);
            CreateBox("COP_TrimB", copRoot.transform, new Vector3(0f, -0.845f, -0.004f), new Vector3(0.334f, 0.012f, 0.026f), a.matBrassTrim, collider: false);

            // Header Status LED Strip + Engraved "FLOOR SELECT" World-Space plaque
            var statusStrip = CreateBox("COP_StatusStrip", copRoot.transform, new Vector3(0f, 0.255f, 0.005f), new Vector3(0.22f, 0.016f, 0.008f), a.matLantern, collider: false);

            var hdrCanvasGo = new GameObject("COP_HeaderLabel");
            hdrCanvasGo.transform.SetParent(copRoot.transform, false);
            hdrCanvasGo.transform.localPosition = new Vector3(0f, 0.315f, 0.006f);
            hdrCanvasGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var hdrCanvas = hdrCanvasGo.AddComponent<Canvas>();
            hdrCanvas.renderMode = RenderMode.WorldSpace;
            var hdrRt = hdrCanvasGo.GetComponent<RectTransform>();
            hdrRt.sizeDelta = new Vector2(280f, 54f);
            hdrRt.localScale = Vector3.one * 0.00095f;
            var hdrTxtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            hdrTxtGo.transform.SetParent(hdrCanvasGo.transform, false);
            var hdrTxt = hdrTxtGo.GetComponent<Text>();
            hdrTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hdrTxt.fontSize = 30;
            hdrTxt.fontStyle = FontStyle.Bold;
            hdrTxt.alignment = TextAnchor.MiddleCenter;
            hdrTxt.color = ArtPalette.ElevatorBrassTrim;
            hdrTxt.raycastTarget = false;
            hdrTxt.text = "FLOOR SELECT";
            hdrTxt.rectTransform.anchorMin = Vector2.zero;
            hdrTxt.rectTransform.anchorMax = Vector2.one;
            hdrTxt.rectTransform.offsetMin = Vector2.zero;
            hdrTxt.rectTransform.offsetMax = Vector2.zero;

            // Intercom Speaker Grille (tucked right above header!)
            for (int s = 0; s < 4; s++)
            {
                float sy = 0.56f + s * 0.022f;
                CreateBox($"IntercomSlot_{s}", copRoot.transform, new Vector3(0f, sy, 0.004f), new Vector3(0.18f, 0.008f, 0.008f), a.matDarkRecess, collider: false);
            }
            CreateBox("IntercomPlate", copRoot.transform, new Vector3(0f, 0.593f, -0.006f), new Vector3(0.24f, 0.13f, 0.016f), a.matPanelSteel, collider: false);

            // Keyed Emergency Plate low below expandable zone (leaves plenty of room for Act 3 dynamic rows!)
            CreateBox("KeyPlate", copRoot.transform, new Vector3(0f, -0.96f, -0.006f), new Vector3(0.24f, 0.12f, 0.016f), a.matPanelSteel, collider: false);
            var keyCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            keyCyl.name = "FireKeyCylinder";
            keyCyl.transform.SetParent(copRoot.transform, false);
            keyCyl.transform.localPosition = new Vector3(0f, -0.96f, 0.006f);
            keyCyl.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            keyCyl.transform.localScale = new Vector3(0.032f, 0.006f, 0.032f);
            keyCyl.GetComponent<Renderer>().sharedMaterial = a.matBrassTrim;
            keyCyl.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(keyCyl.GetComponent<Collider>());

            // Scaled Modular Panel Root (1.28x -> fits L..9 + Act 3 10..13 + ServiceRow comfortably inside brass frame!)
            var panelGo = new GameObject("ModularButtonPanel");
            panelGo.transform.SetParent(copRoot.transform, false);
            panelGo.transform.localPosition = new Vector3(0f, 0.155f, 0.001f);
            panelGo.transform.localRotation = Quaternion.identity;
            panelGo.transform.localScale = Vector3.one * 1.28f;

            var floorGrid = new GameObject("FloorGrid").transform;
            floorGrid.SetParent(panelGo.transform, false);
            var serviceRow = new GameObject("ServiceRow").transform;
            serviceRow.SetParent(panelGo.transform, false);

            var panel = panelGo.AddComponent<ModularElevatorPanel>();
            panel.ConfigureAssets(
                controller,
                a.topCap, a.rowSegment, a.bottomCap, a.bezel, a.cap,
                a.matPanelSteel, a.matChromeBezel, a.matButtonCap, a.matLedRing, a.matDarkRecess,
                floorGrid, serviceRow, statusStrip.GetComponent<Renderer>());

            // Populate initial visible floor buttons (L, 1, 2, ..., 9). Hidden story floors (e.g. Lobby? / ?) spawn dynamically!
            var entries = new List<ModularElevatorPanel.ButtonEntry>();
            if (floorSequence != null)
            {
                for (int i = 0; i < floorSequence.Count; i++)
                {
                    var def = floorSequence[i];
                    if (def == null || def.hiddenUntilUnlocked) continue;
                    string lbl = string.IsNullOrEmpty(def.panelButtonLabel) ? def.floorDisplayCode : def.panelButtonLabel;
                    entries.Add(new ModularElevatorPanel.ButtonEntry { floorIndex = i, label = lbl });
                }
            }
            if (entries.Count == 0)
            {
                entries.Add(new ModularElevatorPanel.ButtonEntry { floorIndex = 0, label = "L" });
                entries.Add(new ModularElevatorPanel.ButtonEntry { floorIndex = 1, label = "1" });
            }

            panel.BuildInitialGrid(entries, includeServiceButtons: true);
            return panel;
        }

        private static GameObject SpawnStaticObj(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static ElevatorIndicatorDisplay BuildFloorIndicator(string name, Transform parent, Vector3 localPos, Quaternion localRot, ElevatorAssets a)
        {
            var housing = new GameObject(name);
            housing.transform.SetParent(parent, false);
            housing.transform.localPosition = localPos;
            housing.transform.localRotation = localRot;

            // Beveled Brushed-Steel + Brass architectural frame behind the digital readout!
            CreateBox("FrameBack", housing.transform, new Vector3(0f, 0f, 0.014f), new Vector3(0.84f, 0.34f, 0.028f), a.matPanelSteel, collider: false);
            CreateBox("FrameBrassBot", housing.transform, new Vector3(0f, -0.175f, 0.016f), new Vector3(0.86f, 0.022f, 0.032f), a.matBrassTrim, collider: false);
            CreateBox("FrameRecess", housing.transform, new Vector3(0f, 0f, 0.004f), new Vector3(0.76f, 0.27f, 0.010f), a.matDarkRecess, collider: false);

            var canvasGo = new GameObject("DisplayCanvas");
            canvasGo.transform.SetParent(housing.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, -0.004f);
            canvasGo.transform.localRotation = Quaternion.identity;

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(180f, 68f);
            rt.localScale = Vector3.one * 0.0040f;

            var bgGo = new GameObject("BG", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bg = bgGo.GetComponent<Image>();
            bg.rectTransform.anchorMin = Vector2.zero;
            bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;
            bg.color = ArtPalette.AmbientDarkGround;

            var textGo = new GameObject("FloorCode", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(canvasGo.transform, false);
            var text = textGo.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 44;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            text.color = ArtPalette.LightElevatorCabin;
            text.text = "L";

            var disp = housing.AddComponent<ElevatorIndicatorDisplay>();
            disp.Configure(text, bg);
            return disp;
        }
    }
}

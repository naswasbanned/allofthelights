using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Prepares & spawns the uploaded Industrial Toggle Switch (beveled faceplate, recessed screws,
    /// hinged paddle lever, curved green LED diffuser lens) paired with the CC0 Freesound SFX clip
    /// (Assets/_Project/Audio/SFX/SFX_SwitchToggle_371372.mp3 by Iamgiorgio).
    /// Strictly obeys AGENTS.md Patch #1 (light parented under unscaled swGo, outward Spot only).
    /// </summary>
    public static partial class GreyboxCoreLoopBuilder
    {
        private const string SwitchModelDir = "Assets/_Project/Models/LightSwitch";
        private const string SwitchTexDir = "Assets/_Project/Textures/LightSwitch";
        private const string SwitchAudioPath = "Assets/_Project/Audio/SFX/SFX_SwitchToggle_371372.mp3";
        private const string SwitchTrimAPath = "Assets/_Project/Audio/SFX/SFX_SwitchClick_A.wav";
        private const string SwitchTrimBPath = "Assets/_Project/Audio/SFX/SFX_SwitchClick_B.wav";

        private struct SwitchAssets
        {
            public Mesh faceplate;
            public Mesh recessPocket;
            public Mesh screwHead;
            public Mesh screwSlot;
            public Mesh lever;
            public Mesh indicatorLens;
            public Material matPolymer;
            public Material matScrewMetal;
            public Material matRecessDark;
            public Material matIndicatorLens;
            public AudioClip toggleClip;
        }

        private static SwitchAssets _switchAssets;

        private static void PrepareSwitchAssets()
        {
            var a = new SwitchAssets();

            string albPath = $"{SwitchTexDir}/MattePolymer_Albedo.png";
            string msPath = $"{SwitchTexDir}/MattePolymer_MetallicSmoothness.png";
            string nrmPath = $"{SwitchTexDir}/MattePolymer_Normal.png";
            string lensPath = $"{SwitchTexDir}/IndicatorLens_Off_Albedo.png";

            ConfigureElevTexture(albPath, isNormal: false, isLinear: false);
            ConfigureElevTexture(msPath, isNormal: false, isLinear: true);
            ConfigureElevTexture(nrmPath, isNormal: true, isLinear: true);
            ConfigureElevTexture(lensPath, isNormal: false, isLinear: false);

            var alb = AssetDatabase.LoadAssetAtPath<Texture2D>(albPath);
            var ms = AssetDatabase.LoadAssetAtPath<Texture2D>(msPath);
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
            var lensAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(lensPath);

            var generated = SwitchMeshGenerator.GenerateAll();
            a.faceplate = generated.faceplate;
            a.recessPocket = generated.recessPocket;
            a.screwHead = generated.screwHead;
            a.screwSlot = generated.screwSlot;
            a.lever = generated.lever;
            a.indicatorLens = generated.indicatorLens;

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

            // Crisp clean cool off-white matte polymer matching spec sheet (pure clean matte, zero normal-map tangent artifacts!)
            a.matPolymer = CreateOrUpdateMat(
                $"{MatDir}/Mat_SwitchPolymer.mat", urpLit,
                ArtPalette.SwitchBodyWhite, smoothness: 0.30f, metallic: 0.0f,
                baseMap: null, normalMap: null, bumpScale: 0.0f, tiling: new Vector2(1f, 1f), matteDiffuse: true);

            a.matScrewMetal = CreateOrUpdateMat(
                $"{MatDir}/Mat_SwitchScrewMetal.mat", urpLit,
                new Color(0.84f, 0.87f, 0.90f, 1f), smoothness: 0.72f, metallic: 0.35f);

            a.matRecessDark = CreateOrUpdateMat(
                $"{MatDir}/Mat_SwitchRecessDark.mat", urpLit,
                new Color(0.06f, 0.07f, 0.08f, 1f), smoothness: 0.12f, metallic: 0.0f, matteDiffuse: true);

            a.matIndicatorLens = CreateOrUpdateMat(
                $"{MatDir}/Mat_SwitchIndicatorLens.mat", urpLit,
                new Color(0.02f, 0.72f, 0.14f, 1f), smoothness: 0.86f, metallic: 0.02f, enableEmission: true, baseMap: null);
            // Non-black initial emission ensures URP keeps the _EMISSION shader variant compiled (pure emerald green post-ACES)
            a.matIndicatorLens.SetColor("_EmissionColor", ArtPalette.SwitchLedGreen * 2.1f);
            EditorUtility.SetDirty(a.matIndicatorLens);

            if (File.Exists(SwitchTrimAPath))
            {
                AssetDatabase.ImportAsset(SwitchTrimAPath, ImportAssetOptions.ForceSynchronousImport);
                var ai = AssetImporter.GetAtPath(SwitchTrimAPath) as AudioImporter;
                if (ai != null)
                {
                    var settings = ai.defaultSampleSettings;
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat = AudioCompressionFormat.PCM;
                    ai.defaultSampleSettings = settings;
                    ai.SaveAndReimport();
                }
                a.toggleClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SwitchTrimAPath);
            }
            else if (File.Exists(SwitchAudioPath))
            {
                AssetDatabase.ImportAsset(SwitchAudioPath, ImportAssetOptions.ForceSynchronousImport);
                var ai = AssetImporter.GetAtPath(SwitchAudioPath) as AudioImporter;
                if (ai != null)
                {
                    var settings = ai.defaultSampleSettings;
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat = AudioCompressionFormat.PCM;
                    ai.defaultSampleSettings = settings;
                    ai.SaveAndReimport();
                }
                a.toggleClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SwitchAudioPath);
            }

            _switchAssets = a;
        }

        private static (Transform leverPivot, Renderer lensRenderer, Renderer pilotLedRenderer) BuildIndustrialSwitchVisual(Transform swGo)
        {
            if (_switchAssets.faceplate == null)
                PrepareSwitchAssets();

            // Uniform 1.9x scale -> crisp 14.1cm x 22.4cm off-white industrial toggle switch matching spec sheet!
            var vis = new GameObject("SwitchVisual").transform;
            vis.SetParent(swGo, false);
            vis.localPosition = new Vector3(0f, 0f, -0.052f);
            vis.localRotation = Quaternion.identity;
            vis.localScale = Vector3.one * 1.9f;

            // castShadows: false on tiny thin faceplate/lever avoids point-blank flashlight self-shadow acne (wall behind casts TwoSided shadows!)
            SpawnSwitchMesh("Switch_Faceplate", vis, _switchAssets.faceplate, _switchAssets.matPolymer, Vector3.zero, Quaternion.identity, castShadows: false);
            SpawnSwitchMesh("Switch_RecessPocket", vis, _switchAssets.recessPocket, _switchAssets.matRecessDark, Vector3.zero, Quaternion.identity, castShadows: false);

            // Single recessed metallic slotted mounting screw at top (exact spec sheet [01] METAL MOUNTING SCREW, no bottom screw!)
            SpawnSwitchMesh("Switch_Screw_Top", vis, _switchAssets.screwHead, _switchAssets.matScrewMetal, Vector3.zero, Quaternion.identity, castShadows: false);
            SpawnSwitchMesh("Switch_Screw_Slot", vis, _switchAssets.screwSlot, _switchAssets.matRecessDark, Vector3.zero, Quaternion.identity, castShadows: false);

            // Hinged paddle lever (local pivot centered in cutout at Y = -0.008, Z = 0.0055) + curved indicator lens inside barrel slot
            var leverGo = SpawnSwitchMesh("Switch_Lever", vis, _switchAssets.lever, _switchAssets.matPolymer, new Vector3(0f, -0.008f, 0.0055f), Quaternion.identity, castShadows: false);
            var lensGo = SpawnSwitchMesh("Switch_IndicatorLens", leverGo.transform, _switchAssets.indicatorLens, _switchAssets.matIndicatorLens, Vector3.zero, Quaternion.identity, castShadows: false);

            return (leverGo.transform, lensGo.GetComponent<Renderer>(), null);
        }

        private static Mesh LoadSwitchMesh(string path, float smoothingAngle)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.importNormals != ModelImporterNormals.Calculate)
                {
                    importer.importNormals = ModelImporterNormals.Calculate;
                    changed = true;
                }
                if (Mathf.Abs(importer.normalSmoothingAngle - smoothingAngle) > 0.1f)
                {
                    importer.normalSmoothingAngle = smoothingAngle;
                    changed = true;
                }
                if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
                {
                    importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    changed = true;
                }
                if (changed)
                    importer.SaveAndReimport();
            }
            return LoadElevMesh(path);
        }

        private static GameObject SpawnSwitchMesh(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos, Quaternion localRot, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        private static AudioClip LoadPcmAudioClip(string assetPath)
        {
            if (!File.Exists(assetPath)) return null;
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var ai = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (ai != null)
            {
                var settings = ai.defaultSampleSettings;
                if (settings.loadType != AudioClipLoadType.DecompressOnLoad || settings.compressionFormat != AudioCompressionFormat.PCM)
                {
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat = AudioCompressionFormat.PCM;
                    ai.defaultSampleSettings = settings;
                    ai.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
        }
    }
}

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
            public Mesh screw;
            public Mesh lever;
            public Mesh indicatorLens;
            public Material matPolymer;
            public Material matScrewMetal;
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

            a.faceplate = LoadElevMesh($"{SwitchModelDir}/Switch_Faceplate.obj");
            a.screw = LoadElevMesh($"{SwitchModelDir}/Switch_Screw.obj");
            a.lever = LoadElevMesh($"{SwitchModelDir}/Switch_Lever.obj");
            a.indicatorLens = LoadElevMesh($"{SwitchModelDir}/Switch_IndicatorLens.obj");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

            // Crisp light off-white matte industrial polymer matching spec sheet (metallic=0, matte diffuse!)
            a.matPolymer = CreateOrUpdateMat(
                $"{MatDir}/Mat_SwitchPolymer.mat", urpLit,
                ArtPalette.SwitchBodyWhite, smoothness: 0.26f, metallic: 0.0f,
                baseMap: alb, normalMap: nrm, bumpScale: 0.22f, tiling: new Vector2(1f, 1f), matteDiffuse: true);

            a.matScrewMetal = CreateOrUpdateMat(
                $"{MatDir}/Mat_SwitchScrewMetal.mat", urpLit,
                ArtPalette.ElevatorChrome, smoothness: 0.80f, metallic: 0.88f);

            a.matIndicatorLens = CreateOrUpdateMat(
                $"{MatDir}/Mat_SwitchIndicatorLens.mat", urpLit,
                ArtPalette.SwitchLedGreen, smoothness: 0.84f, metallic: 0.04f, enableEmission: true, baseMap: lensAlb);
            // Non-black initial emission ensures URP keeps the _EMISSION shader variant compiled
            a.matIndicatorLens.SetColor("_EmissionColor", ArtPalette.SwitchLedGreen * 3.4f);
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

            // Uniform 2.0x scale -> crisp 14.8cm x 23.6cm off-white industrial toggle switch matching spec sheet!
            var vis = new GameObject("SwitchVisual").transform;
            vis.SetParent(swGo, false);
            vis.localPosition = new Vector3(0f, 0f, -0.052f);
            vis.localRotation = Quaternion.identity;
            vis.localScale = Vector3.one * 2.0f;

            // castShadows: false on tiny thin faceplate/lever avoids point-blank flashlight self-shadow acne (wall behind casts TwoSided shadows!)
            SpawnSwitchMesh("Switch_Faceplate", vis, _switchAssets.faceplate, _switchAssets.matPolymer, Vector3.zero, Quaternion.identity, castShadows: false);

            // User note: "bautnya diganti lampu hijau" -> replace top mounting screw with a sleek recessed green jewel pilot LED!
            // (No bottom screw either, matching the spec sheet cleanly.)
            var bezel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bezel.name = "PilotLed_Bezel";
            bezel.transform.SetParent(vis, false);
            bezel.transform.localPosition = new Vector3(0f, 0.038f, 0.0116f);
            bezel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            bezel.transform.localScale = new Vector3(0.0115f, 0.0014f, 0.0115f);
            bezel.GetComponent<Renderer>().sharedMaterial = _switchAssets.matScrewMetal;
            bezel.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(bezel.GetComponent<Collider>());

            var pilot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pilot.name = "PilotLed_Lens";
            pilot.transform.SetParent(vis, false);
            pilot.transform.localPosition = new Vector3(0f, 0.038f, 0.0124f);
            pilot.transform.localScale = new Vector3(0.0086f, 0.0086f, 0.0046f);
            var pilotRend = pilot.GetComponent<Renderer>();
            pilotRend.sharedMaterial = _switchAssets.matIndicatorLens;
            pilotRend.shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(pilot.GetComponent<Collider>());

            // Hinged paddle lever (local pivot exactly at hinge axis Z = 0.006)
            var leverGo = SpawnSwitchMesh("Switch_Lever", vis, _switchAssets.lever, _switchAssets.matPolymer, new Vector3(0f, 0f, 0.006f), Quaternion.identity, castShadows: false);
            var lensGo = SpawnSwitchMesh("Switch_IndicatorLens", leverGo.transform, _switchAssets.indicatorLens, _switchAssets.matIndicatorLens, Vector3.zero, Quaternion.identity, castShadows: false);

            return (leverGo.transform, lensGo.GetComponent<Renderer>(), pilotRend);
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
    }
}

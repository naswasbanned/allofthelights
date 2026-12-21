using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Builds & caches REUSABLE Unity prefabs for all uploaded 3D prop packs:
    /// - Mannequin Trio Pack (3 linen/walnut/chrome mannequins for Floor 7 & future Acts)
    /// - Office Chair Prop (static swivel chair for all offices, F4 return, F6 stacks, F8 ceiling)
    /// - Desk & PC Set (Oak/White desk, Cream Monitor, Mechanical Keyboard, Wireless Mouse, Walnut-Slat PC Tower)
    /// - Composite Hero Workstation (Desk + Chair + Monitor + KB + Mouse + PC Tower)
    ///
    /// All prefabs are saved to Assets/_Project/Prefabs/Props/ so future agents & designers
    /// can drag-and-drop them directly into any scene or call SpawnProp(...) from floor builders.
    /// </summary>
    public static partial class GreyboxCoreLoopBuilder
    {
        public const string PropsPrefabDir = "Assets/_Project/Prefabs/Props";
        private const string PropsModelDir = "Assets/_Project/Models/Props";
        private const string PropsTexDir = "Assets/_Project/Textures/Props";
        private const string FlashAudioPath = "Assets/_Project/Audio/SFX/SFX_Flashlight_863876.mp3";

        private struct ReusablePropPrefabs
        {
            public GameObject desk;
            public GameObject chair;
            public GameObject monitor;
            public GameObject keyboard;
            public GameObject mouse;
            public GameObject pcTower;
            public GameObject workstationFull;
            public GameObject mannequin1;
            public GameObject mannequin2;
            public GameObject mannequin3;
        }

        private static ReusablePropPrefabs _props;

        [MenuItem("All of the Lights/Rebuild Reusable Prop Prefabs")]
        public static void BuildReusablePropPrefabs()
        {
            Directory.CreateDirectory(PropsPrefabDir);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

            // 1. Configure all textures from the 3 uploaded packs
            ConfigurePropTextures();

            // 2. Build clean shared PBR materials (reused across all prop prefabs -> tiny draw call overhead!)
            var mats = new Dictionary<string, Material>
            {
                // Mannequins
                ["Mat_LinenFabric"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_LinenFabric.mat", urpLit,
                    Color.white, 0.14f, 0.0f,
                    baseMap: LoadTex($"{PropsTexDir}/Mannequins/LinenFabric_Albedo.png"),
                    normalMap: LoadTex($"{PropsTexDir}/Mannequins/LinenFabric_Normal.png"),
                    bumpScale: 0.45f, matteDiffuse: true),
                ["Mat_DarkWalnutWood"] = CreateOrUpdatePackedMetalMat($"{MatDir}/Mat_Prop_DarkWalnut.mat", urpLit,
                    Color.white,
                    LoadTex($"{PropsTexDir}/Mannequins/DarkWalnut_Albedo.png"),
                    LoadTex($"{PropsTexDir}/Mannequins/DarkWalnut_MetallicSmoothness.png"),
                    LoadTex($"{PropsTexDir}/Mannequins/DarkWalnut_Normal.png"),
                    bumpScale: 0.40f, tiling: Vector2.one, metallicMul: 0.90f, smoothnessMul: 0.90f),
                ["Mat_BrushedChrome"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_BrushedChrome.mat", urpLit,
                    ArtPalette.ElevatorChrome, 0.85f, 0.92f),

                // Office Chair
                ["Mat_OfficeFabric"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_OfficeFabric.mat", urpLit,
                    Color.white, 0.12f, 0.0f,
                    baseMap: LoadTex($"{PropsTexDir}/OfficeChair/OfficeFabric_Albedo.png"),
                    normalMap: LoadTex($"{PropsTexDir}/OfficeChair/OfficeFabric_Normal.png"),
                    bumpScale: 0.48f, matteDiffuse: true),
                ["Mat_BlackPlastic"] = CreateOrUpdatePackedMetalMat($"{MatDir}/Mat_Prop_BlackPlastic.mat", urpLit,
                    Color.white,
                    LoadTex($"{PropsTexDir}/OfficeChair/BlackPlastic_Albedo.png"),
                    LoadTex($"{PropsTexDir}/OfficeChair/BlackPlastic_MetallicSmoothness.png"),
                    null, bumpScale: 0.2f, tiling: Vector2.one, metallicMul: 0.85f, smoothnessMul: 0.82f),
                ["Mat_DarkSteel"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_DarkSteel.mat", urpLit,
                    ArtPalette.WallTrimCharcoal, 0.68f, 0.82f),

                // Desk & PC Set
                ["Mat_LightOakWood"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_LightOak.mat", urpLit,
                    Color.white, 0.24f, 0.0f,
                    baseMap: LoadTex($"{PropsTexDir}/DeskAndPC/LightOak_Albedo.png"),
                    normalMap: LoadTex($"{PropsTexDir}/DeskAndPC/LightOak_Normal.png"),
                    bumpScale: 0.35f, matteDiffuse: true),
                ["Mat_WhiteSteel"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_WhiteSteel.mat", urpLit,
                    Color.white, 0.36f, 0.32f,
                    baseMap: LoadTex($"{PropsTexDir}/DeskAndPC/WhiteSteel_Albedo.png"),
                    matteDiffuse: false),
                ["Mat_CreamChassis"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_CreamChassis.mat", urpLit,
                    Color.white, 0.28f, 0.05f,
                    baseMap: LoadTex($"{PropsTexDir}/DeskAndPC/CreamMatte_Albedo.png"),
                    matteDiffuse: true),
                ["Mat_WalnutSlats"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_WalnutSlats.mat", urpLit,
                    Color.white, 0.28f, 0.0f,
                    baseMap: LoadTex($"{PropsTexDir}/DeskAndPC/WalnutSlats_Albedo.png"),
                    normalMap: LoadTex($"{PropsTexDir}/DeskAndPC/WalnutSlats_Normal.png"),
                    bumpScale: 0.48f, matteDiffuse: true),
                ["Mat_DarkRubber"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_DarkRubber.mat", urpLit,
                    ArtPalette.WallTrimCharcoal, 0.16f, 0.0f, matteDiffuse: true),
                ["Mat_DarkInterior"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_DarkInterior.mat", urpLit,
                    ArtPalette.ElevatorDarkRecess, 0.28f, 0.25f),
                ["Mat_MonitorScreen"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_MonitorScreen.mat", urpLit,
                    ArtPalette.CameraBackdropDark, 0.88f, 0.08f, enableEmission: false),
                ["Mat_TemperedGlass"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_TemperedGlass.mat", urpLit,
                    ArtPalette.GlassAeroTint, 0.94f, 0.10f, transparent: true, enableEmission: false),
                ["Mat_CyanFanLED"] = CreateOrUpdateMat($"{MatDir}/Mat_Prop_CyanFanLED.mat", urpLit,
                    ArtPalette.PcCyanFanLed, 0.30f, 0.0f, enableEmission: true)
            };
            mats["Mat_CyanFanLED"].SetColor("_EmissionColor", ArtPalette.PcCyanFanLed * 2.5f);
            EditorUtility.SetDirty(mats["Mat_CyanFanLED"]);
            AssetDatabase.SaveAssets();

            // 3. Remap every OBJ's multi-material slots and save clean reusable Prefabs
            var p = new ReusablePropPrefabs
            {
                desk = BuildSinglePropPrefab("Prop_OfficeDesk_OakWhite", $"{PropsModelDir}/DeskAndPC/OfficeDesk_OakWhite.obj", mats,
                    addBoxCol: true, colCenter: new Vector3(0f, 0.375f, 0f), colSize: new Vector3(1.60f, 0.75f, 0.80f)),
                chair = BuildSinglePropPrefab("Prop_OfficeChair", $"{PropsModelDir}/OfficeChair/OfficeChair_StaticProp.obj", mats,
                    addBoxCol: true, colCenter: new Vector3(0f, 0.495f, 0f), colSize: new Vector3(0.62f, 0.99f, 0.58f)),
                monitor = BuildSinglePropPrefab("Prop_PC_Monitor", $"{PropsModelDir}/DeskAndPC/PC_Monitor_Cream.obj", mats,
                    addBoxCol: false, colCenter: Vector3.zero, colSize: Vector3.zero),
                keyboard = BuildSinglePropPrefab("Prop_PC_Keyboard", $"{PropsModelDir}/DeskAndPC/PC_Keyboard_Cream.obj", mats,
                    addBoxCol: false, colCenter: Vector3.zero, colSize: Vector3.zero),
                mouse = BuildSinglePropPrefab("Prop_PC_Mouse", $"{PropsModelDir}/DeskAndPC/PC_Mouse_Cream.obj", mats,
                    addBoxCol: false, colCenter: Vector3.zero, colSize: Vector3.zero),
                pcTower = BuildSinglePropPrefab("Prop_PC_Tower", $"{PropsModelDir}/DeskAndPC/PC_Tower_WalnutCream.obj", mats,
                    addBoxCol: false, colCenter: Vector3.zero, colSize: Vector3.zero),

                mannequin1 = BuildSinglePropPrefab("Prop_Mannequin_01_TripodArms", $"{PropsModelDir}/Mannequins/Mannequin_01_TripodArms.obj", mats,
                    addCapsuleCol: true, capHeight: 1.61f, capRadius: 0.24f),
                mannequin2 = BuildSinglePropPrefab("Prop_Mannequin_02_HeadArmsPedestal", $"{PropsModelDir}/Mannequins/Mannequin_02_HeadArmsPedestal.obj", mats,
                    addCapsuleCol: true, capHeight: 1.52f, capRadius: 0.24f, addWalnutNeckCap: true),
                mannequin3 = BuildSinglePropPrefab("Prop_Mannequin_03_ArmlessSquareBase", $"{PropsModelDir}/Mannequins/Mannequin_03_ArmlessSquareBase.obj", mats,
                    addCapsuleCol: true, capHeight: 1.61f, capRadius: 0.22f)
            };

            // 4. Build composite hero workstation prefab (Desk + Monitor + Keyboard + Mouse + Walnut PC Tower + Chair!)
            p.workstationFull = BuildWorkstationCompositePrefab(p);
            _props = p;
            AssetDatabase.SaveAssets();
        }

        private static void EnsurePropsLoaded()
        {
            if (_props.chair != null && _props.desk != null && _props.mannequin1 != null && _props.workstationFull != null)
                return;

            _props = new ReusablePropPrefabs
            {
                desk = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsPrefabDir}/Prop_OfficeDesk_OakWhite.prefab"),
                chair = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsPrefabDir}/Prop_OfficeChair.prefab"),
                monitor = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsPrefabDir}/Prop_PC_Monitor.prefab"),
                keyboard = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsPrefabDir}/Prop_PC_Keyboard.prefab"),
                mouse = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsPrefabDir}/Prop_PC_Mouse.prefab"),
                pcTower = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsPrefabDir}/Prop_PC_Tower.prefab"),
                workstationFull = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsPrefabDir}/Prop_Workstation_Full.prefab"),
                mannequin1 = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsPrefabDir}/Prop_Mannequin_01_TripodArms.prefab"),
                mannequin2 = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsPrefabDir}/Prop_Mannequin_02_HeadArmsPedestal.prefab"),
                mannequin3 = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsPrefabDir}/Prop_Mannequin_03_ArmlessSquareBase.prefab")
            };

            if (_props.chair == null || _props.desk == null || _props.mannequin1 == null || _props.workstationFull == null)
                BuildReusablePropPrefabs();
        }

        private static void ConfigurePropTextures()
        {
            string[] normalPaths =
            {
                $"{PropsTexDir}/Mannequins/LinenFabric_Normal.png",
                $"{PropsTexDir}/Mannequins/DarkWalnut_Normal.png",
                $"{PropsTexDir}/OfficeChair/OfficeFabric_Normal.png",
                $"{PropsTexDir}/DeskAndPC/LightOak_Normal.png",
                $"{PropsTexDir}/DeskAndPC/WalnutSlats_Normal.png"
            };
            string[] linearPaths =
            {
                $"{PropsTexDir}/Mannequins/DarkWalnut_MetallicSmoothness.png",
                $"{PropsTexDir}/OfficeChair/BlackPlastic_MetallicSmoothness.png"
            };
            string[] albedoPaths =
            {
                $"{PropsTexDir}/Mannequins/LinenFabric_Albedo.png",
                $"{PropsTexDir}/Mannequins/DarkWalnut_Albedo.png",
                $"{PropsTexDir}/OfficeChair/OfficeFabric_Albedo.png",
                $"{PropsTexDir}/OfficeChair/BlackPlastic_Albedo.png",
                $"{PropsTexDir}/DeskAndPC/LightOak_Albedo.png",
                $"{PropsTexDir}/DeskAndPC/WalnutSlats_Albedo.png",
                $"{PropsTexDir}/DeskAndPC/CreamMatte_Albedo.png",
                $"{PropsTexDir}/DeskAndPC/WhiteSteel_Albedo.png"
            };

            foreach (var p in normalPaths) ConfigureElevTexture(p, isNormal: true, isLinear: true);
            foreach (var p in linearPaths) ConfigureElevTexture(p, isNormal: false, isLinear: true);
            foreach (var p in albedoPaths) ConfigureElevTexture(p, isNormal: false, isLinear: false);
        }

        private static Texture2D LoadTex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        private static GameObject BuildSinglePropPrefab(
            string prefabName,
            string objPath,
            Dictionary<string, Material> mats,
            bool addBoxCol = false,
            Vector3 colCenter = default,
            Vector3 colSize = default,
            bool addCapsuleCol = false,
            float capHeight = 1.65f,
            float capRadius = 0.24f,
            bool addWalnutNeckCap = false)
        {
            // 1. Copy/import .mtl files & clear old remaps, then split multi-material slots cleanly!
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(objPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(objPath) as ModelImporter;
            if (importer != null)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                importer.isReadable = true;
                // Remap every matching external material name directly to our shared URP Lit PBR materials!
                foreach (var kv in mats)
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                }
                importer.SaveAndReimport();
            }

            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(objPath);
            if (modelAsset == null)
            {
                Debug.LogError($"[PropLibraryBuilder] Missing OBJ model at {objPath}");
                return null;
            }

            var root = new GameObject(prefabName);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            inst.name = "Model";
            inst.transform.SetParent(root.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;

            // Ensure exact URP material mapping on every Renderer (fallback guarantee if OBJ importer names vary)
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.TwoSided;
                var sm = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < sm.Length; i++)
                {
                    if (sm[i] != null && mats.TryGetValue(sm[i].name.Replace(" (Instance)", "").Trim(), out var targetMat))
                    {
                        if (sm[i] != targetMat) { sm[i] = targetMat; changed = true; }
                    }
                }
                if (changed) r.sharedMaterials = sm;
            }

            if (addWalnutNeckCap && mats.TryGetValue("Mat_DarkWalnutWood", out var walnutMat))
            {
                // Sleek flat dress-form neck plug sealing the headless torso cleanly!
                var neckCap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                neckCap.name = "NeckCap";
                neckCap.transform.SetParent(root.transform, false);
                neckCap.transform.localPosition = new Vector3(0f, 1.498f, 0f);
                neckCap.transform.localScale = new Vector3(0.095f, 0.012f, 0.095f);
                var ncr = neckCap.GetComponent<Renderer>();
                ncr.sharedMaterial = walnutMat;
                ncr.shadowCastingMode = ShadowCastingMode.TwoSided;
                Object.DestroyImmediate(neckCap.GetComponent<Collider>());
            }

            if (addBoxCol)
            {
                var bc = root.AddComponent<BoxCollider>();
                bc.center = colCenter;
                bc.size = colSize;
            }
            if (addCapsuleCol)
            {
                var cc = root.AddComponent<CapsuleCollider>();
                cc.center = new Vector3(0f, capHeight * 0.5f, 0f);
                cc.height = capHeight;
                cc.radius = capRadius;
            }

            string savePath = $"{PropsPrefabDir}/{prefabName}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildWorkstationCompositePrefab(ReusablePropPrefabs p)
        {
            var root = new GameObject("Prop_Workstation_Full");
            const float DeskTopY = 0.75f;

            // Front of desk/screen faces +Z (user sits on +Z side looking toward -Z monitor!)
            SpawnNested(p.desk, root.transform, Vector3.zero, Quaternion.identity, "Desk");
            SpawnNested(p.monitor, root.transform, new Vector3(-0.16f, DeskTopY, -0.14f), Quaternion.identity, "Monitor");
            SpawnNested(p.keyboard, root.transform, new Vector3(-0.16f, DeskTopY, 0.14f), Quaternion.identity, "Keyboard");
            SpawnNested(p.mouse, root.transform, new Vector3(0.14f, DeskTopY, 0.15f), Quaternion.identity, "Mouse");
            SpawnNested(p.pcTower, root.transform, new Vector3(0.54f, DeskTopY, -0.05f), Quaternion.identity, "PC_Tower");
            SpawnNested(p.chair, root.transform, new Vector3(-0.14f, 0f, 0.66f), Quaternion.Euler(0f, 180f, 0f), "Chair");

            string savePath = $"{PropsPrefabDir}/Prop_Workstation_Full.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject SpawnNested(GameObject prefab, Transform parent, Vector3 localPos, Quaternion localRot, string name)
        {
            if (prefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            return inst;
        }

        // =========================================================================
        // REUSABLE SPAWN HELPERS (Used by ALL floor builders — zero duplicate box code!)
        // =========================================================================
        private static GameObject SpawnReusableProp(GameObject prefab, string name, Transform parent, Vector3 localPos, Quaternion localRot, bool keepColliders = true, float scale = 1f)
        {
            if (prefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            if (Mathf.Abs(scale - 1f) > 0.001f)
                inst.transform.localScale = Vector3.one * scale;
            if (!keepColliders)
            {
                foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            }
            return inst;
        }

        private static GameObject SpawnWorkstation(string name, Transform parent, Vector3 localPos, float yaw, bool withChair = true, bool includeTower = true)
        {
            EnsurePropsLoaded();
            if (withChair && includeTower)
                return SpawnReusableProp(_props.workstationFull, name, parent, localPos, Quaternion.Euler(0f, yaw, 0f));

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            SpawnNested(_props.desk, root.transform, Vector3.zero, Quaternion.identity, "Desk");
            SpawnNested(_props.monitor, root.transform, new Vector3(-0.16f, 0.75f, -0.14f), Quaternion.identity, "Monitor");
            SpawnNested(_props.keyboard, root.transform, new Vector3(-0.16f, 0.75f, 0.14f), Quaternion.identity, "Keyboard");
            SpawnNested(_props.mouse, root.transform, new Vector3(0.14f, 0.75f, 0.15f), Quaternion.identity, "Mouse");
            if (includeTower) SpawnNested(_props.pcTower, root.transform, new Vector3(0.54f, 0.75f, -0.05f), Quaternion.identity, "PC_Tower");
            if (withChair) SpawnNested(_props.chair, root.transform, new Vector3(-0.14f, 0f, 0.66f), Quaternion.Euler(0f, 180f, 0f), "Chair");
            return root;
        }

        private static GameObject SpawnMannequin(string name, Transform parent, Vector3 localPos, float yaw, int variant = 0)
        {
            EnsurePropsLoaded();
            GameObject prefab = (variant % 3) switch
            {
                0 => _props.mannequin1,
                1 => _props.mannequin2,
                _ => _props.mannequin3
            };
            return SpawnReusableProp(prefab, name, parent, localPos, Quaternion.Euler(0f, yaw, 0f));
        }

        private static AudioClip LoadFlashlightClip()
        {
            string trimmed = "Assets/_Project/Audio/SFX/SFX_FlashlightClick.wav";
            string target = File.Exists(trimmed) ? trimmed : FlashAudioPath;
            if (!File.Exists(target)) return null;

            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
            var ai = AssetImporter.GetAtPath(target) as AudioImporter;
            if (ai != null)
            {
                var settings = ai.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                ai.defaultSampleSettings = settings;
                ai.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(target);
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights.Editor
{
    public static class WeepingAngelSetupBuilder
    {
        private const string FbxWeepingPath = "Assets/_Project/Models/Entities/WeepingAngel_Mannequin.fbx";
        private const string FbxLungePath = "Assets/_Project/Models/Entities/WeepingAngel_Mannequin_Lunge.fbx";
        private const string TexDir = "Assets/_Project/Textures/Entities";
        private const string MatDir = "Assets/_Project/Materials/Entities";
        private const string PrefabDir = "Assets/_Project/Prefabs/Entities";
        public const string WeepingAngelPrefabPath = PrefabDir + "/Entity_WeepingAngel.prefab";

        [MenuItem("All of the Lights/Entities/Build Weeping Angel Prefab & Wire Act 3")]
        public static void BuildAllAndWireAct3()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureFolder(MatDir);
            EnsureFolder(PrefabDir);

            // 1. Configure baked textures + MetallicSmoothness for BOTH Pose 1 (Weeping) and Pose 2 (Lunge)
            Material matPlasterWeeping = BuildPlasterMaterial("Tex_WeepingPlaster", MatDir + "/Mat_WeepingPlaster.mat");
            Material matPlasterLunge = BuildPlasterMaterial("Tex_WeepingPlaster_Lunge", MatDir + "/Mat_WeepingPlaster_Lunge.mat");

            // 2. Shared Gothic Metallic/Iron/Slate/Void URP Lit PBR Materials
            Material matBrass = CreateOrUpdateUrpLit(MatDir + "/Mat_WeepingBrassFrame.mat", new Color(0.46f, 0.36f, 0.19f, 1f), 0.88f, 0.66f, null, null, null, 1f, envReflections: true);
            Material matJoint = CreateOrUpdateUrpLit(MatDir + "/Mat_WeepingJointDark.mat", new Color(0.055f, 0.058f, 0.064f, 1f), 0.58f, 0.58f, null, null, null, 1f, envReflections: true);
            Material matFoot = CreateOrUpdateUrpLit(MatDir + "/Mat_WeepingFootDark.mat", new Color(0.13f, 0.14f, 0.145f, 1f), 0.22f, 0.46f, null, null, null, 1f, envReflections: true);
            Material matVoid = CreateOrUpdateUrpLit(MatDir + "/Mat_DarkEntityVoid.mat", new Color(0.010f, 0.010f, 0.014f, 1f), 0.0f, 0.04f, null, null, null, 1f, envReflections: false);
            Material matDust = GetOrCreateAshDustParticleMaterial();

            // 3. Configure FBX ModelImporters
            ConfigureFbxImporter(FbxWeepingPath, matPlasterWeeping, matBrass, matJoint, matFoot, matVoid);
            ConfigureFbxImporter(FbxLungePath, matPlasterLunge, matBrass, matJoint, matFoot, matVoid);

            var fbxWeeping = AssetDatabase.LoadAssetAtPath<GameObject>(FbxWeepingPath);
            var fbxLunge = AssetDatabase.LoadAssetAtPath<GameObject>(FbxLungePath);
            if (fbxWeeping == null)
            {
                Debug.LogError("[WeepingAngelSetupBuilder] Missing Weeping FBX at " + FbxWeepingPath);
                return;
            }

            // 4. Assemble Entity_WeepingAngel.prefab with 2-stage pose visuals + matte floor ash-dust FX!
            var root = new GameObject("Entity_WeepingAngel");

            GameObject visWeeping = InstantiateAndBindVisual(fbxWeeping, "Visual_Weeping", root.transform, matPlasterWeeping, matBrass, matJoint, matFoot, matVoid, out Bounds bWeep);
            GameObject visLunge = fbxLunge != null
                ? InstantiateAndBindVisual(fbxLunge, "Visual_Lunge", root.transform, matPlasterLunge, matBrass, matJoint, matFoot, matVoid, out _)
                : null;
            if (visLunge != null) visLunge.SetActive(false);

            // Subtle matte floor ash-dust puff emitter (Cue #3E — zero emission, zero shadows!)
            ParticleSystem dustPs = CreateFootDustParticleSystem(root.transform, matDust);

            var cap = root.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 0.81f, 0f);
            cap.radius = 0.30f;
            cap.height = 1.62f;

            var entity = root.AddComponent<WeepingAngelEntity>();
            entity.ConfigureVisuals(visWeeping, visLunge, dustPs);

            PrefabUtility.SaveAsPrefabAsset(root, WeepingAngelPrefabPath);
            Object.DestroyImmediate(root);

            // 5. Wire into Act 3 Floor Prefabs (Floor 11, 12, 13; Floor 10 stays normal mannequins!)
            WireFloor11Prefab();
            WireFloor12Prefab();
            WireFloor13Prefab();
            WireWeepingStepSfxInMainScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[WeepingAngelSetupBuilder] Built 2-stage Gothic {WeepingAngelPrefabPath} (height={bWeep.size.y:F3}m, lunge={(fbxLunge != null)}, dustFX=true) and wired Floors 11, 12, 13 + SFX_WeepingStep_383458!");
        }

        [MenuItem("All of the Lights/Entities/Wire Weeping Step SFX (383458)")]
        public static void WireWeepingStepSfxInMainScene()
        {
            const string stepPath = "Assets/_Project/Audio/SFX/SFX_WeepingStep_383458.mp3";
            const string crashPath = "Assets/_Project/Audio/SFX/SFX_DoorCrash_244421.mp3";
            const string snapPath = "Assets/_Project/Audio/SFX/SFX_WeepingNeckSnap_144159.mp3";
            const string scenePath = "Assets/_Project/Scenes/Greybox_CoreLoop.unity";

            AudioClip ImportDecompressed(string p)
            {
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
                var ai = AssetImporter.GetAtPath(p) as AudioImporter;
                if (ai != null)
                {
                    var settings = ai.defaultSampleSettings;
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    ai.defaultSampleSettings = settings;
                    ai.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
            }

            var stepClip = ImportDecompressed(stepPath);
            var crashClip = ImportDecompressed(crashPath);
            var snapClip = ImportDecompressed(snapPath);

            // Also patch Floor_13.prefab Abyss parapet Z-fighting cleanly!
            PatchFloor13ParapetZFighting();

            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            var glm = Object.FindFirstObjectByType<GameLoopManager>();
            if (glm != null)
            {
                var so = new SerializedObject(glm);
                if (stepClip != null) { var p = so.FindProperty("weepingStepClip"); if (p != null) p.objectReferenceValue = stepClip; }
                if (crashClip != null) { var p = so.FindProperty("doorCrashClip"); if (p != null) p.objectReferenceValue = crashClip; }
                if (snapClip != null) { var p = so.FindProperty("weepingNeckSnapClip"); if (p != null) p.objectReferenceValue = snapClip; }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(glm);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                Debug.Log($"[WeepingAngelSetupBuilder] Wired step={(stepClip != null ? stepClip.name : "null")}, crash={(crashClip != null ? crashClip.name : "null")}, snap={(snapClip != null ? snapClip.name : "null")} on {scenePath}!");
            }
        }

        private static void PatchFloor13ParapetZFighting()
        {
            const string f13Path = "Assets/_Project/Prefabs/Floors/Floor_13.prefab";
            var root = PrefabUtility.LoadPrefabContents(f13Path);
            if (root == null) return;
            try
            {
                var chamber = root.transform.Find("Environment/AbyssStairwellChamber");
                if (chamber != null)
                {
                    void SetBox(string n, Vector3 pos, Vector3 scale)
                    {
                        var t = chamber.Find(n);
                        if (t != null) { t.localPosition = pos; t.localScale = scale; }
                    }
                    SetBox("Abyss_SouthCheek",   new Vector3(-2.26f, 2.50f, -0.34f),  new Vector3(0.28f,  5.20f, 1.36f));
                    SetBox("Abyss_ParapetBody",  new Vector3(-2.26f, 0.48f,  1.015f), new Vector3(0.274f, 0.98f, 1.35f));
                    SetBox("Abyss_ParapetCap",   new Vector3(-2.26f, 1.01f,  1.015f), new Vector3(0.34f,  0.10f, 1.35f));
                    SetBox("Abyss_StairParapet", new Vector3(-2.22f, 1.65f,  4.02f),  new Vector3(0.26f,  3.50f, 4.66f));
                    PrefabUtility.SaveAsPrefabAsset(root, f13Path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Material BuildPlasterMaterial(string texPrefix, string matPath)
        {
            string basePath = $"{TexDir}/{texPrefix}_BaseColor.png";
            string roughPath = $"{TexDir}/{texPrefix}_Roughness.png";
            string normPath = $"{TexDir}/{texPrefix}_Normal.png";
            string metSmoothPath = $"{TexDir}/{texPrefix}_MetallicSmoothness.png";

            ConfigureTextureImport(basePath, isNormal: false, sRGB: true, readable: false);
            ConfigureTextureImport(roughPath, isNormal: false, sRGB: false, readable: true);
            ConfigureTextureImport(normPath, isNormal: true, sRGB: false, readable: false);
            BuildMetallicSmoothnessFromRoughness(roughPath, metSmoothPath);
            ConfigureTextureImport(metSmoothPath, isNormal: false, sRGB: false, readable: false);

            var texBase = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
            var texMetSmooth = AssetDatabase.LoadAssetAtPath<Texture2D>(metSmoothPath);
            var texNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);

            return CreateOrUpdateUrpLit(matPath, Color.white, 0f, 0.85f, texBase, texMetSmooth, texNorm, 1.0f, envReflections: true);
        }

        private static void ConfigureFbxImporter(string fbxPath, Material matPlaster, Material matBrass, Material matJoint, Material matFoot, Material matVoid)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_WeepingPlaster"), matPlaster);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_WeepingBrassFrame"), matBrass);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_WeepingJointDark"), matJoint);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_WeepingFootDark"), matFoot);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_DarkEntityVoid"), matVoid);
            importer.SaveAndReimport();
        }

        private static GameObject InstantiateAndBindVisual(
            GameObject fbxAsset, string name, Transform parent,
            Material matPlaster, Material matBrass, Material matJoint, Material matFoot, Material matVoid, out Bounds combinedBounds)
        {
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            visual.name = name;
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            var renderers = visual.GetComponentsInChildren<MeshRenderer>(true);
            combinedBounds = new Bounds(Vector3.zero, Vector3.zero);
            bool hasBounds = false;
            foreach (var mr in renderers)
            {
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                var mats = mr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string mn = mats[i].name;
                    if (mn.Contains("WeepingPlaster")) mats[i] = matPlaster;
                    else if (mn.Contains("WeepingBrass")) mats[i] = matBrass;
                    else if (mn.Contains("WeepingJoint")) mats[i] = matJoint;
                    else if (mn.Contains("WeepingFoot")) mats[i] = matFoot;
                    else if (mn.Contains("DarkEntityVoid")) mats[i] = matVoid;
                }
                mr.sharedMaterials = mats;
                if (!hasBounds) { combinedBounds = mr.bounds; hasBounds = true; }
                else combinedBounds.Encapsulate(mr.bounds);
            }

            if (hasBounds && Mathf.Abs(combinedBounds.min.y) > 0.005f)
                visual.transform.localPosition = new Vector3(0f, -combinedBounds.min.y, 0f);

            return visual;
        }

        private static ParticleSystem CreateFootDustParticleSystem(Transform parent, Material dustMat)
        {
            var go = new GameObject("FootDust_FX");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.68f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            main.startColor = new Color(0.48f, 0.47f, 0.45f, 0.24f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.04f; // Faint drifting ash swirl
            main.maxParticles = 32;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f; // Emitted strictly via Emit() bursts on glide & freeze-stop!

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.22f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.55f, 0.54f, 0.51f), 0f), new GradientColorKey(new Color(0.35f, 0.34f, 0.33f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.28f, 0.18f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 1.45f)));

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = dustMat;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            return ps;
        }

        private static Material GetOrCreateAshDustParticleMaterial()
        {
            string texPath = TexDir + "/Tex_WeepingAshDust_Soft.png";
            string matPath = MatDir + "/Mat_WeepingAshDust.mat";

            // Generate a silky Gaussian radial ash-dust cloud PNG (zero visible quad corners!)
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color[S * S];
            float inv = 2f / (S - 1);
            for (int y = 0; y < S; y++)
            {
                float ny = y * inv - 1f;
                for (int x = 0; x < S; x++)
                {
                    float nx = x * inv - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.SmoothStep(0.95f, 0.35f, r);
                    float gauss = Mathf.Exp(-r * r * 4.2f);
                    float a = Mathf.Clamp01(gauss * edge);
                    px[y * S + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            string fullOut = Path.Combine(Application.dataPath.Substring(0, Application.dataPath.Length - 6), texPath);
            File.WriteAllBytes(fullOut, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);

            var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
            var dustTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Particles/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            mat.SetTexture("_BaseMap", dustTex);
            mat.SetColor("_BaseColor", new Color(0.50f, 0.49f, 0.46f, 0.65f));
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha blend (never additive glow!)
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_EMISSION");
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void WireFloor11Prefab()
        {
            const string path = "Assets/_Project/Prefabs/Floors/Floor_11.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;
            try
            {
                RemoveExistingWeepingAngels(root.transform);
                Transform entitiesRoot = GetOrCreateChild(root.transform, "Entities");

                var wa = SpawnWeepingAngel(entitiesRoot, "F11_WeepingAngel_Intro", new Vector3(-9.8f, 0f, -7.4f), 0f);
                if (wa != null)
                    wa.ConfigureIntroGlide(new Vector3(-9.8f, 0f, -7.4f), new Vector3(-9.8f, 0f, -4.0f), 0.92f);

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireFloor12Prefab()
        {
            const string path = "Assets/_Project/Prefabs/Floors/Floor_12.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;
            try
            {
                RemoveExistingWeepingAngels(root.transform);
                Transform entitiesRoot = GetOrCreateChild(root.transform, "Entities");

                SpawnWeepingAngel(entitiesRoot, "F12_WeepingAngel_OuterEast", new Vector3(12.5f, 0f, -2.0f), 0f);
                SpawnWeepingAngel(entitiesRoot, "F12_WeepingAngel_MidNorth", new Vector3(2.0f, 0f, 7.0f), -90f);

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireFloor13Prefab()
        {
            const string path = "Assets/_Project/Prefabs/Floors/Floor_13.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;
            try
            {
                RemoveExistingWeepingAngels(root.transform);
                Transform entitiesRoot = GetOrCreateChild(root.transform, "Entities");

                SpawnWeepingAngel(entitiesRoot, "F13_WeepingAngel_SouthHall", new Vector3(7.5f, 0f, -2.5f), -90f);

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static WeepingAngelEntity SpawnWeepingAngel(Transform parent, string name, Vector3 localPos, float yawDeg)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WeepingAngelPrefabPath);
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            return go.GetComponent<WeepingAngelEntity>();
        }

        private static void RemoveExistingWeepingAngels(Transform root)
        {
            var existing = root.GetComponentsInChildren<WeepingAngelEntity>(true);
            for (int i = existing.Length - 1; i >= 0; i--)
                if (existing[i] != null) Object.DestroyImmediate(existing[i].gameObject);
        }

        private static Transform GetOrCreateChild(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void ConfigureTextureImport(string assetPath, bool isNormal, bool sRGB, bool readable)
        {
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            ti.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = sRGB;
            ti.isReadable = readable;
            ti.maxTextureSize = 1024;
            ti.SaveAndReimport();
        }

        private static void BuildMetallicSmoothnessFromRoughness(string roughPath, string outPath)
        {
            var roughTex = AssetDatabase.LoadAssetAtPath<Texture2D>(roughPath);
            if (roughTex == null) return;

            int w = roughTex.width;
            int h = roughTex.height;
            Color32[] src = roughTex.GetPixels32();
            Color32[] dst = new Color32[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                byte smooth = (byte)(255 - src[i].r);
                dst[i] = new Color32(0, 0, 0, smooth);
            }

            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            outTex.SetPixels32(dst);
            outTex.Apply();
            byte[] png = outTex.EncodeToPNG();
            Object.DestroyImmediate(outTex);

            string fullOut = Path.Combine(Application.dataPath.Substring(0, Application.dataPath.Length - 6), outPath);
            File.WriteAllBytes(fullOut, png);
            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);
        }

        private static Material CreateOrUpdateUrpLit(
            string matPath, Color baseColor, float metallic, float smoothness,
            Texture2D baseMap, Texture2D metSmoothMap, Texture2D normalMap, float bumpScale, bool envReflections)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
            mat.SetFloat("_EnvironmentReflections", envReflections ? 1f : 0f);
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);

            if (baseMap != null) mat.SetTexture("_BaseMap", baseMap);
            if (metSmoothMap != null)
            {
                mat.SetTexture("_MetallicGlossMap", metSmoothMap);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else
            {
                mat.SetTexture("_MetallicGlossMap", null);
                mat.DisableKeyword("_METALLICSPECGLOSSMAP");
            }

            if (normalMap != null)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string assetFolder)
        {
            string[] parts = assetFolder.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}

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
    /// Builds Act 6 · F3 (Limbus Farewell & Purified Light Elevator Floor) + wires the Blender-exported
    /// Cleansing Left-Hand Shield animations into AC_FPS_GuardArms.controller and Limbus Farewell Idle:
    ///   - Imports Anim_FPS_CleansingShield_Raise.fbx & Anim_FPS_CleansingShield_Lower.fbx (Generic) and adds
    ///     CleansingShield_Raise / CleansingShield_Lower states to AC_FPS_GuardArms.controller.
    ///   - Imports Anim_Limbus_FarewellIdle.fbx (Humanoid) and creates AC_Limbus_Farewell.controller.
    ///   - Generates Tex_Act6_Display_Light_Purified.png (dark slate screen + glowing emerald-cyan "LUX")
    ///     and Mat_Act6_LightLift_Display_Purified.mat.
    ///   - Builds Floor_Act6_Farewell.prefab: limitless pure-white ceramic expanse, purified open LUX Light Lift
    ///     (zero Z-fighting, zero light leaks, warm-white zero-leak cabin spot), Limbus standing poised beside it,
    ///     pure-white studio ReflectionProbe + 1 Directional Sun, and Act6FarewellController.
    ///   - Registers FloorDef_31_Act6_Farewell.asset into GameLoopManager.floorSequence.
    ///
    /// Menu: All of the Lights -> Build Act 6 Farewell Floor & Cleansing Animations
    /// </summary>
    public static class Act6FarewellBuilder
    {
        private const string TexDir   = "Assets/_Project/Textures/Act6_7";
        private const string MatDir   = "Assets/_Project/Materials/Act6_7";
        private const string FloorDir = "Assets/_Project/Prefabs/Floors";
        private const string CfgDir   = "Assets/_Project/ScriptableObjects";
        private const string DefDir   = "Assets/_Project/ScriptableObjects/Floors";
        private const string ScenePath = "Assets/_Project/Scenes/Greybox_CoreLoop.unity";

        private const string FpsAcPath    = "Assets/_Project/Animations/Player/AC_FPS_GuardArms.controller";
        private const string FpsRaiseFbx  = "Assets/_Project/Models/Player/Anim_FPS_CleansingShield_Raise.fbx";
        private const string FpsLowerFbx  = "Assets/_Project/Models/Player/Anim_FPS_CleansingShield_Lower.fbx";
        private const string LimbusFbx    = "Assets/Characters/SuitMannequin/Animations/Anim_Limbus_FarewellIdle.fbx";
        private const string LimbusAcPath = "Assets/Characters/SuitMannequin/Animations/AC_Limbus_Farewell.controller";

        [MenuItem("All of the Lights/Build Act 6 Farewell Floor & Cleansing Animations")]
        public static void BuildMenu()
        {
            string msg = BuildAll();
            Debug.Log($"[Act6FarewellBuilder] {msg}");
        }

        public static string BuildAll()
        {
            // 1. Clean out unused FPS CleansingShield states & assets (no left-hand animation)
            RemoveFpsCleansingShieldAnimations();

            // 2. Build Humanoid AnimatorController for Limbus Farewell Idle
            var limbusAc = BuildLimbusFarewellController();

            // 3. Build Purified LUX Display texture & material
            var purifiedDisplayMat = BuildPurifiedLuxDisplayMaterial();
            var purifiedLanternMat = BuildPurifiedLanternMaterial();

            // 4. Build Floor_Act6_Farewell.prefab + FloorConfigSO + FloorDefinitionSO
            var def = BuildFarewellFloor(limbusAc, purifiedDisplayMat, purifiedLanternMat);

            // 5. Register into GameLoopManager.floorSequence (non-destructive)
            WireIntoSequence(def);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            return $"Built Act 6 Farewell Floor ({def.floorDisplayCode} · {def.floorTitle}) + cleaned unused left-hand shield states!";
        }

        // =====================================================================
        // 1. CLEAN UNUSED FPS LEFT-HAND SHIELD STATES FROM AC_FPS_GuardArms
        // =====================================================================
        private static void RemoveFpsCleansingShieldAnimations()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(FpsAcPath);
            if (ac != null)
            {
                var sm = ac.layers[0].stateMachine;
                bool changed = false;
                for (int i = sm.states.Length - 1; i >= 0; i--)
                {
                    var st = sm.states[i].state;
                    if (st != null && (st.name == "CleansingShield_Raise" || st.name == "CleansingShield_Lower"))
                    {
                        sm.RemoveState(st);
                        changed = true;
                    }
                }
                if (changed)
                {
                    EditorUtility.SetDirty(ac);
                    AssetDatabase.SaveAssets();
                }
            }

            string[] unusedAssets =
            {
                FpsRaiseFbx,
                FpsLowerFbx,
                "Assets/_Project/Animations/Player/FPS_CleansingShield_Raise.anim",
                "Assets/_Project/Animations/Player/FPS_CleansingShield_Lower.anim",
            };
            foreach (string p in unusedAssets)
            {
                if (AssetDatabase.LoadMainAssetAtPath(p) != null)
                    AssetDatabase.DeleteAsset(p);
            }
        }

        // =====================================================================
        // 2. IMPORT LIMBUS FAREWELL IDLE (HUMANOID)
        // =====================================================================
        private static RuntimeAnimatorController BuildLimbusFarewellController()
        {
            if (!File.Exists(Path.GetFullPath(LimbusFbx)))
            {
                Debug.LogWarning($"[Act6FarewellBuilder] Missing Limbus animation FBX: {LimbusFbx}");
                return null;
            }

            AssetDatabase.ImportAsset(LimbusFbx, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(LimbusFbx) as ModelImporter;
            if (importer != null)
            {
                Avatar limbusAvatar = null;
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath("Assets/Characters/SuitMannequin/Models/Limbus_Trio.fbx"))
                    if (obj is Avatar av) { limbusAvatar = av; break; }

                importer.importAnimation = true;
                importer.animationType = ModelImporterAnimationType.Human;
                if (limbusAvatar != null)
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    importer.sourceAvatar = limbusAvatar;
                }
                else
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                }
                importer.clipAnimations = new ModelImporterClipAnimation[0];
                importer.SaveAndReimport();

                var clips = importer.defaultClipAnimations;
                if (clips != null && clips.Length > 0)
                {
                    clips[0].name = "Limbus_FarewellIdle";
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
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(LimbusFbx))
                if (obj is AnimationClip c && !c.name.StartsWith("__preview__")) { clip = c; break; }

            if (clip == null) return null;

            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(LimbusAcPath);
            if (existing != null) AssetDatabase.DeleteAsset(LimbusAcPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(LimbusAcPath);
            var sm = controller.layers[0].stateMachine;
            var st = sm.AddState("FarewellIdle");
            st.motion = clip;
            sm.defaultState = st;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        // =====================================================================
        // 3. PURIFIED LUX DISPLAY & READY LANTERN MATERIALS
        // =====================================================================
        private static Material BuildPurifiedLuxDisplayMaterial()
        {
            string texPath = $"{TexDir}/Tex_Act6_Display_Light_Purified.png";
            var tex = new Texture2D(512, 192, TextureFormat.RGBA32, false);
            U.FillRect(tex, 0, 0, 512, 192, new Color(0.08f, 0.11f, 0.13f, 1f));
            U.DrawPixelText(tex, "LUX", 164, 54, 12, new Color(0.14f, 0.96f, 0.72f, 1f));
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(texPath), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
            var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Trilinear;
                ti.SaveAndReimport();
            }

            string matPath = $"{MatDir}/Mat_Act6_LightLift_Display_Purified.mat";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, matPath); }
            else m.shader = lit;

            var loadedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", loadedTex);
            m.SetFloat("_Smoothness", 0.35f);
            m.SetFloat("_Metallic", 0.0f);
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", loadedTex);
            m.SetColor("_EmissionColor", new Color(0.85f, 1.0f, 0.95f) * 2.2f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material BuildPurifiedLanternMaterial()
        {
            string matPath = $"{MatDir}/Mat_Act6_LightLift_Lantern_Purified.mat";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, matPath); }
            else m.shader = lit;

            m.SetColor("_BaseColor", new Color(0.75f, 1.0f, 0.92f));
            m.SetFloat("_Smoothness", 0.6f);
            m.SetFloat("_Metallic", 0.0f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.32f, 1.0f, 0.78f) * 2.8f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // =====================================================================
        // 4. BUILD LIMITLESS PURE-WHITE FAREWELL FLOOR + PURIFIED LUX LIFT + LIMBUS
        // =====================================================================
        private static FloorDefinitionSO BuildFarewellFloor(
            RuntimeAnimatorController limbusAc, Material purifiedDisplayMat, Material purifiedLanternMat)
        {
            var matPorcelain = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Act6_AnodizedPorcelain.mat");
            var matCeramic   = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Act6_SeamlessCeramic.mat");
            var matPlatinum  = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Light_SatinPlatinum.mat");
            var matChrome    = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Light_PolishedChrome.mat");
            var matMirror    = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Act6_LightLiftMirror.mat");
            var matCeilEmit  = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Act6_LightLiftCeilEmit.mat");

            var root = new GameObject("Floor_Act6_Farewell");
            var fir = root.AddComponent<FloorInstanceRoot>();

            var tierProfile = root.AddComponent<FloorGraphicsTierProfile>();
            var soTier = new SerializedObject(tierProfile);
            var pBoost = soTier.FindProperty("highTierSmoothnessBoost");
            if (pBoost != null) pBoost.floatValue = 1.10f;
            var pOvrAmb = soTier.FindProperty("overrideAmbientOnHighTiers");
            if (pOvrAmb != null) pOvrAmb.boolValue = false;
            soTier.ApplyModifiedPropertiesWithoutUndo();

            var geo    = U.MakeChild(root.transform, "Geometry");
            var liftP  = U.MakeChild(root.transform, "Purified_LightLift");
            var actorP = U.MakeChild(root.transform, "Limbus_Farewell");
            var lights = U.MakeChild(root.transform, "Lights");

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.localPosition = new Vector3(0f, 0.05f, 0f);
            spawn.localRotation = Quaternion.identity;

            // 1) Limitless Pure-White Anodized Porcelain Expanse (260m x 260m — blends seamlessly into PureWhite fog!)
            U.CreateBox("FloorSlab_FarewellExpanse", geo, new Vector3(0f, -0.10f, 0f), new Vector3(260f, 0.20f, 260f), matPorcelain, true, true);

            // Soft invisible perimeter guard colliders at +-55m so player can wander far without falling off
            AddGuardCollider(geo, "Guard_N", new Vector3(0f, 3f,  55f), new Vector3(114f, 6f, 1f));
            AddGuardCollider(geo, "Guard_S", new Vector3(0f, 3f, -55f), new Vector3(114f, 6f, 1f));
            AddGuardCollider(geo, "Guard_E", new Vector3( 55f, 3f, 0f), new Vector3(1f, 6f, 114f));
            AddGuardCollider(geo, "Guard_W", new Vector3(-55f, 3f, 0f), new Vector3(1f, 6f, 114f));

            // 2) Purified Open Light Lift (LUX) at (0.62, 0, 5.40), Yaw +90 facing -Z straight at player!
            var lift = BuildPurifiedLightLift(
                liftP, "Act6_Farewell_LightLift_LUX", new Vector3(0.62f, 0f, 5.40f), 90f,
                outerShellMat: matCeramic,
                facadeMat:     matPlatinum,
                accentTrimMat: matChrome,
                wallPanelMat:  matCeramic,
                recessMat:     matPlatinum,
                floorMat:      matCeramic,
                doorLeafMat:   matCeramic,
                mirrorMat:     matMirror,
                ceilEmitMat:   matCeilEmit,
                lanternMat:    purifiedLanternMat,
                displayMat:    purifiedDisplayMat);

            // 3) Limbus standing composedly beside the left pillar of the Light Lift at (-1.28, 0, 2.35), facing player (yaw 158)!
            GameObject limbusGo = null;
            var limbusPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/SuitMannequin/Prefabs/Limbus_Trio.prefab");
            if (limbusPf != null)
            {
                limbusGo = (GameObject)PrefabUtility.InstantiatePrefab(limbusPf, actorP);
                limbusGo.name = "Act6_Farewell_Limbus";
                limbusGo.transform.localPosition = new Vector3(-1.28f, 0f, 2.35f);
                limbusGo.transform.localRotation = Quaternion.Euler(0f, 158f, 0f);
                var anim = limbusGo.GetComponentInChildren<Animator>(true);
                if (anim != null && limbusAc != null)
                {
                    anim.runtimeAnimatorController = limbusAc;
                    anim.applyRootMotion = false;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }
            }

            // 4) Lighting & Studio Cubemap ReflectionProbe (Patches #1, #8, #9)
            U.AddAct5DirectionalSun(lights, "Act6_Farewell_Sun", Quaternion.Euler(46f, 148f, 0f), new Color(1.0f, 0.996f, 0.990f), 1.95f, 0.45f);

            var whiteCubemap = AssetDatabase.LoadAssetAtPath<Cubemap>($"{TexDir}/Cubemap_Act6_PureWhiteStudio.asset");
            if (whiteCubemap != null)
            {
                var rpGo = new GameObject("Act6_Farewell_ReflectionProbe");
                rpGo.transform.SetParent(root.transform, false);
                rpGo.transform.localPosition = new Vector3(0f, 12f, 0f);
                var probe = rpGo.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Custom;
                probe.customBakedTexture = whiteCubemap;
                probe.boxProjection = true;
                probe.size = new Vector3(140f, 36f, 140f);
                probe.intensity = 0.95f;
            }

            U.AddFloorAmbienceAudio(root.transform, "Act6_FarewellTone", "Assets/_Project/Audio/SFX/SFX_Act5_FluorescentHum_119838.mp3", 0.05f);

            // 5) Wire Act6FarewellController
            var ctrl = root.AddComponent<Act6FarewellController>();
            var dingClip  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_ElevatorDing.wav");
            var slideClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_ElevatorDoorSlide_843022.mp3");
            ctrl.Configure(
                lift.doorLeft, lift.doorRight, lift.doorLeftCol, lift.doorRightCol, lift.cabinLight,
                limbusGo, dingClip, slideClip, dingClip);

            fir.SetReferences(new List<LightSwitch>(), new List<DoorController>(), new List<FogVent>(), new List<ExitSignController>(), new List<Light>(), spawn);

            string prefabPath = $"{FloorDir}/Floor_Act6_Farewell.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            // FloorConfigSO
            string cfgPath = $"{CfgDir}/FloorConfig_Act6_Farewell.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<FloorConfigSO>(cfgPath) ?? ScriptableObject.CreateInstance<FloorConfigSO>();
            cfg.presetName = "Act6_Farewell (Limbus Goodbye & Purified Light Lift)";
            cfg.description = "Limitless pure-white sanctuary after the Cleansing Beam where Limbus bids farewell beside the unlocked LUX Light Elevator.";
            cfg.walkSpeed = 3.8f; cfg.sprintSpeed = 6.2f; cfg.crouchSpeed = 2.0f;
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
            string defPath = $"{DefDir}/FloorDef_31_Act6_Farewell.asset";
            var def = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(defPath) ?? ScriptableObject.CreateInstance<FloorDefinitionSO>();
            def.floorId = "act6_farewell";
            def.floorDisplayCode = "LUX";
            def.floorTitle = "Act 6 · Farewell & Light Elevator";
            def.description = "Limitless white sanctuary after cleansing: say goodbye to Limbus and step into the purified LUX Light Elevator.";
            def.isSafeLobby = true;
            def.enableFog = false;
            def.preserveDaylightOnEscape = true;
            def.useFloorFogMode = false;
            def.outdoorFogMood = OutdoorFogMood.PureWhite;
            def.clearPlayerAreaOutdoorFog = true;
            def.outdoorFogStartDistance = 26f;
            def.outdoorFogEndDistance = 122f;
            def.useIndoorDistanceFog = false;
            def.postFilterPreset = FloorPostFilterPreset.InfiniteWhiteAtrium;
            def.hidePersistentElevator = true;
            def.useRelocatingElevator = false;
            def.elevatorHasEntryAnchor = false;
            def.floorConfig = cfg;
            def.layoutPrefab = prefab;
            def.panelButtonLabel = "LUX";
            def.hiddenUntilUnlocked = true;
            def.overrideSpawnPoint = true;
            def.spawnWorldPosition = new Vector3(0f, 0.05f, 0f);
            def.spawnYaw = 0f;
            def.watcherMode = WatcherMode.None;
            if (!AssetDatabase.Contains(def)) AssetDatabase.CreateAsset(def, defPath);
            EditorUtility.SetDirty(def);

            return def;
        }

        private struct LiftHandles
        {
            public Transform doorLeft;
            public Transform doorRight;
            public Collider doorLeftCol;
            public Collider doorRightCol;
            public Light cabinLight;
        }

        private static LiftHandles BuildPurifiedLightLift(
            Transform parent, string name, Vector3 worldPos, float worldYaw,
            Material outerShellMat, Material facadeMat, Material accentTrimMat,
            Material wallPanelMat, Material recessMat, Material floorMat,
            Material doorLeafMat, Material mirrorMat, Material ceilEmitMat,
            Material lanternMat, Material displayMat)
        {
            var handles = new LiftHandles();
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = worldPos;
            root.localRotation = Quaternion.Euler(0f, worldYaw, 0f);

            var arch = new GameObject("CabinArchitecture").transform;
            arch.SetParent(root, false);

            // Outer Monolith Shell (Zero-Z-fight non-overlapping dimensions matching Act6TestLabBuilder)
            U.CreateBox($"{name}_ShellPillarL", arch, new Vector3( 1.40f, 1.85f, -1.44f), new Vector3(0.24f,  3.70f, 0.72f), outerShellMat, true, true);
            U.CreateBox($"{name}_ShellPillarR", arch, new Vector3( 1.40f, 1.85f,  1.44f), new Vector3(0.24f,  3.70f, 0.72f), outerShellMat, true, true);
            U.CreateBox($"{name}_ShellHeader",  arch, new Vector3( 1.40f, 3.05f,  0.00f), new Vector3(0.236f, 1.30f, 2.16f), outerShellMat, true, true);
            U.CreateBox($"{name}_ShellBack",    arch, new Vector3(-1.64f, 1.85f,  0.00f), new Vector3(0.24f,  3.70f, 3.60f), outerShellMat, true, true);
            U.CreateBox($"{name}_ShellSideL",   arch, new Vector3(-0.12f, 1.85f, -1.68f), new Vector3(2.80f,  3.70f, 0.24f), outerShellMat, true, true);
            U.CreateBox($"{name}_ShellSideR",   arch, new Vector3(-0.12f, 1.85f,  1.68f), new Vector3(2.80f,  3.70f, 0.24f), outerShellMat, true, true);
            U.CreateBox($"{name}_ShellTop",     arch, new Vector3(-0.12f, 3.76f,  0.00f), new Vector3(3.36f,  0.16f, 3.68f), outerShellMat, true, true);

            // Structural Cabin (+6mm floor separation above expanse -> ZERO Z-fighting!)
            U.CreateBox("CabinFloor",     arch, new Vector3(-0.12f, 0.006f,  0f),    new Vector3(2.96f, 0.012f, 3.12f), floorMat,  true, true);
            U.CreateBox("CabinCeiling",   arch, new Vector3(-0.12f, 3.16f,   0f),    new Vector3(2.96f, 0.20f,  3.12f), recessMat, true, true);
            U.CreateBox("CabinBackWall",  arch, new Vector3(-1.50f, 1.56f,   0f),    new Vector3(0.16f, 3.12f,  3.12f), recessMat, true, true);
            U.CreateBox("CabinSouthWall", arch, new Vector3(-0.05f, 1.56f,  -1.53f), new Vector3(2.92f, 3.12f,  0.14f), recessMat, true, true);
            U.CreateBox("CabinNorthWall", arch, new Vector3(-0.05f, 1.56f,   1.53f), new Vector3(2.92f, 3.12f,  0.14f), recessMat, true, true);

            // Perimeter Floor Trim Inlay & Grooved Threshold Sill
            U.CreateBox("FloorInlay_W", arch, new Vector3(-1.26f, 0.016f,  0f),     new Vector3(0.032f, 0.006f, 2.52f), accentTrimMat, false, false);
            U.CreateBox("FloorInlay_E", arch, new Vector3( 1.10f, 0.016f,  0f),     new Vector3(0.032f, 0.006f, 2.52f), accentTrimMat, false, false);
            U.CreateBox("FloorInlay_S", arch, new Vector3(-0.08f, 0.016f, -1.245f), new Vector3(2.33f,  0.006f, 0.032f), accentTrimMat, false, false);
            U.CreateBox("FloorInlay_N", arch, new Vector3(-0.08f, 0.016f,  1.245f), new Vector3(2.33f,  0.006f, 0.032f), accentTrimMat, false, false);
            U.CreateBox("CabinThresholdPlate", arch, new Vector3(1.42f, 0.012f, 0f), new Vector3(0.32f, 0.014f, 2.04f), facadeMat, false, true);

            // Interior Wall Panels, Mirror & Handrails
            float[] backZs = { -0.95f, 0f, 0.95f };
            for (int i = 0; i < 3; i++)
                U.CreateBox($"BackPanel_{i + 1}", arch, new Vector3(-1.40f, 1.41f, backZs[i]), new Vector3(0.045f, 2.46f, 0.91f), wallPanelMat, false, true);
            U.CreateBox("BackKick",     arch, new Vector3(-1.39f, 0.08f, 0f), new Vector3(0.06f,  0.16f,  2.84f), recessMat,     false, true);
            U.CreateBox("BackTrimLow",  arch, new Vector3(-1.38f, 0.17f, 0f), new Vector3(0.065f, 0.022f, 2.84f), accentTrimMat, false, true);
            U.CreateBox("BackTrimHigh", arch, new Vector3(-1.38f, 2.65f, 0f), new Vector3(0.065f, 0.024f, 2.84f), accentTrimMat, false, true);
            U.CreateBox("BackFrieze",   arch, new Vector3(-1.39f, 2.86f, 0f), new Vector3(0.07f,  0.40f,  2.84f), recessMat,     false, true);

            U.CreateBox("RearMirror_Backing", arch, new Vector3(-1.372f, 1.78f,  0f),     new Vector3(0.016f, 1.42f, 0.88f), recessMat,     false, false);
            U.CreateBox("RearMirror_Glass",   arch, new Vector3(-1.358f, 1.78f,  0f),     new Vector3(0.012f, 1.38f, 0.84f), mirrorMat,     false, false);
            U.CreateBox("RearMirror_TrimL",   arch, new Vector3(-1.356f, 1.78f, -0.435f), new Vector3(0.024f, 1.44f, 0.03f), accentTrimMat, false, false);
            U.CreateBox("RearMirror_TrimR",   arch, new Vector3(-1.356f, 1.78f,  0.435f), new Vector3(0.024f, 1.44f, 0.03f), accentTrimMat, false, false);
            U.CreateBox("RearMirror_TrimT",   arch, new Vector3(-1.356f, 2.49f,  0f),     new Vector3(0.024f, 0.03f, 0.90f), accentTrimMat, false, false);
            U.CreateBox("RearMirror_TrimB",   arch, new Vector3(-1.356f, 1.07f,  0f),     new Vector3(0.024f, 0.03f, 0.90f), accentTrimMat, false, false);

            float[] sideXs = { -0.92f, -0.05f, 0.82f };
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "South" : "North";
                for (int i = 0; i < 3; i++)
                    U.CreateBox($"{tag}Panel_{i + 1}", arch, new Vector3(sideXs[i], 1.41f, side * 1.45f), new Vector3(0.84f, 2.46f, 0.045f), wallPanelMat, false, true);
                U.CreateBox($"{tag}Kick",     arch, new Vector3(-0.05f, 0.08f, side * 1.445f), new Vector3(2.68f, 0.16f,  0.06f), recessMat,     false, true);
                U.CreateBox($"{tag}TrimLow",  arch, new Vector3(-0.05f, 0.17f, side * 1.435f), new Vector3(2.68f, 0.022f, 0.065f), accentTrimMat, false, true);
                U.CreateBox($"{tag}TrimHigh", arch, new Vector3(-0.05f, 2.65f, side * 1.435f), new Vector3(2.68f, 0.024f, 0.065f), accentTrimMat, false, true);
                U.CreateBox($"{tag}Frieze",   arch, new Vector3(-0.05f, 2.86f, side * 1.440f), new Vector3(2.68f, 0.40f,  0.07f), recessMat,     false, true);
                U.CreateBox($"{tag}Handrail", arch, new Vector3(-0.08f, 0.94f, side * 1.35f),  new Vector3(2.28f, 0.036f, 0.036f), accentTrimMat, false, true);
            }
            U.CreateBox("BackHandrail", arch, new Vector3(-1.30f, 0.94f, 0f), new Vector3(0.036f, 0.036f, 2.48f), accentTrimMat, false, true);

            // Coffered 2x2 Backlit Ceiling
            U.CreateBox("CeilSoffit_W",  arch, new Vector3(-1.26f, 3.035f,  0f),    new Vector3(0.46f, 0.07f,  2.96f), recessMat, false, true);
            U.CreateBox("CeilSoffit_E",  arch, new Vector3( 1.16f, 3.035f,  0f),    new Vector3(0.46f, 0.07f,  2.96f), recessMat, false, true);
            U.CreateBox("CeilSoffit_S",  arch, new Vector3(-0.05f, 3.035f, -1.26f), new Vector3(2.00f, 0.07f,  0.46f), recessMat, false, true);
            U.CreateBox("CeilSoffit_N",  arch, new Vector3(-0.05f, 3.035f,  1.26f), new Vector3(2.00f, 0.07f,  0.46f), recessMat, false, true);
            U.CreateBox("CeilMullion_X", arch, new Vector3(-0.05f, 3.028f,  0f),    new Vector3(2.02f, 0.055f, 0.09f), facadeMat, false, true);
            U.CreateBox("CeilMullion_Z", arch, new Vector3(-0.05f, 3.028f,  0f),    new Vector3(0.09f, 0.055f, 2.02f), facadeMat, false, true);
            float[] cxOff = { -0.54f, 0.44f };
            float[] czOff = { -0.54f, 0.54f };
            for (int ix = 0; ix < 2; ix++)
                for (int iz = 0; iz < 2; iz++)
                    U.CreateBox($"CeilDiffuser_{ix}_{iz}", arch, new Vector3(cxOff[ix], 3.048f, czOff[iz]), new Vector3(0.86f, 0.03f, 0.90f), ceilEmitMat, false, false);

            // Front Portal Facade, Return Jambs & Wide-Open Sliding Doors
            U.CreateBox("Facade_L",      arch, new Vector3(1.50f, 1.22f, -1.06f), new Vector3(0.31f,  2.44f,  0.14f), facadeMat,     false, true);
            U.CreateBox("Facade_R",      arch, new Vector3(1.50f, 1.22f,  1.06f), new Vector3(0.31f,  2.44f,  0.14f), facadeMat,     false, true);
            U.CreateBox("Facade_Top",    arch, new Vector3(1.50f, 2.475f, 0.00f), new Vector3(0.316f, 0.164f, 2.26f), facadeMat,     false, true);
            U.CreateBox("FacadeTrim_L",  arch, new Vector3(1.66f, 1.20f, -1.11f), new Vector3(0.018f, 2.40f,  0.032f), accentTrimMat, false, true);
            U.CreateBox("FacadeTrim_R",  arch, new Vector3(1.66f, 1.20f,  1.11f), new Vector3(0.018f, 2.40f,  0.032f), accentTrimMat, false, true);
            U.CreateBox("FacadeTrim_T",  arch, new Vector3(1.66f, 2.42f,  0.00f), new Vector3(0.018f, 0.032f, 2.25f), accentTrimMat, false, true);
            U.CreateBox("InteriorJamb_L",      arch, new Vector3(1.25f, 1.53f, -1.27f), new Vector3(0.14f, 3.06f, 0.48f), wallPanelMat, true, true);
            U.CreateBox("InteriorJamb_R",      arch, new Vector3(1.25f, 1.53f,  1.27f), new Vector3(0.14f, 3.06f, 0.48f), wallPanelMat, true, true);
            U.CreateBox("InteriorHeaderTrack", arch, new Vector3(1.30f, 2.74f,  0.00f), new Vector3(0.22f, 0.66f, 2.12f), recessMat,    false, true);

            for (int side = -1; side <= 1; side += 2)
            {
                string dName = side < 0 ? "Door_Left" : "Door_Right";
                var dRoot = new GameObject(dName).transform;
                dRoot.SetParent(root, false);
                dRoot.localPosition = new Vector3(1.42f, 1.20f, side * 1.26f);
                var leaf = U.CreateBox($"{dName}_Leaf", dRoot, Vector3.zero, new Vector3(0.075f, 2.38f, 0.99f), doorLeafMat, true, true);
                var leafCol = leaf.GetComponent<Collider>();
                if (leafCol != null) leafCol.enabled = false;
                U.CreateBox($"{dName}_KickBand",  dRoot, new Vector3(0.040f, -1.06f, 0f), new Vector3(0.010f, 0.20f, 0.97f), recessMat, false, false);
                U.CreateBox($"{dName}_TrimLine",  dRoot, new Vector3(0.042f, -0.94f, 0f), new Vector3(0.012f, 0.022f, 0.97f), accentTrimMat, false, false);

                if (side < 0) { handles.doorLeft = dRoot; handles.doorLeftCol = leafCol; }
                else          { handles.doorRight = dRoot; handles.doorRightCol = leafCol; }
            }

            // Purified Emerald-White Hall Lantern, Overhead LUX Digital Indicator & Ready Call Button
            U.CreateBox("HallLantern_Frame", arch, new Vector3(1.655f, 2.55f, 0f), new Vector3(0.026f, 0.09f,  0.50f), recessMat,  false, true);
            U.CreateBox("HallLantern_Lens",  arch, new Vector3(1.668f, 2.55f, 0f), new Vector3(0.028f, 0.055f, 0.44f), lanternMat, false, false);

            U.CreateBox("Indicator_BoxFrame", arch, new Vector3(1.62f, 2.86f, 0f), new Vector3(0.11f, 0.38f, 0.96f), facadeMat,     false, true);
            U.CreateBox("Indicator_TrimRim",  arch, new Vector3(1.66f, 2.86f, 0f), new Vector3(0.04f, 0.34f, 0.92f), accentTrimMat, false, true);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Indicator_Readout";
            q.transform.SetParent(arch, false);
            q.transform.localPosition = new Vector3(1.685f, 2.86f, 0f);
            q.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            q.transform.localScale = new Vector3(0.86f, 0.30f, 1f);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            var qr = q.GetComponent<Renderer>();
            qr.sharedMaterial = displayMat;
            qr.shadowCastingMode = ShadowCastingMode.Off;

            // Exterior Call Button on player's LEFT jamb (local -Z -> world -X when rotated +90 deg, right beside Limbus!)
            U.CreateBox("CallStation_Plate",  arch, new Vector3(1.53f, 1.22f, -1.30f), new Vector3(0.03f, 0.22f, 0.14f), facadeMat,  false, true);
            U.CreateBox("CallStation_Ring",   arch, new Vector3(1.55f, 1.22f, -1.30f), new Vector3(0.02f, 0.06f, 0.06f), lanternMat, false, false);
            U.CreateBox("CallStation_Button", arch, new Vector3(1.56f, 1.22f, -1.30f), new Vector3(0.02f, 0.04f, 0.04f), recessMat,  false, false);

            // Zero-leak downward Cabin Spot (unscaled parent, shadows Soft, usePipelineSettings=false per Patch #1!)
            var lGo = new GameObject($"{name}_CabinLight");
            lGo.transform.SetParent(root, false);
            lGo.transform.localPosition = new Vector3(0f, 2.94f, 0f);
            lGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var spot = lGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                spot, new Color(1.0f, 0.99f, 0.95f), 11.5f, 6.8f,
                LightingStandards.CabinSpotAngle, LightingStandards.CabinInnerSpotAngle,
                LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
            handles.cabinLight = spot;

            return handles;
        }

        private static void AddGuardCollider(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        private static void WireIntoSequence(FloorDefinitionSO def)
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
                if (d != null && d.floorId == def.floorId) { existingIdx = i; break; }
            }
            if (existingIdx >= 0) seq.GetArrayElementAtIndex(existingIdx).objectReferenceValue = def;
            else
            {
                seq.arraySize++;
                seq.GetArrayElementAtIndex(seq.arraySize - 1).objectReferenceValue = def;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}

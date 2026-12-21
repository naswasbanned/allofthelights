using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    public static class PlayerViewmodelInstaller
    {
        private const string ArmsFbxPath = "Assets/_Project/Models/Player/FPS_GuardArms_Flashlight.fbx";
        private const string FlashPropFbxPath = "Assets/_Project/Models/Player/Prop_Flashlight.fbx";
        private const string FlashPropPrefabPath = "Assets/_Project/Prefabs/Props/Prop_Flashlight.prefab";
        private const string ControllerPath = "Assets/_Project/Animations/Player/AC_FPS_GuardArms.controller";
        private const string ScenePath = "Assets/_Project/Scenes/Greybox_CoreLoop.unity";
        private const int ViewmodelLayer = 8;

        [MenuItem("All of the Lights/Setup FPS Guard Arms & Flashlight")]
        public static string InstallAll()
        {
            EnsureViewmodelLayer();
            ConfigureArmsClipLooping();
            var controller = BuildAnimatorController();
            SaveReusableFlashlightPrefab();
            string sceneMsg = WirePlayerInScene(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"OK: controller={ControllerPath} prefab={FlashPropPrefabPath} | {sceneMsg}";
        }

        private static void EnsureViewmodelLayer()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layersProp = tagManager.FindProperty("layers");
            if (layersProp != null && ViewmodelLayer < layersProp.arraySize)
            {
                var elem = layersProp.GetArrayElementAtIndex(ViewmodelLayer);
                if (string.IsNullOrEmpty(elem.stringValue))
                {
                    elem.stringValue = "Viewmodel";
                    tagManager.ApplyModifiedProperties();
                }
            }
        }

        private static string MatchClipKey(string rawName)
        {
            if (rawName.Contains("FPS_DoorBash_Break")) return "FPS_DoorBash_Break";
            if (rawName.Contains("FPS_DoorBash_Fail")) return "FPS_DoorBash_Fail";
            if (rawName.Contains("FPS_DoorSlam")) return "FPS_DoorSlam";
            if (rawName.Contains("FPS_FlashClick")) return "FPS_FlashClick";
            if (rawName.Contains("FPS_Interact")) return "FPS_Interact";
            if (rawName.Contains("FPS_Idle")) return "FPS_Idle";
            return rawName;
        }

        private static void ConfigureArmsClipLooping()
        {
            var importer = AssetImporter.GetAtPath(ArmsFbxPath) as ModelImporter;
            if (importer == null) return;

            // Always reset from fresh defaultClipAnimations so updated FBX takes are never masked by stale metadata!
            var defaults = importer.defaultClipAnimations;
            if (defaults == null || defaults.Length == 0)
            {
                Debug.LogError($"[PlayerViewmodelInstaller] No defaultClipAnimations found in {ArmsFbxPath}!");
                return;
            }

            var updated = new ModelImporterClipAnimation[defaults.Length];
            for (int i = 0; i < defaults.Length; i++)
            {
                var c = defaults[i];
                string key = MatchClipKey(c.name);
                c.name = key;
                c.loopTime = (key == "FPS_Idle");
                c.loopPose = (key == "FPS_Idle");
                updated[i] = c;
            }
            importer.clipAnimations = updated;
            importer.SaveAndReimport();
        }

        private static AnimatorController BuildAnimatorController()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ControllerPath));
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null)
                AssetDatabase.DeleteAsset(ControllerPath);

            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ac.AddParameter("FlashClick", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("DoorBashFail", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("DoorBashBreak", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("DoorSlam", AnimatorControllerParameterType.Trigger);

            AnimationClip idle = null, click = null, interact = null, bashFail = null, bashBreak = null, doorSlam = null;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(ArmsFbxPath))
            {
                if (a is AnimationClip c && !c.name.StartsWith("__preview__"))
                {
                    string key = MatchClipKey(c.name);
                    if (key == "FPS_Idle") idle = c;
                    else if (key == "FPS_FlashClick") click = c;
                    else if (key == "FPS_Interact") interact = c;
                    else if (key == "FPS_DoorBash_Fail") bashFail = c;
                    else if (key == "FPS_DoorBash_Break") bashBreak = c;
                    else if (key == "FPS_DoorSlam") doorSlam = c;
                }
            }

            Debug.Log($"[PlayerViewmodelInstaller] Clips found: Idle={(idle != null ? idle.length.ToString("F2") : "NULL")}s, " +
                      $"Click={(click != null ? click.length.ToString("F2") : "NULL")}s, " +
                      $"Interact={(interact != null ? interact.length.ToString("F2") : "NULL")}s, " +
                      $"BashFail={(bashFail != null ? bashFail.length.ToString("F2") : "NULL")}s, " +
                      $"BashBreak={(bashBreak != null ? bashBreak.length.ToString("F2") : "NULL")}s, " +
                      $"DoorSlam={(doorSlam != null ? doorSlam.length.ToString("F2") : "NULL")}s");

            var sm = ac.layers[0].stateMachine;
            var stIdle = sm.AddState("Idle");
            stIdle.motion = idle;
            sm.defaultState = stIdle;

            var stClick = sm.AddState("FlashClick");
            stClick.motion = click;
            stClick.speed = 1.0f;

            var stInteract = sm.AddState("Interact");
            stInteract.motion = interact;
            stInteract.speed = 1.0f;

            var stBashFail = sm.AddState("DoorBash_Fail");
            stBashFail.motion = bashFail;
            stBashFail.speed = 1.0f;

            var stBashBreak = sm.AddState("DoorBash_Break");
            stBashBreak.motion = bashBreak;
            stBashBreak.speed = 1.0f;

            var stDoorSlam = sm.AddState("DoorSlam");
            stDoorSlam.motion = doorSlam;
            stDoorSlam.speed = 1.0f;

            void WireOneShot(AnimatorState st, string triggerName, float backExitTime = 0.94f, float backDur = 0.08f)
            {
                var to = stIdle.AddTransition(st);
                to.hasExitTime = false;
                to.duration = 0.04f;
                to.AddCondition(AnimatorConditionMode.If, 0f, triggerName);

                var back = st.AddTransition(stIdle);
                back.hasExitTime = true;
                back.exitTime = backExitTime;
                back.duration = backDur;
            }

            WireOneShot(stClick, "FlashClick");
            WireOneShot(stInteract, "Interact");
            WireOneShot(stBashFail, "DoorBashFail");
            WireOneShot(stBashBreak, "DoorBashBreak");
            WireOneShot(stDoorSlam, "DoorSlam");

            EditorUtility.SetDirty(ac);
            return ac;
        }

        private static void SaveReusableFlashlightPrefab()
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FlashPropFbxPath);
            if (fbx == null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(FlashPropPrefabPath));
            var inst = Object.Instantiate(fbx);
            inst.name = "Prop_Flashlight";
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = ShadowCastingMode.TwoSided;
            PrefabUtility.SaveAsPrefabAsset(inst, FlashPropPrefabPath);
            Object.DestroyImmediate(inst);
        }

        private static string WirePlayerInScene(RuntimeAnimatorController controller)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Greybox_CoreLoop")
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var player = Object.FindFirstObjectByType<PlayerController>();
            if (player == null) return "ERR: PlayerController not found in scene";

            var mainCam = player.GetComponentInChildren<Camera>(true);
            if (mainCam == null) return "ERR: Main Camera not found under Player";

            // Remove old ViewmodelRig / ViewmodelCamera if reinstalling cleanly
            var oldRig = mainCam.transform.Find("ViewmodelRig");
            if (oldRig != null) Object.DestroyImmediate(oldRig.gameObject);
            var oldVmCam = mainCam.transform.Find("ViewmodelCamera");
            if (oldVmCam != null) Object.DestroyImmediate(oldVmCam.gameObject);

            // Configure Base Camera to exclude Viewmodel layer so arms render strictly in Overlay Camera (zero wall clip!)
            mainCam.cullingMask &= ~(1 << ViewmodelLayer);
            var baseData = mainCam.GetUniversalAdditionalCameraData();
            baseData.renderType = CameraRenderType.Base;
            baseData.cameraStack.Clear();

            // Create URP Overlay Viewmodel Camera (shares exact lights + clears depth only!)
            var vmCamGo = new GameObject("ViewmodelCamera");
            vmCamGo.transform.SetParent(mainCam.transform, false);
            var vmCam = vmCamGo.AddComponent<Camera>();
            vmCam.cullingMask = 1 << ViewmodelLayer;
            vmCam.nearClipPlane = 0.03f;
            vmCam.farClipPlane = 4.0f;
            vmCam.fieldOfView = 50f;
            vmCam.depth = mainCam.depth + 1;
            var vmData = vmCam.GetUniversalAdditionalCameraData();
            vmData.renderType = CameraRenderType.Overlay;
            vmData.renderPostProcessing = false;
            baseData.cameraStack.Add(vmCam);

            // Create ViewmodelRig + instantiate FPS_GuardArms_Flashlight
            var rigGo = new GameObject("ViewmodelRig");
            rigGo.transform.SetParent(mainCam.transform, false);

            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ArmsFbxPath);
            if (fbx == null) return "ERR: Arms FBX not found";

            var armsGo = Object.Instantiate(fbx, rigGo.transform, false);
            armsGo.name = "FPS_GuardArms_Flashlight";
            armsGo.transform.localPosition = Vector3.zero;
            armsGo.transform.localRotation = Quaternion.identity;
            armsGo.transform.localScale = Vector3.one;

            // Put entire arms hierarchy on Viewmodel layer & disable shadows on viewmodel meshes
            foreach (var t in armsGo.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = ViewmodelLayer;

            Renderer flashRend = null;
            int lensMatIdx = 3;
            foreach (var r in armsGo.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
                if (r.name == "FPS_Flashlight")
                {
                    flashRend = r;
                    var mats = r.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                        if (mats[m] != null && mats[m].name.Contains("FlashLens")) lensMatIdx = m;
                }
            }

            // Configure Animator
            var anim = armsGo.GetComponent<Animator>();
            if (anim == null) anim = armsGo.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.updateMode = AnimatorUpdateMode.Normal;

            // Configure PlayerViewmodelController on rigGo
            var vmCtrl = rigGo.AddComponent<PlayerViewmodelController>();
            vmCtrl.Configure(armsGo, anim, flashRend, lensMatIdx, mainCam, vmCam, player);

            // Wire FlashlightController & PlayerInteractor to the viewmodel
            var fc = player.GetComponentInChildren<FlashlightController>(true);
            if (fc != null)
            {
                var soFc = new SerializedObject(fc);
                soFc.FindProperty("viewmodel").objectReferenceValue = vmCtrl;
                soFc.ApplyModifiedPropertiesWithoutUndo();
            }
            var pi = player.GetComponent<PlayerInteractor>();
            if (pi != null)
            {
                var soPi = new SerializedObject(pi);
                soPi.FindProperty("viewmodel").objectReferenceValue = vmCtrl;
                soPi.ApplyModifiedPropertiesWithoutUndo();
            }

            // Slightly raise AbyssCutsceneTrigger kickBreakDuration so full wind-up -> smash breathes clearly!
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            return $"wired arms={armsGo.name} flashRend={(flashRend != null)} lensIdx={lensMatIdx} stack={baseData.cameraStack.Count}";
        }
    }
}

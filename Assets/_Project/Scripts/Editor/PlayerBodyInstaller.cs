using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights.EditorTools
{
    /// <summary>Puts the guard's body on the player (own legs, torso, shadow) and shirt sleeves on the first-person arms.</summary>
    public static class PlayerBodyInstaller
    {
        private const string Dir = "Assets/_Project/Models/Player/GuardFullBody";
        private const string BodyFbx = Dir + "/Guard_PlayerBody.fbx";
        private const string SleevesFbx = Dir + "/FPS_GuardSleeves.fbx";
        private const string ScenePath = "Assets/_Project/Scenes/Greybox_CoreLoop.unity";
        private const int ViewmodelLayer = 8;
        private const float PlayerFov = 62f;
        private const float BodyScale = 0.93f;

        [MenuItem("All of the Lights/Setup Player Full Body")]
        public static void Menu() { Debug.Log("[PlayerBody] " + Install(true)); }

        [MenuItem("All of the Lights/Remove Player Full Body")]
        public static void MenuRemove() { var p = Object.FindFirstObjectByType<PlayerController>(); if (p == null) return; Clear(p); EditorSceneManager.MarkSceneDirty(p.gameObject.scene); }

        public static string Imports()
        {
            foreach (string path in new[] { BodyFbx, SleevesFbx })
            {
                AssetDatabase.ImportAsset(path);
                var i = (ModelImporter)AssetImporter.GetAtPath(path);
                i.animationType = ModelImporterAnimationType.Generic; i.avatarSetup = ModelImporterAvatarSetup.NoAvatar; i.importAnimation = false;
                i.importCameras = i.importLights = false; i.importBlendShapes = false; i.bakeAxisConversion = false; i.optimizeGameObjects = false;
                i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk;
                i.isReadable = false;
                i.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                foreach (string m in new[] { "Guard_M_Atlas", "Guard_M_Skin_Arms" })
                    i.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m), AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Materials/" + m + ".mat"));
                i.SaveAndReimport();
            }
            return "imported";
        }

        private static void Clear(PlayerController p)
        {
            foreach (var c in p.GetComponentsInChildren<PlayerBodyController>(true)) Object.DestroyImmediate(c.gameObject);
            foreach (var r in p.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name == "FPS_GuardSleeves").ToArray()) Object.DestroyImmediate(r.gameObject);
        }

        public static string Install(bool save)
        {
            if (Application.isPlaying) return "ERR: stop Play Mode first";
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath) { if (scene.isDirty) return "ERR: unsaved scene open"; scene = EditorSceneManager.OpenScene(ScenePath); }
            var player = Object.FindFirstObjectByType<PlayerController>();
            if (player == null) return "ERR: no PlayerController";
            Clear(player);
            var vm = player.GetComponentInChildren<PlayerViewmodelController>(true);

            // ---- body
            var root = new GameObject("PlayerBody") { layer = 2 };
            root.transform.SetParent(player.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BodyFbx));
            model.name = "PlayerBody_Model"; model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
            // the guard is 1.87 m tall, the player's eyes are at 1.62 m, those of a person of about 1.74 m: same proportions, right size
            model.transform.localScale = Vector3.one * BodyScale;
            foreach (var a in model.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a); // unused Animator, the pose is driven by script
            // the freshly imported skeleton stands in T-pose: remember how the left arm is oriented there
            Transform Bone(string n) => model.GetComponentsInChildren<Transform>(true).First(x => x.name == n);
            Quaternion Rest(string n) => Quaternion.Inverse(model.transform.rotation) * Bone(n).rotation;
            Quaternion armRest = Rest("UpperArm.L"), foreRest = Rest("LowerArm.L"), handRest = Rest("Hand.L");
            Vector3 Axis(string a, string b) => model.transform.InverseTransformDirection(Bone(b).position - Bone(a).position).normalized;
            Vector3 armAxis = Axis("UpperArm.L", "LowerArm.L"), foreAxis = Axis("LowerArm.L", "Hand.L"), handAxis = Axis("Hand.L", "Middle1.L");
            Vector3 tHand = model.transform.InverseTransformPoint(Bone("Hand.R").position);
            Quaternion armRestR = Rest("UpperArm.R"), foreRestR = Rest("LowerArm.R"), handRestR = Rest("Hand.R");
            Vector3 armAxisR = Axis("UpperArm.R", "LowerArm.R"), foreAxisR = Axis("LowerArm.R", "Hand.R"), handAxisR = Axis("Hand.R", "Middle1.R");
            CopyIdlePose(model);
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            Transform hips = model.GetComponentsInChildren<Transform>(true).First(t => t.name == "Hips");
            var ctrl = root.AddComponent<PlayerBodyController>();
            ctrl.armRest = armRest; ctrl.foreRest = foreRest; ctrl.handRest = handRest; ctrl.armAxis = armAxis; ctrl.foreAxis = foreAxis; ctrl.handAxis = handAxis;
            ctrl.armRestR = armRestR; ctrl.foreRestR = foreRestR; ctrl.handRestR = handRestR; ctrl.armAxisR = armAxisR; ctrl.foreAxisR = foreAxisR; ctrl.handAxisR = handAxisR;
            ctrl.player = player; ctrl.viewmodel = vm; ctrl.body = model.transform; ctrl.flashlight = player.GetComponentInChildren<FlashlightController>(true);
            ctrl.viewmodelCamera = player.GetComponentsInChildren<Camera>(true).FirstOrDefault(c => c.name == "ViewmodelCamera");
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool shadow = r.name == "PlayerBody_Shadow";
                r.shadowCastingMode = shadow ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.Off;
                r.receiveShadows = !shadow; r.updateWhenOffscreen = false; r.skinnedMotionVectors = false; r.quality = SkinQuality.Bone4;
                r.rootBone = hips; r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f);
                if (r.name == "PlayerBody_Torso") ctrl.torso = r; else if (r.name == "PlayerBody_ArmL" || r.name == "PlayerBody_RightArm") r.gameObject.SetActive(false); // the first-person arms are the only arms
                else if (shadow) ctrl.shadow = r;
            }
            // 72 degrees vertical is about 104 across on a 16:9 screen, which stretches the body; 62 is about 94
            var mainCam = player.GetComponentsInChildren<Camera>(true).First(c => c.CompareTag("MainCamera"));
            mainCam.fieldOfView = PlayerFov;
            // ---- sleeves
            string s = Sleeves(vm);
            EditorSceneManager.MarkSceneDirty(scene);
            if (save) EditorSceneManager.SaveScene(scene);
            return "body torso=" + (ctrl.torso != null)   + " shadow=" + (ctrl.shadow != null) + " vmCam=" + (ctrl.viewmodelCamera != null) + " handR=" + tHand.ToString("F3") + " | " + s;
        }

        // The body model shares its skeleton with the full guard, so his idle pose fits bone for bone.
        private static void CopyIdlePose(GameObject model)
        {
            var temp = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "/Guard_FullBody.fbx"));
            AssetDatabase.LoadAllAssetsAtPath(Dir + "/Guard_Animations.fbx").OfType<AnimationClip>().First(c => c.name == "Guard_Idle").SampleAnimation(temp, 0f);
            var pose = temp.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            Transform hips = model.GetComponentsInChildren<Transform>(true).First(t => t.name == "Hips");
            foreach (var t in hips.GetComponentsInChildren<Transform>(true))
                if (pose.TryGetValue(t.name, out Transform p)) { t.localRotation = p.localRotation; if (t != hips) t.localPosition = p.localPosition; }
            hips.position = model.transform.TransformPoint(temp.transform.InverseTransformPoint(pose["Hips"].position));
            hips.rotation = model.transform.rotation * (Quaternion.Inverse(temp.transform.rotation) * pose["Hips"].rotation);
            Object.DestroyImmediate(temp);
        }

        private static string Sleeves(PlayerViewmodelController vm)
        {
            if (vm == null) return "no viewmodel";
            var arms = vm.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "FPS_Arms");
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(SleevesFbx).GetComponentInChildren<SkinnedMeshRenderer>(true);
            var bones = vm.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var mapped = src.bones.Select(b => bones[b.name]).ToArray();
            // the sleeves were built on the same skeleton, so the binding must match the arms exactly
            var armIndex = Enumerable.Range(0, arms.bones.Length).ToDictionary(i => arms.bones[i].name, i => i);
            Matrix4x4[] ab = arms.sharedMesh.bindposes, sb = src.sharedMesh.bindposes;
            int k = Enumerable.Range(0, src.bones.Length).First(i => src.bones[i].name == "frArms_skinMale_RightForeArm");
            float worst = 0f;
            for (int i = 0; i < sb.Length; i++)
                if (armIndex.TryGetValue(src.bones[i].name, out int j))
                {
                    Matrix4x4 rel = (ab[j].inverse * sb[i]) * (ab[armIndex[src.bones[k].name]].inverse * sb[k]).inverse;
                    for (int e = 0; e < 16; e++) worst = Mathf.Max(worst, Mathf.Abs(rel[e] - Matrix4x4.identity[e]));
                }
            if (worst > 0.02f) return "ERR: sleeve skeleton differs from the arms (" + worst + ")";
            Mesh mesh = src.sharedMesh;
            var go = new GameObject("FPS_GuardSleeves") { layer = ViewmodelLayer };
            go.transform.SetParent(arms.transform.parent, false); go.transform.localPosition = arms.transform.localPosition; go.transform.localRotation = arms.transform.localRotation; go.transform.localScale = arms.transform.localScale;
            var r = go.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh; r.bones = mapped; r.rootBone = arms.rootBone; r.updateWhenOffscreen = true; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true;
            // the first-person arms are lit much closer to the lamps than the world: white cloth needs a darker tint there
            string matPath = Dir + "/Materials/Guard_M_Atlas_FPS.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Materials/Guard_M_Atlas.mat")); mat.SetColor("_BaseColor", new Color(0.60f, 0.60f, 0.61f)); AssetDatabase.CreateAsset(mat, matPath); }
            r.sharedMaterials = src.sharedMaterials.Select(_ => mat).ToArray();
            return "sleeves bones=" + mapped.Length + " bindDiff=" + worst.ToString("F4") + " mats=" + string.Join(",", r.sharedMaterials.Select(m => m.name));
        }
    }
}

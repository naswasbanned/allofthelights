using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Reusable Poolrooms & Bathhouse prop prefab builder (AGENTS.md Patch #5 compliant).
    /// Outputs prefabs directly to Assets/_Project/Prefabs/Props/:
    ///   - Prop_PoolLocker_Row.prefab (3-bay steel locker bank with recessed handles & louvers)
    ///   - Prop_LockerBench.prefab    (slatted oak changing bench on steel T-frames)
    ///   - Prop_PoolPump_Unit.prefab  (industrial cylindrical pump drum, motor & gauge manifold)
    ///   - Prop_PoolLadder_CC0.prefab (plaggy CC0 PoolLadder.obj + Metal011 brushed steel + flush collars)
    /// </summary>
    public static class PoolroomsPropsBuilder
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/Props";
        private const string MatDir = "Assets/_Project/Materials/Act5/Props";

        [MenuItem("All of the Lights/Rebuild Poolrooms Reusable Prop Prefabs")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(MatDir);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var matLockerBody = MakeMat($"{MatDir}/Mat_Prop_LockerCream.mat", lit, new Color(0.76f, 0.78f, 0.73f), 0.34f, 0.18f);
            var matLockerTrim = MakeMat($"{MatDir}/Mat_Prop_LockerSage.mat", lit, new Color(0.45f, 0.52f, 0.49f), 0.38f, 0.25f);
            var matSteelDark  = MakeMat($"{MatDir}/Mat_Prop_PoolDarkSteel.mat", lit, new Color(0.24f, 0.28f, 0.30f), 0.60f, 0.78f);
            var matPumpTeal   = MakeMat($"{MatDir}/Mat_Prop_PumpTeal.mat", lit, new Color(0.16f, 0.42f, 0.40f), 0.46f, 0.45f);
            var matBrass      = MakeMat($"{MatDir}/Mat_Prop_GaugeBrass.mat", lit, new Color(0.76f, 0.62f, 0.32f), 0.72f, 0.85f);
            var matGaugeFace  = MakeMat($"{MatDir}/Mat_Prop_GaugeFace.mat", lit, ArtPalette.PoolTileIvory, 0.15f, 0.0f);
            var matOak = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_Prop_LightOak.mat")
                      ?? MakeMat($"{MatDir}/Mat_Prop_BenchOak.mat", lit, new Color(0.68f, 0.56f, 0.40f), 0.28f, 0.0f);
            var matLadderSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Act5/Mat_Pool_LadderSteel.mat")
                              ?? MakeMat($"{MatDir}/Mat_Prop_LadderFallback.mat", lit, ArtPalette.PoolLadderSteel, 0.84f, 0.92f);

            BuildLockerRow(matLockerBody, matLockerTrim, matSteelDark);
            BuildLockerBench(matOak, matSteelDark);
            BuildPumpUnit(matPumpTeal, matSteelDark, matBrass, matGaugeFace);
            BuildLadderPrefab(matLadderSteel);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PoolroomsPropsBuilder] Rebuilt 4 reusable Poolrooms prop prefabs.");
        }

        private static void BuildLockerRow(Material body, Material trim, Material steel)
        {
            var root = new GameObject("Prop_PoolLocker_Row");
            // 3 bays wide: 3 × 0.42m = 1.26m wide, 0.50m deep, 1.92m tall
            AddPart("KickBase", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(1.26f, 0.12f, 0.48f), steel, false);
            AddPart("MainCarcass", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.98f, -0.01f), new Vector3(1.26f, 1.72f, 0.48f), body, false);
            // Sloped anti-dust top cap
            var cap = AddPart("DustCap", root.transform, PrimitiveType.Cube, new Vector3(0f, 1.88f, -0.01f), new Vector3(1.28f, 0.06f, 0.50f), trim, false);
            cap.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float bx = (i - 1) * 0.415f;
                AddPart($"Door_{i}", root.transform, PrimitiveType.Cube, new Vector3(bx, 0.98f, 0.24f), new Vector3(0.39f, 1.64f, 0.024f), body, false);
                AddPart($"HandlePlate_{i}", root.transform, PrimitiveType.Cube, new Vector3(bx + 0.13f, 0.96f, 0.26f), new Vector3(0.045f, 0.16f, 0.02f), steel, false);
                for (int lv = 0; lv < 3; lv++)
                {
                    AddPart($"LouverT_{i}_{lv}", root.transform, PrimitiveType.Cube, new Vector3(bx, 1.62f - lv * 0.055f, 0.258f), new Vector3(0.24f, 0.020f, 0.012f), trim, false);
                    AddPart($"LouverB_{i}_{lv}", root.transform, PrimitiveType.Cube, new Vector3(bx, 0.38f - lv * 0.055f, 0.258f), new Vector3(0.24f, 0.020f, 0.012f), trim, false);
                }
            }
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.96f, 0f);
            bc.size = new Vector3(1.28f, 1.92f, 0.52f);
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Prop_PoolLocker_Row.prefab");
            Object.DestroyImmediate(root);
        }

        private static void BuildLockerBench(Material oak, Material steel)
        {
            var root = new GameObject("Prop_LockerBench");
            // 1.80m long × 0.42m deep × 0.46m high
            foreach (float lx in new[] { -0.72f, 0.72f })
            {
                AddPart($"LegV_{lx:F2}", root.transform, PrimitiveType.Cube, new Vector3(lx, 0.20f, 0f), new Vector3(0.05f, 0.40f, 0.36f), steel, false);
                AddPart($"Foot_{lx:F2}", root.transform, PrimitiveType.Cube, new Vector3(lx, 0.02f, 0f), new Vector3(0.09f, 0.04f, 0.40f), steel, false);
            }
            AddPart("CrossBar", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(1.44f, 0.04f, 0.06f), steel, false);
            for (int s = 0; s < 3; s++)
            {
                float sz = (s - 1) * 0.135f;
                AddPart($"Slat_{s}", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.435f, sz), new Vector3(1.80f, 0.045f, 0.115f), oak, false);
            }
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.23f, 0f);
            bc.size = new Vector3(1.80f, 0.46f, 0.42f);
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Prop_LockerBench.prefab");
            Object.DestroyImmediate(root);
        }

        private static void BuildPumpUnit(Material teal, Material steel, Material brass, Material face)
        {
            var root = new GameObject("Prop_PoolPump_Unit");
            // Skid base + large cylindrical sand filter tank + electric pump motor + gauge + header pipes
            AddPart("SkidBase", root.transform, PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(1.80f, 0.12f, 1.10f), steel, false);
            AddPart("FilterTank", root.transform, PrimitiveType.Cylinder, new Vector3(-0.36f, 0.92f, 0f), new Vector3(0.84f, 0.80f, 0.84f), teal, false);
            AddPart("TankDome", root.transform, PrimitiveType.Sphere, new Vector3(-0.36f, 1.72f, 0f), new Vector3(0.84f, 0.34f, 0.84f), teal, false);
            var motor = AddPart("MotorDrum", root.transform, PrimitiveType.Cylinder, new Vector3(0.46f, 0.44f, 0.0f), new Vector3(0.44f, 0.38f, 0.44f), steel, false);
            motor.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            // Grounded steel cradle saddles seating MotorDrum flush onto SkidBase top (Y=0.12)!
            AddPart("MotorCradle_L", root.transform, PrimitiveType.Cube, new Vector3(0.24f, 0.18f, 0f), new Vector3(0.08f, 0.12f, 0.38f), steel, false);
            AddPart("MotorCradle_R", root.transform, PrimitiveType.Cube, new Vector3(0.68f, 0.18f, 0f), new Vector3(0.08f, 0.12f, 0.38f), steel, false);
            var pipe1 = AddPart("PipeOut", root.transform, PrimitiveType.Cylinder, new Vector3(0.08f, 1.40f, 0f), new Vector3(0.11f, 0.56f, 0.11f), steel, false);
            pipe1.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            AddPart("PipeRiser", root.transform, PrimitiveType.Cylinder, new Vector3(0.46f, 0.92f, 0f), new Vector3(0.11f, 0.52f, 0.11f), steel, false);
            // Pressure gauge brass collar + cream dial
            AddPart("GaugeStem", root.transform, PrimitiveType.Cylinder, new Vector3(-0.36f, 1.98f, 0f), new Vector3(0.05f, 0.12f, 0.05f), brass, false);
            var dial = AddPart("GaugeDial", root.transform, PrimitiveType.Cylinder, new Vector3(-0.36f, 2.08f, 0f), new Vector3(0.18f, 0.03f, 0.18f), face, false);
            dial.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 1.04f, 0f);
            bc.size = new Vector3(1.80f, 2.08f, 1.10f);
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Prop_PoolPump_Unit.prefab");
            Object.DestroyImmediate(root);
        }

        private static void BuildLadderPrefab(Material steelMat)
        {
            var root = new GameObject("Prop_PoolLadder_CC0");
            var ladderSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/ThirdParty/Poolroom_CC0/Ladder/Pool Ladder/PoolLadder.obj");
            if (ladderSrc != null)
            {
                var inst = Object.Instantiate(ladderSrc, root.transform);
                inst.name = "Mesh";
                float s = 1.48f / 23.86f;
                inst.transform.localScale = Vector3.one * s;
                inst.transform.localPosition = new Vector3(1.965f * s, -41.52f * s + 0.02f, 29.30f * s);
                inst.transform.localRotation = Quaternion.identity;
                foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>())
                {
                    mr.sharedMaterial = steelMat;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;
                }
                foreach (var col in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
                AddPart("Collar_L", root.transform, PrimitiveType.Cylinder, new Vector3(-0.255f, 0.026f, -0.199f), new Vector3(0.104f, 0.012f, 0.104f), steelMat, false);
                AddPart("Collar_R", root.transform, PrimitiveType.Cylinder, new Vector3( 0.255f, 0.026f, -0.199f), new Vector3(0.104f, 0.012f, 0.104f), steelMat, false);
            }
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Prop_PoolLadder_CC0.prefab");
            Object.DestroyImmediate(root);
        }

        private static GameObject AddPart(string name, Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            mr.receiveShadows = true;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        private static Material MakeMat(string path, Shader sh, Color col, float smooth, float metal)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}

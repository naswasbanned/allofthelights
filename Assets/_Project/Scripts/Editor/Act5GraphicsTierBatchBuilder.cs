using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Batch-upgrades ALL 8 Act 5 floors (Floor 20 - Floor 27) for the finalized 3-Tier Graphics System:
    ///   - Low         (Matte): disabled reflections/accents/post-volumes, matte smoothness cap
    ///   - Recommended (Real-Time): wet/glossy PBR, per-zone 512px Box Reflection Probes, AccentFillLight bounce, Post-Processing
    ///   - Best        (Baked GI): dedicated Additive Baked GI scenes (Assets/_Project/Scenes/BakedGI/Floor_XX_BakedGI.unity)
    ///                             with Progressive GPU Lightmaps + Baked AO + Baked Reflection Probes, registered in Build Settings!
    /// </summary>
    public static class Act5GraphicsTierBatchBuilder
    {
        private const string BakedSceneDir = "Assets/_Project/Scenes/BakedGI";

        private struct FloorTierRecipe
        {
            public string floorDefPath;
            public string prefabPath;
            public string bakedSceneName;
            public string fbxNeedingUv2;
            public Color lowSky, lowEq, lowGnd;
            public Color recSky, recEq, recGnd;
            public Color bestSky, bestEq, bestGnd;
            public float smoothBoost;
            public bool dampenPlasterEmit;
            public float postExposure, postContrast, postSaturation, postBloom, postVignette, postTemp;
            public float lightmapTexelsPerUnit;
            public (string name, Vector3 pos, Color col, float intensity, float range)[] bounces;
            public (string name, Vector3 pos, Vector3 size)[] probes;
        }

        private static FloorTierRecipe[] GetAct5Recipes() => new[]
        {
            // Floor 20 (999) — Yellow Backrooms Arrival
            new FloorTierRecipe
            {
                floorDefPath = "Assets/_Project/ScriptableObjects/Floors/FloorDef_21_Floor20.asset",
                prefabPath   = "Assets/_Project/Prefabs/Floors/Floor_20.prefab",
                bakedSceneName = "Floor_20_BakedGI",
                lowSky  = new Color(0.54f, 0.50f, 0.34f), lowEq  = new Color(0.44f, 0.40f, 0.28f), lowGnd  = new Color(0.34f, 0.30f, 0.22f),
                recSky  = new Color(0.28f, 0.26f, 0.16f), recEq  = new Color(0.22f, 0.20f, 0.13f), recGnd  = new Color(0.16f, 0.14f, 0.09f),
                bestSky = new Color(0.14f, 0.13f, 0.08f), bestEq = new Color(0.11f, 0.10f, 0.06f), bestGnd = new Color(0.08f, 0.07f, 0.05f),
                smoothBoost = 1.30f, dampenPlasterEmit = false,
                postExposure = 0.08f, postContrast = 12f, postSaturation = 6f, postBloom = 0.38f, postVignette = 0.22f, postTemp = 8f,
                lightmapTexelsPerUnit = 8f,
                bounces = new[]
                {
                    ("Bounce_F20_1", new Vector3(0f, 1.5f, 10f), new Color(1.0f, 0.92f, 0.62f), 2.8f, 13f),
                    ("Bounce_F20_2", new Vector3(0f, 1.5f, 34f), new Color(1.0f, 0.90f, 0.58f), 2.8f, 14f),
                    ("Bounce_F20_3", new Vector3(0f, 1.5f, 62f), new Color(1.0f, 0.92f, 0.62f), 2.8f, 14f),
                },
                probes = new[]
                {
                    ("TierRP_F20_S", new Vector3(0f, 1.8f, 18f), new Vector3(36f, 8f, 44f)),
                    ("TierRP_F20_N", new Vector3(0f, 1.8f, 62f), new Vector3(36f, 8f, 48f)),
                }
            },
            // Floor 21 (404) — Green Suburban Basement
            new FloorTierRecipe
            {
                floorDefPath = "Assets/_Project/ScriptableObjects/Floors/FloorDef_22_Floor21.asset",
                prefabPath   = "Assets/_Project/Prefabs/Floors/Floor_21_Suburban.prefab",
                bakedSceneName = "Floor_21_BakedGI",
                lowSky  = new Color(0.62f, 0.68f, 0.66f), lowEq  = new Color(0.50f, 0.56f, 0.52f), lowGnd  = new Color(0.36f, 0.44f, 0.36f),
                recSky  = new Color(0.36f, 0.42f, 0.42f), recEq  = new Color(0.26f, 0.32f, 0.28f), recGnd  = new Color(0.18f, 0.24f, 0.18f),
                bestSky = new Color(0.18f, 0.22f, 0.22f), bestEq = new Color(0.14f, 0.17f, 0.15f), bestGnd = new Color(0.10f, 0.14f, 0.10f),
                smoothBoost = 1.35f, dampenPlasterEmit = false,
                postExposure = 0.10f, postContrast = 12f, postSaturation = 8f, postBloom = 0.34f, postVignette = 0.18f, postTemp = 3f,
                lightmapTexelsPerUnit = 7f,
                bounces = new[]
                {
                    ("Bounce_F21_Lane",   new Vector3(0f, 3.2f, 22f), new Color(0.88f, 0.96f, 0.90f), 3.6f, 16f),
                    ("Bounce_F21_Gazebo", new Vector3(0f, 3.5f, 52f), new Color(0.95f, 0.96f, 0.86f), 4.0f, 16f),
                    ("Bounce_F21_House",  new Vector3(0f, 3.2f, 82f), new Color(0.90f, 0.95f, 0.88f), 3.6f, 16f),
                },
                probes = new[]
                {
                    ("TierRP_F21_S", new Vector3(0f, 3.0f, 24f), new Vector3(50f, 14f, 48f)),
                    ("TierRP_F21_N", new Vector3(0f, 3.0f, 74f), new Vector3(50f, 14f, 52f)),
                }
            },
            // Floor 22 (1000) — Switch Canyon
            new FloorTierRecipe
            {
                floorDefPath = "Assets/_Project/ScriptableObjects/Floors/FloorDef_23_Floor22.asset",
                prefabPath   = "Assets/_Project/Prefabs/Floors/Floor_22_SwitchCanyon.prefab",
                bakedSceneName = "Floor_22_BakedGI",
                lowSky  = new Color(0.46f, 0.50f, 0.52f), lowEq  = new Color(0.36f, 0.40f, 0.42f), lowGnd  = new Color(0.28f, 0.30f, 0.32f),
                recSky  = new Color(0.24f, 0.28f, 0.30f), recEq  = new Color(0.18f, 0.21f, 0.23f), recGnd  = new Color(0.12f, 0.16f, 0.16f),
                bestSky = new Color(0.12f, 0.14f, 0.16f), bestEq = new Color(0.09f, 0.11f, 0.12f), bestGnd = new Color(0.06f, 0.09f, 0.09f),
                smoothBoost = 1.45f, dampenPlasterEmit = false,
                postExposure = 0.12f, postContrast = 14f, postSaturation = 4f, postBloom = 0.42f, postVignette = 0.22f, postTemp = -4f,
                lightmapTexelsPerUnit = 7f,
                bounces = new[]
                {
                    ("Bounce_F22_1", new Vector3(0f, 3.0f, 18f), new Color(0.68f, 0.92f, 0.86f), 3.6f, 15f),
                    ("Bounce_F22_2", new Vector3(0f, 3.5f, 44f), new Color(0.62f, 0.96f, 0.80f), 4.2f, 16f),
                    ("Bounce_F22_3", new Vector3(0f, 3.0f, 68f), new Color(0.75f, 0.88f, 0.94f), 3.6f, 15f),
                },
                probes = new[]
                {
                    ("TierRP_F22_C", new Vector3(0f, 3.5f, 42f), new Vector3(36f, 16f, 88f)),
                }
            },
            // Floor 23 (B-∞) — Poolrooms Rework V4 (OUR SHOWCASE PILOT!)
            new FloorTierRecipe
            {
                floorDefPath = "Assets/_Project/ScriptableObjects/Floors/FloorDef_23_Floor23.asset",
                prefabPath   = "Assets/_Project/Prefabs/Floors/Floor_23_Poolrooms.prefab",
                bakedSceneName = "Floor_23_BakedGI",
                fbxNeedingUv2  = "Assets/_Project/Models/Poolrooms_V4/Poolrooms_Rework_v4.fbx",
                lowSky  = new Color(0.84f, 0.87f, 0.85f), lowEq  = new Color(0.74f, 0.76f, 0.74f), lowGnd  = new Color(0.62f, 0.64f, 0.62f),
                recSky  = new Color(0.32f, 0.35f, 0.34f), recEq  = new Color(0.24f, 0.27f, 0.26f), recGnd  = new Color(0.16f, 0.24f, 0.23f),
                bestSky = new Color(0.15f, 0.17f, 0.17f), bestEq = new Color(0.11f, 0.13f, 0.13f), bestGnd = new Color(0.08f, 0.12f, 0.12f),
                smoothBoost = 2.40f, dampenPlasterEmit = true,
                postExposure = 0.18f, postContrast = 15f, postSaturation = 8f, postBloom = 0.45f, postVignette = 0.18f, postTemp = 4f,
                lightmapTexelsPerUnit = 12f,
                bounces = new[]
                {
                    ("Bounce_F23_Ch02A", new Vector3( 0.0f, 0.35f, 15.5f), new Color(0.28f, 0.88f, 0.84f), 4.2f, 10f),
                    ("Bounce_F23_Ch02B", new Vector3( 0.0f, 0.35f, 21.0f), new Color(0.28f, 0.88f, 0.84f), 4.2f, 10f),
                    ("Bounce_F23_Ch03A", new Vector3(12.6f, 0.45f, 22.0f), new Color(0.28f, 0.88f, 0.84f), 5.2f, 13f),
                    ("Bounce_F23_Ch03T", new Vector3(12.6f, 6.20f, 22.0f), new Color(1.00f, 0.93f, 0.80f), 6.0f, 14f),
                    ("Bounce_F23_Ch04A", new Vector3(12.6f, 0.35f, 34.5f), new Color(0.28f, 0.88f, 0.84f), 4.4f, 11f),
                    ("Bounce_F23_Ch04B", new Vector3(12.6f, 0.35f, 41.5f), new Color(0.28f, 0.88f, 0.84f), 4.4f, 11f),
                    ("Bounce_F23_Ch06A", new Vector3(-2.5f, 0.45f, 60.0f), new Color(0.28f, 0.88f, 0.84f), 5.5f, 14f),
                    ("Bounce_F23_Ch06B", new Vector3(-2.5f, 0.45f, 65.0f), new Color(0.28f, 0.88f, 0.84f), 4.8f, 12f),
                    ("Bounce_F23_Ch10W", new Vector3( 8.5f, 2.80f, 83.2f), new Color(1.00f, 0.93f, 0.80f), 7.5f, 15f),
                    ("Bounce_F23_Ch10F", new Vector3( 8.5f, 0.50f, 78.5f), new Color(0.28f, 0.88f, 0.84f), 3.5f, 10f),
                },
                probes = new[]
                {
                    ("TierRP_F23_Ch02", new Vector3( 0.0f, 1.8f, 18.0f), new Vector3( 8f, 7f, 16f)),
                    ("TierRP_F23_Ch03", new Vector3(12.6f, 2.2f, 22.0f), new Vector3(15f, 9f, 15f)),
                    ("TierRP_F23_Ch04", new Vector3(12.6f, 1.8f, 38.5f), new Vector3(12f, 7f, 20f)),
                    ("TierRP_F23_Ch06", new Vector3(-2.5f, 2.2f, 62.0f), new Vector3(16f, 9f, 16f)),
                    ("TierRP_F23_Ch10", new Vector3( 8.5f, 2.2f, 79.0f), new Vector3(14f, 8f, 16f)),
                }
            },
            // Floor 24 (???) — Cave Playground
            new FloorTierRecipe
            {
                floorDefPath = "Assets/_Project/ScriptableObjects/Floors/FloorDef_25_Floor24.asset",
                prefabPath   = "Assets/_Project/Prefabs/Floors/Floor_24_CavePlayground.prefab",
                bakedSceneName = "Floor_24_BakedGI",
                lowSky  = new Color(0.22f, 0.24f, 0.26f), lowEq  = new Color(0.18f, 0.20f, 0.22f), lowGnd  = new Color(0.14f, 0.15f, 0.16f),
                recSky  = new Color(0.14f, 0.16f, 0.19f), recEq  = new Color(0.11f, 0.13f, 0.15f), recGnd  = new Color(0.08f, 0.09f, 0.10f),
                bestSky = new Color(0.08f, 0.10f, 0.12f), bestEq = new Color(0.06f, 0.08f, 0.09f), bestGnd = new Color(0.05f, 0.06f, 0.07f),
                smoothBoost = 1.45f, dampenPlasterEmit = false,
                postExposure = 0.06f, postContrast = 16f, postSaturation = 6f, postBloom = 0.42f, postVignette = 0.26f, postTemp = -5f,
                lightmapTexelsPerUnit = 8f,
                bounces = new[]
                {
                    ("Bounce_F24_Entry", new Vector3(0f, 1.8f, 14f), new Color(1.0f, 0.72f, 0.36f), 2.8f, 12f),
                    ("Bounce_F24_Play",  new Vector3(0f, 2.2f, 38f), new Color(1.0f, 0.76f, 0.42f), 3.4f, 15f),
                    ("Bounce_F24_Deep",  new Vector3(0f, 1.8f, 64f), new Color(0.45f, 0.72f, 0.85f), 2.6f, 14f),
                },
                probes = new[]
                {
                    ("TierRP_F24_Main", new Vector3(0f, 2.2f, 38f), new Vector3(36f, 12f, 76f)),
                }
            },
            // Floor 25 (777) — Grand Casino 777 (Persona 5 Showcase!)
            new FloorTierRecipe
            {
                floorDefPath = "Assets/_Project/ScriptableObjects/Floors/FloorDef_26_Floor25.asset",
                prefabPath   = "Assets/_Project/Prefabs/Floors/Floor_25_Casino777.prefab",
                bakedSceneName = "Floor_25_BakedGI",
                fbxNeedingUv2  = "Assets/_Project/Models/Casino777/Casino_777_v3.fbx",
                lowSky  = new Color(0.32f, 0.24f, 0.34f), lowEq  = new Color(0.28f, 0.20f, 0.26f), lowGnd  = new Color(0.24f, 0.16f, 0.18f),
                recSky  = new Color(0.20f, 0.14f, 0.24f), recEq  = new Color(0.18f, 0.12f, 0.16f), recGnd  = new Color(0.16f, 0.08f, 0.10f),
                bestSky = new Color(0.11f, 0.08f, 0.14f), bestEq = new Color(0.10f, 0.07f, 0.10f), bestGnd = new Color(0.08f, 0.04f, 0.06f),
                smoothBoost = 1.35f, dampenPlasterEmit = false,
                postExposure = 0.10f, postContrast = 16f, postSaturation = 10f, postBloom = 0.52f, postVignette = 0.20f, postTemp = 5f,
                lightmapTexelsPerUnit = 9f,
                bounces = new[]
                {
                    ("Bounce_F25_Lobby",  new Vector3(0f, 2.6f,  7.0f), new Color(1.00f, 0.80f, 0.45f), 3.6f, 12f),
                    ("Bounce_F25_Atrium", new Vector3(0f, 4.5f, 23.0f), new Color(0.86f, 0.52f, 1.00f), 5.0f, 16f),
                    ("Bounce_F25_Plinth", new Vector3(0f, 2.0f, 28.5f), new Color(0.26f, 0.62f, 1.00f), 4.2f, 13f),
                    ("Bounce_F25_Dome",   new Vector3(0f, 6.2f, 54.0f), new Color(1.00f, 0.82f, 0.50f), 6.2f, 16f),
                    ("Bounce_F25_Wheel",  new Vector3(0f, 2.0f, 54.0f), new Color(1.00f, 0.78f, 0.40f), 4.2f, 14f),
                    ("Bounce_F25_VIP",    new Vector3(0f, 3.8f, 75.2f), new Color(1.00f, 0.78f, 0.44f), 4.5f, 14f),
                },
                probes = new[]
                {
                    ("TierRP_F25_Z1", new Vector3(0f, 2.6f,  7.0f), new Vector3(16f,  7f, 16f)),
                    ("TierRP_F25_Z2", new Vector3(0f, 4.6f, 25.0f), new Vector3(28f, 11f, 26f)),
                    ("TierRP_F25_Z3", new Vector3(0f, 6.5f, 54.0f), new Vector3(32f, 16f, 32f)),
                    ("TierRP_F25_Z4", new Vector3(0f, 3.8f, 75.0f), new Vector3(22f,  9f, 16f)),
                }
            },
            // Floor 26 (666) — Endless Red Waiting Room
            new FloorTierRecipe
            {
                floorDefPath = "Assets/_Project/ScriptableObjects/Floors/FloorDef_27_Floor26.asset",
                prefabPath   = "Assets/_Project/Prefabs/Floors/Floor_26_CrimsonWaiting.prefab",
                bakedSceneName = "Floor_26_BakedGI",
                lowSky  = new Color(0.36f, 0.14f, 0.14f), lowEq  = new Color(0.28f, 0.11f, 0.11f), lowGnd  = new Color(0.20f, 0.08f, 0.08f),
                recSky  = new Color(0.26f, 0.09f, 0.09f), recEq  = new Color(0.20f, 0.07f, 0.07f), recGnd  = new Color(0.14f, 0.05f, 0.05f),
                bestSky = new Color(0.24f, 0.08f, 0.08f), bestEq = new Color(0.18f, 0.06f, 0.06f), bestGnd = new Color(0.13f, 0.04f, 0.04f),
                smoothBoost = 1.15f, dampenPlasterEmit = false,
                postExposure = 0.06f, postContrast = 8f, postSaturation = 2f, postBloom = 0.36f, postVignette = 0.22f, postTemp = 4f,
                lightmapTexelsPerUnit = 10f,
                bounces = new[]
                {
                    ("Bounce_F26_1", new Vector3(0f, 2.3f,  8f), new Color(1.0f, 0.60f, 0.48f), 2.1f, 15f),
                    ("Bounce_F26_2", new Vector3(0f, 2.3f, 24f), new Color(1.0f, 0.62f, 0.50f), 2.2f, 16f),
                    ("Bounce_F26_3", new Vector3(0f, 2.3f, 44f), new Color(1.0f, 0.64f, 0.52f), 2.3f, 16f),
                    ("Bounce_F26_4", new Vector3(0f, 2.3f, 68f), new Color(1.0f, 0.62f, 0.50f), 2.2f, 16f),
                    ("Bounce_F26_5", new Vector3(0f, 2.3f, 88f), new Color(1.0f, 0.60f, 0.48f), 2.1f, 15f),
                },
                probes = new[]
                {
                    ("TierRP_F26_S", new Vector3(0f, 2.2f, 22f), new Vector3(26f, 8f, 44f)),
                    ("TierRP_F26_N", new Vector3(0f, 2.2f, 58f), new Vector3(26f, 8f, 44f)),
                }
            },
            // Floor 27 (000) — Infinite Keycard Hall
            new FloorTierRecipe
            {
                floorDefPath = "Assets/_Project/ScriptableObjects/Floors/FloorDef_28_Floor27.asset",
                prefabPath   = "Assets/_Project/Prefabs/Floors/Floor_27_KeycardHall.prefab",
                bakedSceneName = "Floor_27_BakedGI",
                lowSky  = new Color(0.86f, 0.87f, 0.88f), lowEq  = new Color(0.76f, 0.77f, 0.78f), lowGnd  = new Color(0.66f, 0.67f, 0.68f),
                recSky  = new Color(0.46f, 0.48f, 0.50f), recEq  = new Color(0.38f, 0.40f, 0.42f), recGnd  = new Color(0.30f, 0.32f, 0.34f),
                bestSky = new Color(0.24f, 0.25f, 0.26f), bestEq = new Color(0.20f, 0.21f, 0.22f), bestGnd = new Color(0.16f, 0.17f, 0.18f),
                smoothBoost = 1.55f, dampenPlasterEmit = false,
                postExposure = 0.16f, postContrast = 12f, postSaturation = 2f, postBloom = 0.48f, postVignette = 0.14f, postTemp = 0f,
                lightmapTexelsPerUnit = 8f,
                bounces = new[]
                {
                    ("Bounce_F27_1", new Vector3(0f, 3.0f, 18f), new Color(0.98f, 0.99f, 1.00f), 4.2f, 16f),
                    ("Bounce_F27_2", new Vector3(0f, 3.0f, 40f), new Color(1.00f, 0.98f, 0.95f), 4.4f, 16f),
                    ("Bounce_F27_3", new Vector3(0f, 3.0f, 62f), new Color(0.98f, 0.99f, 1.00f), 4.2f, 16f),
                },
                probes = new[]
                {
                    ("TierRP_F27_Main", new Vector3(0f, 3.2f, 40f), new Vector3(36f, 14f, 84f)),
                }
            }
        };

        [MenuItem("All of the Lights/Graphics Tiers/Upgrade ALL Act 5 Floors (Low & Recommended)")]
        public static void BuildAllAct5Tiers()
        {
            GraphicsTierPipelineBuilder.BuildAllTiers();
            var recipes = GetAct5Recipes();
            foreach (var r in recipes)
                UpgradeAct5Prefab(r);

            var list = EditorBuildSettings.scenes.Where(s => !s.path.Contains("/BakedGI/")).ToList();
            if (!list.Any(s => s.path.EndsWith("Greybox_CoreLoop.unity")))
                list.Insert(0, new EditorBuildSettingsScene("Assets/_Project/Scenes/Greybox_CoreLoop.unity", true));
            EditorBuildSettings.scenes = list.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Act5GraphicsTierBatch] COMPLETE! Upgraded {recipes.Length} Act 5 floors (F20-F27) for Low & Recommended!");
        }

        private static void UpgradeAct5Prefab(FloorTierRecipe r)
        {
            if (!File.Exists(r.prefabPath))
            {
                Debug.LogWarning($"[Act5GraphicsTierBatch] Missing prefab: {r.prefabPath}");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(r.prefabPath);
            try
            {
                // Attach or update FloorGraphicsTierProfile
                var prof = root.GetComponent<FloorGraphicsTierProfile>() ?? root.AddComponent<FloorGraphicsTierProfile>();
                prof.overrideAmbientOnHighTiers = true;
                prof.lowAmbientSky = r.lowSky; prof.lowAmbientEquator = r.lowEq; prof.lowAmbientGround = r.lowGnd;
                prof.recAmbientSky = r.recSky; prof.recAmbientEquator = r.recEq; prof.recAmbientGround = r.recGnd;
                prof.bestAmbientSky = r.bestSky; prof.bestAmbientEquator = r.bestEq; prof.bestAmbientGround = r.bestGnd;
                prof.highTierSmoothnessBoost = r.smoothBoost;
                prof.lowTierMaxSmoothness = 0.16f;
                prof.dampenFakePlasterEmissionOnHighTiers = r.dampenPlasterEmit;

                // Clean previous generated TierExtras container so repeated runs stay idempotent
                var oldExtras = root.transform.Find("GraphicsTierExtras");
                if (oldExtras != null) Object.DestroyImmediate(oldExtras.gameObject);

                var extras = new GameObject("GraphicsTierExtras").transform;
                extras.SetParent(root.transform, false);

                // 1) Approved short-range AccentFillLights (disabled on Low, active on Recommended, replaced by Baked GI on Best!)
                if (r.bounces != null)
                {
                    foreach (var b in r.bounces)
                    {
                        var lGo = new GameObject(b.name);
                        lGo.transform.SetParent(extras, false);
                        lGo.transform.localPosition = b.pos;
                        var l = lGo.AddComponent<Light>();
                        l.type = LightType.Point;
                        l.color = b.col;
                        l.intensity = b.intensity;
                        l.range = Mathf.Min(b.range, 16f);
                        l.shadows = LightShadows.None;
                        l.lightmapBakeType = LightmapBakeType.Realtime;
                        var afl = lGo.AddComponent<AccentFillLight>();
                        afl.minTier = GraphicsQualityTier.Recommended;
                        afl.turnOffOnFloorDark = true;
                    }
                }

                // 2) Per-Zone 512px Box-Projected Reflection Probes
                if (r.probes != null)
                {
                    foreach (var p in r.probes)
                    {
                        var rpGo = new GameObject(p.name);
                        rpGo.transform.SetParent(extras, false);
                        rpGo.transform.localPosition = p.pos;
                        var rp = rpGo.AddComponent<ReflectionProbe>();
                        rp.mode = ReflectionProbeMode.Realtime;
                        rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                        rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
                        rp.resolution = 512;
                        rp.importance = 2;
                        rp.boxProjection = true;
                        rp.size = p.size;
                        rp.hdr = true;
                        rp.intensity = 0.72f;
                        rp.backgroundColor = r.recGnd * 0.45f;
                        rp.clearFlags = ReflectionProbeClearFlags.SolidColor;
                    }
                }

                // 3) Per-Floor Post-Processing Volume (persist VolumeComponents as real sub-assets!)
                string volProfileDir = "Assets/_Project/Settings/FloorPostProfiles";
                Directory.CreateDirectory(volProfileDir);
                string vpPath = $"{volProfileDir}/PostProfile_{r.bakedSceneName.Replace("_BakedGI", "")}.asset";
                if (File.Exists(vpPath)) AssetDatabase.DeleteAsset(vpPath);
                var vp = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(vp, vpPath);

                T AddComp<T>() where T : VolumeComponent
                {
                    var c = vp.Add<T>(true);
                    c.name = typeof(T).Name;
                    AssetDatabase.AddObjectToAsset(c, vp);
                    return c;
                }

                var tm = AddComp<Tonemapping>(); tm.mode.Override(TonemappingMode.ACES);
                var bl = AddComp<Bloom>(); bl.threshold.Override(1.04f); bl.intensity.Override(r.postBloom); bl.scatter.Override(0.70f);
                var ca = AddComp<ColorAdjustments>(); ca.postExposure.Override(r.postExposure); ca.contrast.Override(r.postContrast); ca.saturation.Override(r.postSaturation);
                var wb = AddComp<WhiteBalance>(); wb.temperature.Override(r.postTemp);
                var vg = AddComp<Vignette>(); vg.intensity.Override(r.postVignette); vg.smoothness.Override(0.45f);
                EditorUtility.SetDirty(vp);

                var vGo = new GameObject("TierPostVolume");
                vGo.transform.SetParent(extras, false);
                var vol = vGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 30f;
                vol.sharedProfile = vp;

                PrefabUtility.SaveAsPrefabAsset(root, r.prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("All of the Lights/Graphics Tiers/Verify Act 5 (Audit + Low vs Recommended)")]
        public static void VerifyAct5TiersAndAudit()
        {
            string prevScene = SceneManager.GetActiveScene().path;
            var prevRp = QualitySettings.renderPipeline;
            var prevDefaultRp = GraphicsSettings.defaultRenderPipeline;

            try
            {
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Greybox_CoreLoop.unity", OpenSceneMode.Single);
                bool stuckHud = GameObject.Find("CoreLoopHUD_Canvas") != null || GameObject.Find("OptionsWindow") != null;
                Debug.Log($"[VERIFY_ACT5] Stuck HUD in Greybox_CoreLoop: {stuckHud}");

                string auditResult = LightLeakAuditor.RunFullAudit();
                Debug.Log($"[VERIFY_ACT5] AUDIT: {auditResult}");

                var rpLow = Resources.Load<UniversalRenderPipelineAsset>("GraphicsTiers/PC_RPAsset_Low");
                var rpRec = Resources.Load<UniversalRenderPipelineAsset>("GraphicsTiers/PC_RPAsset_Recommended");
                Debug.Log($"[VERIFY_ACT5] URP Tiers Loaded: Low={rpLow != null}, Rec={rpRec != null}, BuildScenes={EditorBuildSettings.scenes.Length}");
            }
            finally
            {
                QualitySettings.renderPipeline = prevRp;
                GraphicsSettings.defaultRenderPipeline = prevDefaultRp;
                QualitySettings.realtimeReflectionProbes = true;
                if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene))
                    EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }
        }

        private static void RegisterBakedScenesInBuildSettings(List<string> bakedPaths)
        {
            var list = EditorBuildSettings.scenes.ToList();
            if (!list.Any(s => s.path.EndsWith("Greybox_CoreLoop.unity")))
                list.Insert(0, new EditorBuildSettingsScene("Assets/_Project/Scenes/Greybox_CoreLoop.unity", true));

            foreach (var p in bakedPaths)
            {
                if (!list.Any(s => s.path == p))
                    list.Add(new EditorBuildSettingsScene(p, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Batch-optimizes performance and wires the 2-Tier Graphics System (Low Matte / Recommended Real-Time)
    /// across ALL 5 Act 1 floors (Floor_HotelLobby, Floor_01 - Floor_04), strictly obeying AGENTS.md Patches #1-#9:
    ///   1. Combines static non-structural decorative visuals (Baseboard, Crown, MountRod*, ColumnBase*, ColumnStripe*, ArchTrim*)
    ///      by (Material, ShadowCastingMode) into clean combined Mesh assets in Assets/_Project/Meshes/Act1_Batched/
    ///      while keeping 100% of Colliders, structural walls/doors/glass/atrium, and dynamic scripts untouched.
    ///   2. Prunes unnecessary shadow casters ONLY on tiny non-structural no-collider decorative trims.
    ///   3. Tunes URP shadow atlas resolution tiers per light range (Low 256px for <=5.5m LEDs & EXIT signs,
    ///      Med 512px for <=15m ceiling & moonlight spots) so 31-32 lights fit cleanly in the 4096 shadow atlas.
    ///   4. Enables GPU Instancing on all Act 1 URP/Lit materials.
    ///   5. Attaches FloorGraphicsTierProfile + 1 seamless full-floor 512px Box-Projected Reflection Probe
    ///      (open-air capture origin, full-floor bounds — ZERO probe seams!) + persisted per-floor ACES Post Volume
    ///      preserving Act 1's crisp, clean corporate identity (distinct from Act 2/3).
    ///   6. ZERO floating AccentFillLight Point lights in narrow Act 1 corridors.
    /// </summary>
    public static class Act1PerformanceAndTierBuilder
    {
        private const string BatchedMeshDir = "Assets/_Project/Meshes/Act1_Batched";
        private const string PostProfileDir = "Assets/_Project/Settings/FloorPostProfiles";

        private struct Act1Recipe
        {
            public string floorTag;
            public string prefabPath;
            public Color lowSky, lowEq, lowGnd;
            public Color recSky, recEq, recGnd;
            public float smoothBoost;
            public float minReflectiveSmooth;
            public float postExposure, postContrast, postSaturation, postBloom, postVignette, postTemp;
            public Vector3 probeOrigin;
            public Vector3 probeBoxCenter;
            public Vector3 probeSize;
            public Color probeBg;
            public float probeIntensity;
        }

        private static Act1Recipe[] GetAct1Recipes() => new[]
        {
            // Floor_HotelLobby — Opening Warm Clean Corporate Lobby (X=-14.2..6.3, Z=-13.3..1.3, Y=-0.2..3.4)
            new Act1Recipe
            {
                floorTag = "Floor_HotelLobby",
                prefabPath = "Assets/_Project/Prefabs/Floors/Floor_HotelLobby.prefab",
                lowSky  = new Color(0.45f, 0.47f, 0.52f), lowEq  = new Color(0.34f, 0.32f, 0.32f), lowGnd  = new Color(0.16f, 0.18f, 0.21f),
                recSky  = new Color(0.45f, 0.47f, 0.52f), recEq  = new Color(0.34f, 0.32f, 0.32f), recGnd  = new Color(0.16f, 0.18f, 0.20f),
                smoothBoost = 1.20f, minReflectiveSmooth = 0.42f,
                postExposure = 0.18f, postContrast = 6f, postSaturation = 3f, postBloom = 0.26f, postVignette = 0.14f, postTemp = 3f,
                probeOrigin    = new Vector3(-6.0f, 1.8f, -6.0f), // Open main lobby center air
                probeBoxCenter = new Vector3(-4.0f, 1.6f, -6.0f),
                probeSize      = new Vector3(21.6f, 4.0f, 15.6f),
                probeBg        = new Color(0.25f, 0.25f, 0.27f),
                probeIntensity = 0.62f,
            },
            // Floor_01 — Linear 5-Switch Guided Corporate Tutorial (X=-14.12..18.80, Z=-9.20..-1.80, Y=-0.2..3.4)
            new Act1Recipe
            {
                floorTag = "Floor_01",
                prefabPath = "Assets/_Project/Prefabs/Floors/Floor_01.prefab",
                lowSky  = new Color(0.36f, 0.41f, 0.47f), lowEq  = new Color(0.26f, 0.29f, 0.34f), lowGnd  = new Color(0.15f, 0.17f, 0.20f),
                recSky  = new Color(0.38f, 0.43f, 0.49f), recEq  = new Color(0.28f, 0.31f, 0.36f), recGnd  = new Color(0.16f, 0.18f, 0.21f),
                smoothBoost = 1.22f, minReflectiveSmooth = 0.42f,
                postExposure = 0.26f, postContrast = 7f, postSaturation = 0f, postBloom = 0.28f, postVignette = 0.15f, postTemp = -2f,
                probeOrigin    = new Vector3(1.5f, 1.8f, -6.0f), // Open linear tutorial corridor center air
                probeBoxCenter = new Vector3(2.34f, 1.6f, -5.50f),
                probeSize      = new Vector3(34.2f, 4.0f, 8.6f),
                probeBg        = new Color(0.22f, 0.25f, 0.28f),
                probeIntensity = 0.62f,
            },
            // Floor_02 — Clean Ring Atrium Offices (X=-14.2..14.2, Z=-12.3..12.3, Y=-0.2..3.4)
            new Act1Recipe
            {
                floorTag = "Floor_02",
                prefabPath = "Assets/_Project/Prefabs/Floors/Floor_02.prefab",
                lowSky  = new Color(0.36f, 0.41f, 0.47f), lowEq  = new Color(0.26f, 0.29f, 0.34f), lowGnd  = new Color(0.15f, 0.17f, 0.20f),
                recSky  = new Color(0.38f, 0.43f, 0.49f), recEq  = new Color(0.28f, 0.31f, 0.36f), recGnd  = new Color(0.16f, 0.18f, 0.21f),
                smoothBoost = 1.22f, minReflectiveSmooth = 0.42f,
                postExposure = 0.26f, postContrast = 7f, postSaturation = 0f, postBloom = 0.28f, postVignette = 0.15f, postTemp = -2f,
                probeOrigin    = new Vector3(-4.0f, 1.8f, -9.5f), // Open Suite 201 / South corridor air
                probeBoxCenter = new Vector3(0.0f, 1.6f, 0.0f),
                probeSize      = new Vector3(29.4f, 4.0f, 25.4f),
                probeBg        = new Color(0.22f, 0.25f, 0.28f),
                probeIntensity = 0.62f,
            },
            // Floor_03 — Open Corporate Bullpen + L-Wing (X=-14.2..14.2, Z=-10.3..12.3, Y=-0.2..3.4)
            new Act1Recipe
            {
                floorTag = "Floor_03",
                prefabPath = "Assets/_Project/Prefabs/Floors/Floor_03.prefab",
                lowSky  = new Color(0.36f, 0.41f, 0.47f), lowEq  = new Color(0.26f, 0.29f, 0.34f), lowGnd  = new Color(0.15f, 0.17f, 0.20f),
                recSky  = new Color(0.38f, 0.43f, 0.49f), recEq  = new Color(0.28f, 0.31f, 0.36f), recGnd  = new Color(0.16f, 0.18f, 0.21f),
                smoothBoost = 1.22f, minReflectiveSmooth = 0.42f,
                postExposure = 0.26f, postContrast = 7f, postSaturation = 0f, postBloom = 0.28f, postVignette = 0.15f, postTemp = -2f,
                probeOrigin    = new Vector3(-5.5f, 1.8f, -1.0f), // Open Bullpen center air
                probeBoxCenter = new Vector3(0.0f, 1.6f, 1.0f),
                probeSize      = new Vector3(29.4f, 4.0f, 23.4f),
                probeBg        = new Color(0.22f, 0.25f, 0.28f),
                probeIntensity = 0.62f,
            },
            // Floor_04 — Parallel Archive Library Stacks (X=-14.2..14.2, Z=-10.3..12.3, Y=-0.2..3.4)
            new Act1Recipe
            {
                floorTag = "Floor_04",
                prefabPath = "Assets/_Project/Prefabs/Floors/Floor_04.prefab",
                lowSky  = new Color(0.36f, 0.41f, 0.47f), lowEq  = new Color(0.26f, 0.29f, 0.34f), lowGnd  = new Color(0.15f, 0.17f, 0.20f),
                recSky  = new Color(0.38f, 0.43f, 0.49f), recEq  = new Color(0.28f, 0.31f, 0.36f), recGnd  = new Color(0.16f, 0.18f, 0.21f),
                smoothBoost = 1.22f, minReflectiveSmooth = 0.42f,
                postExposure = 0.26f, postContrast = 7f, postSaturation = 0f, postBloom = 0.28f, postVignette = 0.16f, postTemp = -2f,
                probeOrigin    = new Vector3(-3.0f, 1.8f, 1.0f), // Open Center Stacks aisle air
                probeBoxCenter = new Vector3(0.0f, 1.6f, 1.0f),
                probeSize      = new Vector3(29.4f, 4.0f, 23.4f),
                probeBg        = new Color(0.21f, 0.24f, 0.27f),
                probeIntensity = 0.62f,
            },
        };

        [MenuItem("All of the Lights/Graphics Tiers/Optimize Performance & Upgrade ALL Act 1 Floors (Lobby, F01-F04)")]
        public static void OptimizeAndUpgradeAllAct1()
        {
            GraphicsTierPipelineBuilder.BuildAllTiers();

            Directory.CreateDirectory(BatchedMeshDir);
            Directory.CreateDirectory(PostProfileDir);

            var recipes = GetAct1Recipes();
            int totalInstancedMats = 0;

            foreach (var r in recipes)
                OptimizeSingleAct1Floor(r, ref totalInstancedMats);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Act1PerfUpgrade] COMPLETE! Optimized all 5 Act 1 floors (Lobby, F01-F04) + enabled GPU Instancing on {totalInstancedMats} materials.");
        }

        private static void OptimizeSingleAct1Floor(Act1Recipe r, ref int instancedMatCount)
        {
            if (!File.Exists(r.prefabPath))
            {
                Debug.LogWarning($"[Act1PerfUpgrade] Missing prefab: {r.prefabPath}");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(r.prefabPath);
            try
            {
                // Make repeated runs 100% idempotent
                var oldBatched = root.transform.Find("Environment_BatchedVisuals");
                if (oldBatched != null) Object.DestroyImmediate(oldBatched.gameObject);

                foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!mr.gameObject.activeInHierarchy) continue;
                    if (!mr.enabled && IsBatchCandidateName(mr.gameObject.name))
                        mr.enabled = true;
                }

                int beforeEnabledMrs = root.GetComponentsInChildren<MeshRenderer>(false).Count(m => m.enabled && m.gameObject.activeInHierarchy);
                int beforeShadows = root.GetComponentsInChildren<MeshRenderer>(false).Count(m => m.enabled && m.gameObject.activeInHierarchy && m.shadowCastingMode != ShadowCastingMode.Off);

                var touchedMats = new HashSet<Material>();
                int prunedShadows = 0;
                var combineGroups = new Dictionary<(Material mat, ShadowCastingMode shad), List<MeshRenderer>>();

                foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;

                    // 1) Enable GPU Instancing on all URP/Lit materials
                    foreach (var mat in mr.sharedMaterials)
                    {
                        if (mat != null && touchedMats.Add(mat) && !mat.enableInstancing && AssetDatabase.Contains(mat) &&
                            mat.shader != null && mat.shader.name.StartsWith("Universal Render Pipeline/"))
                        {
                            mat.enableInstancing = true;
                            EditorUtility.SetDirty(mat);
                            instancedMatCount++;
                        }
                    }

                    string nm = mr.gameObject.name;
                    bool isStructural = IsStructuralName(nm);
                    bool isDynamic = IsDynamicHierarchy(mr);
                    bool hasCol = mr.GetComponent<Collider>() != null;

                    // 2) Prune shadow casters ONLY on tiny no-collider non-structural decorative trims
                    if (!isStructural && !isDynamic && !hasCol && mr.shadowCastingMode != ShadowCastingMode.Off)
                    {
                        bool isTinyTrim = nm.EndsWith("_Baseboard") || nm.EndsWith("_Crown") ||
                                          nm.StartsWith("MountRod") || nm.StartsWith("FixtureHousing") ||
                                          nm.StartsWith("ColumnBase") || nm.StartsWith("ColumnStripe");
                        if (isTinyTrim)
                        {
                            mr.shadowCastingMode = ShadowCastingMode.Off;
                            prunedShadows++;
                        }
                    }

                    // 3) Collect static decorative trims for material-grouped mesh batching
                    if (!isStructural && !isDynamic && IsBatchCandidateName(nm))
                    {
                        var mf = mr.GetComponent<MeshFilter>();
                        if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable &&
                            mf.sharedMesh.subMeshCount == 1 && mr.sharedMaterials.Length == 1 && mr.sharedMaterials[0] != null)
                        {
                            var key = (mr.sharedMaterials[0], mr.shadowCastingMode);
                            if (!combineGroups.TryGetValue(key, out var list))
                            {
                                list = new List<MeshRenderer>();
                                combineGroups[key] = list;
                            }
                            list.Add(mr);
                        }
                    }
                }

                // 4) Build combined static visual meshes per (Material, ShadowCastingMode)
                var batchRoot = new GameObject("Environment_BatchedVisuals").transform;
                batchRoot.SetParent(root.transform, false);
                Matrix4x4 rootWorldToLocal = root.transform.worldToLocalMatrix;

                int batchedSourceCount = 0;
                int batchMeshIdx = 0;

                foreach (var kv in combineGroups)
                {
                    var list = kv.Value;
                    if (list.Count < 3) continue;

                    var chunk = new List<CombineInstance>();
                    var chunkSources = new List<MeshRenderer>();
                    int chunkVerts = 0;

                    void FlushChunk()
                    {
                        if (chunk.Count == 0) return;
                        var combined = new Mesh();
                        combined.indexFormat = chunkVerts > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                        combined.CombineMeshes(chunk.ToArray(), mergeSubMeshes: true, useMatrices: true, hasLightmapData: false);
                        combined.RecalculateBounds();

                        string safeMat = Sanitize(kv.Key.mat.name);
                        string meshPath = $"{BatchedMeshDir}/{r.floorTag}_Batch_{batchMeshIdx:D2}_{safeMat}.asset";
                        if (File.Exists(meshPath)) AssetDatabase.DeleteAsset(meshPath);
                        AssetDatabase.CreateAsset(combined, meshPath);

                        var go = new GameObject($"Batch_{batchMeshIdx:D2}_{safeMat}");
                        go.transform.SetParent(batchRoot, false);
                        var bmf = go.AddComponent<MeshFilter>();
                        bmf.sharedMesh = combined;
                        var bmr = go.AddComponent<MeshRenderer>();
                        bmr.sharedMaterial = kv.Key.mat;
                        bmr.shadowCastingMode = kv.Key.shad;
                        bmr.receiveShadows = true;

                        foreach (var src in chunkSources)
                        {
                            src.enabled = false;
                            batchedSourceCount++;
                        }

                        batchMeshIdx++;
                        chunk.Clear();
                        chunkSources.Clear();
                        chunkVerts = 0;
                    }

                    foreach (var src in list)
                    {
                        var mf = src.GetComponent<MeshFilter>();
                        int vc = mf.sharedMesh.vertexCount;
                        if (chunkVerts + vc > 58000 && chunk.Count > 0)
                            FlushChunk();

                        chunk.Add(new CombineInstance
                        {
                            mesh = mf.sharedMesh,
                            transform = rootWorldToLocal * src.transform.localToWorldMatrix
                        });
                        chunkSources.Add(src);
                        chunkVerts += vc;
                    }
                    FlushChunk();
                }

                // 5) Budget URP Shadow Atlas Resolution Tiers (0=Low 256px for <=5.5m LEDs/EXITs, 1=Med 512px for <=15m room/moonlight spots)
                int loLights = 0, medLights = 0, hiLights = 0;
                foreach (var l in root.GetComponentsInChildren<Light>(true))
                {
                    if (l.GetComponent<AccentFillLight>() != null || l.shadows == LightShadows.None) continue;
                    var urp = l.GetComponent<UniversalAdditionalLightData>();
                    if (urp == null) continue;
                    int tierVal = l.range <= 5.5f ? 0 : (l.range <= 15f ? 1 : 2);
                    if (tierVal == 0) loLights++;
                    else if (tierVal == 1) medLights++;
                    else hiLights++;

                    if (l.type != LightType.Directional)
                    {
                        var lso = new SerializedObject(urp);
                        var tp = lso.FindProperty("m_AdditionalLightsShadowResolutionTier");
                        if (tp != null)
                        {
                            tp.intValue = tierVal;
                            lso.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }
                }

                // 6) Attach & Configure FloorGraphicsTierProfile (Low Matte vs Recommended Real-Time PBR)
                var prof = root.GetComponent<FloorGraphicsTierProfile>() ?? root.AddComponent<FloorGraphicsTierProfile>();
                prof.overrideAmbientOnHighTiers = true;
                prof.lowAmbientSky = r.lowSky; prof.lowAmbientEquator = r.lowEq; prof.lowAmbientGround = r.lowGnd;
                prof.recAmbientSky = r.recSky; prof.recAmbientEquator = r.recEq; prof.recAmbientGround = r.recGnd;
                prof.highTierSmoothnessBoost = r.smoothBoost;
                prof.minReflectiveSmoothness = r.minReflectiveSmooth;
                prof.lowTierMaxSmoothness = 0.12f;
                prof.dampenFakePlasterEmissionOnHighTiers = false;

                var oldExtras = root.transform.Find("GraphicsTierExtras");
                if (oldExtras != null) Object.DestroyImmediate(oldExtras.gameObject);

                var extras = new GameObject("GraphicsTierExtras").transform;
                extras.SetParent(root.transform, false);

                // Single seamless full-floor 512px Box-Projected Reflection Probe (Patch #9 Rule #1: ZERO probe seams!)
                var rpGo = new GameObject($"TierRP_{r.floorTag}_Full");
                rpGo.transform.SetParent(extras, false);
                rpGo.transform.localPosition = r.probeOrigin;
                var rp = rpGo.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Realtime;
                rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
                rp.resolution = 512;
                rp.importance = 2;
                rp.boxProjection = true;
                rp.center = r.probeBoxCenter - r.probeOrigin;
                rp.size = r.probeSize;
                rp.hdr = true;
                rp.intensity = r.probeIntensity;
                rp.backgroundColor = r.probeBg;
                rp.clearFlags = ReflectionProbeClearFlags.SolidColor;

                // Per-Floor ACES Post-Processing Volume (Recommended only; off on Low) — persisted sub-assets!
                string vpPath = $"{PostProfileDir}/PostProfile_{r.floorTag}.asset";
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
                var bl = AddComp<Bloom>(); bl.threshold.Override(1.08f); bl.intensity.Override(r.postBloom); bl.scatter.Override(0.65f);
                var ca = AddComp<ColorAdjustments>(); ca.postExposure.Override(r.postExposure); ca.contrast.Override(r.postContrast); ca.saturation.Override(r.postSaturation);
                var wb = AddComp<WhiteBalance>(); wb.temperature.Override(r.postTemp);
                var vg = AddComp<Vignette>(); vg.intensity.Override(r.postVignette); vg.smoothness.Override(0.48f);
                EditorUtility.SetDirty(vp);

                var vGo = new GameObject("TierPostVolume");
                vGo.transform.SetParent(extras, false);
                var vol = vGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 28f;
                vol.sharedProfile = vp;

                int afterEnabledMrs = root.GetComponentsInChildren<MeshRenderer>(false).Count(m => m.enabled && m.gameObject.activeInHierarchy);
                int afterShadows = root.GetComponentsInChildren<MeshRenderer>(false).Count(m => m.enabled && m.gameObject.activeInHierarchy && m.shadowCastingMode != ShadowCastingMode.Off);

                PrefabUtility.SaveAsPrefabAsset(root, r.prefabPath);

                Debug.Log($"[Act1PerfUpgrade] {r.floorTag} | EnabledMRs: {beforeEnabledMrs} -> {afterEnabledMrs} (batched {batchedSourceCount} into {batchMeshIdx} meshes) | ShadowCasters: {beforeShadows} -> {afterShadows} (pruned {prunedShadows}) | LightRes(Hi/Med/Lo)={hiLights}/{medLights}/{loLights}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool IsStructuralName(string n)
        {
            if (n.EndsWith("_Baseboard") || n.EndsWith("_Crown") || n.StartsWith("ColumnBase") || n.StartsWith("ColumnStripe") || n.StartsWith("ArchTrim")) return false;
            return n.StartsWith("Wall_") || n.StartsWith("Header_") || n.StartsWith("FloorSlab") || n.StartsWith("CeilingSlab") ||
                   n.EndsWith("_Sill") || n.EndsWith("_Header") || n == "DoorLeaf" || n == "StairDoor" ||
                   n == "Frame_L" || n == "Frame_R" || n == "Frame_Top" || n.StartsWith("StairFrame_") ||
                   n.StartsWith("Atrium") || n.StartsWith("Column") || n.StartsWith("Col_") || n.StartsWith("ElevPocket");
        }

        private static bool IsBatchCandidateName(string n)
        {
            return n.StartsWith("MountRod") || n.StartsWith("ColumnBase") || n.StartsWith("ColumnStripe") ||
                   n.StartsWith("ArchTrim") || n.EndsWith("_Baseboard") || n.EndsWith("_Crown");
        }

        private static bool IsDynamicHierarchy(MeshRenderer mr)
        {
            if (mr.GetComponentInParent<LightSwitch>() != null) return true;
            if (mr.GetComponentInParent<DoorController>() != null) return true;
            if (mr.GetComponentInParent<LightZone>() != null) return true;
            if (mr.GetComponentInParent<FogVent>() != null) return true;
            if (mr.GetComponentInParent<ExitSignController>() != null) return true;
            if (mr.GetComponentInParent<LockedDoorInteractable>() != null) return true;
            if (mr.GetComponentInParent<DynamicReturnProp>() != null) return true;
            if (mr.GetComponents<MonoBehaviour>().Length > 0) return true;
            string low = mr.gameObject.name.ToLowerInvariant();
            if (low.Contains("glass") || low.Contains("window") || low.Contains("switch") || low.Contains("door") || low.Contains("atrium")) return true;
            return false;
        }

        private static string Sanitize(string s)
        {
            var chars = s.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray();
            return chars.Length > 0 ? new string(chars) : "Mat";
        }
    }
}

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
    /// across ALL 6 Act 4 floors (Floor 14 - Floor 19):
    ///   1. Combines static non-structural decorative visuals (Rail*, Deco*, PendantRod*, HighBayHood*, Planter*,
    ///      GuideFloorRing*, readable KenneyTower*) by (Material, ShadowCastingMode) into clean combined Mesh assets
    ///      while keeping 100% of Colliders untouched on their original GameObjects.
    ///   2. Prunes unnecessary shadow casters on non-structural no-collider railings, distant skyline towers,
    ///      and tiny decorative props (< 1.0m) without touching any structural light-blocking geometry.
    ///   3. Tunes shadow atlas resolutions per light range (Low 256px for <=2.5m switch LEDs, Med 512px for <=14m,
    ///      High 1024px for >14m) so Floor 17 (20 lights) & Floor 18 (16 lights) never thrash the 4096 atlas.
    ///   4. Enables GPU Instancing on 100% of Act 4 materials.
    ///   5. Attaches FloorGraphicsTierProfile + per-zone 512px Reflection Probes + per-floor Post-Processing
    ///      (plus short-range industrial AccentFillLights on indoor F17/F18) for clean Low vs Recommended scaling.
    /// </summary>
    public static class Act4PerformanceAndTierBuilder
    {
        private const string BatchedMeshDir = "Assets/_Project/Meshes/Act4_Batched";
        private const string PostProfileDir = "Assets/_Project/Settings/FloorPostProfiles";

        private struct Act4Recipe
        {
            public string floorTag;
            public string prefabPath;
            public bool isOutdoor;
            public Color lowSky, lowEq, lowGnd;
            public Color recSky, recEq, recGnd;
            public float smoothBoost;
            public float postExposure, postContrast, postSaturation, postBloom, postVignette, postTemp;
            public (string name, Vector3 pos, Color col, float intensity, float range)[] bounces;
            public (string name, Vector3 pos, Vector3 size, Color bg)[] probes;
        }

        private static Act4Recipe[] GetAct4Recipes() => new[]
        {
            // Floor 14 — Outdoor Daylight Skybridge Reveal
            new Act4Recipe
            {
                floorTag = "Floor_14",
                prefabPath = "Assets/_Project/Prefabs/Floors/Floor_14.prefab",
                isOutdoor = true,
                smoothBoost = 1.32f,
                postExposure = 0.04f, postContrast = 8f, postSaturation = 4f, postBloom = 0.34f, postVignette = 0.14f, postTemp = 2f,
                bounces = null,
                probes = new[]
                {
                    ("TierRP_F14_Bridge", new Vector3(12f, 3.0f, -6f), new Vector3(68f, 16f, 44f), new Color(0.68f, 0.72f, 0.75f)),
                }
            },
            // Floor 15 — Outdoor Dusk Scaffolding & Crane
            new Act4Recipe
            {
                floorTag = "Floor_15",
                prefabPath = "Assets/_Project/Prefabs/Floors/Floor_15.prefab",
                isOutdoor = true,
                smoothBoost = 1.38f,
                postExposure = 0.06f, postContrast = 11f, postSaturation = 6f, postBloom = 0.38f, postVignette = 0.18f, postTemp = -3f,
                bounces = null,
                probes = new[]
                {
                    ("TierRP_F15_Deck", new Vector3(14f, 3.5f, 4f), new Vector3(72f, 18f, 56f), new Color(0.20f, 0.18f, 0.23f)),
                }
            },
            // Floor 16 — Outdoor Night Observatory & Rooftop
            new Act4Recipe
            {
                floorTag = "Floor_16",
                prefabPath = "Assets/_Project/Prefabs/Floors/Floor_16.prefab",
                isOutdoor = true,
                smoothBoost = 1.42f,
                postExposure = 0.08f, postContrast = 13f, postSaturation = 5f, postBloom = 0.42f, postVignette = 0.22f, postTemp = -6f,
                bounces = null,
                probes = new[]
                {
                    ("TierRP_F16_Obs", new Vector3(14f, 3.2f, 4f), new Vector3(72f, 18f, 58f), new Color(0.09f, 0.14f, 0.22f)),
                }
            },
            // Floor 17 — Indoor Industrial Turbine / Machinery Hall (Fog Floor)
            new Act4Recipe
            {
                floorTag = "Floor_17",
                prefabPath = "Assets/_Project/Prefabs/Floors/Floor_17.prefab",
                isOutdoor = false,
                lowSky  = new Color(0.62f, 0.69f, 0.76f), lowEq  = new Color(0.50f, 0.56f, 0.62f), lowGnd  = new Color(0.34f, 0.38f, 0.42f),
                recSky  = new Color(0.56f, 0.63f, 0.70f), recEq  = new Color(0.44f, 0.50f, 0.56f), recGnd  = new Color(0.28f, 0.32f, 0.36f),
                smoothBoost = 1.12f,
                postExposure = 0.14f, postContrast = 10f, postSaturation = 4f, postBloom = 0.34f, postVignette = 0.16f, postTemp = -2f,
                // Keep only gentle high-center hall ceiling bounces well clear of steel columns & machines;
                // under-catwalk illumination now comes from physical bulkhead strip lamps with zero-leak downward Spots.
                bounces = new[]
                {
                    ("Bounce_F17_WestEntry",  new Vector3(-4f, 10.5f, -2.0f), new Color(0.95f, 0.88f, 0.76f), 14f, 16f),
                    ("Bounce_F17_Bay1",       new Vector3(12f, 10.5f, -2.0f), new Color(0.76f, 0.85f, 0.94f), 16f, 16f),
                    ("Bounce_F17_Bay2",       new Vector3(34f, 10.5f, -2.0f), new Color(0.76f, 0.85f, 0.94f), 16f, 16f),
                    ("Bounce_F17_Bay3",       new Vector3(54f, 10.5f, -2.0f), new Color(0.76f, 0.85f, 0.94f), 14f, 16f),
                },
                // Single seamless full-hall Box-Projected Reflection Probe (X=-14.1..70.1, Y=0..18, Z=-18.1..20.1)
                // so the 77m metallic FloorSlab_CatwalkN never crosses a probe boundary creating a black rectangle!
                probes = new[]
                {
                    ("TierRP_F17_Hall", new Vector3(28.0f, 9.0f, 1.0f), new Vector3(84.2f, 18.2f, 38.2f), new Color(0.28f, 0.33f, 0.38f)),
                }
            },
            // Floor 18 — Indoor Outer Lobby / Golden-Hour Glass Atrium (Fog Floor)
            new Act4Recipe
            {
                floorTag = "Floor_18",
                prefabPath = "Assets/_Project/Prefabs/Floors/Floor_18.prefab",
                isOutdoor = false,
                lowSky  = new Color(0.88f, 0.76f, 0.62f), lowEq  = new Color(0.72f, 0.61f, 0.49f), lowGnd  = new Color(0.50f, 0.42f, 0.35f),
                recSky  = new Color(0.84f, 0.72f, 0.56f), recEq  = new Color(0.68f, 0.57f, 0.45f), recGnd  = new Color(0.46f, 0.38f, 0.30f),
                smoothBoost = 1.32f,
                postExposure = 0.14f, postContrast = 9f, postSaturation = 6f, postBloom = 0.34f, postVignette = 0.14f, postTemp = 5f,
                bounces = new[]
                {
                    ("Bounce_F18_Lobby",     new Vector3(-4f, 8.8f,  1.0f), new Color(0.96f, 0.85f, 0.68f), 24f, 16f),
                    ("Bounce_F18_AtriumW",   new Vector3(12f, 9.2f,  1.0f), new Color(0.98f, 0.86f, 0.66f), 28f, 16f),
                    ("Bounce_F18_AtriumMid", new Vector3(30f, 9.2f,  1.0f), new Color(0.98f, 0.86f, 0.66f), 28f, 16f),
                    ("Bounce_F18_AtriumE",   new Vector3(49f, 9.2f,  1.0f), new Color(1.00f, 0.85f, 0.62f), 32f, 16f),
                    ("Bounce_F18_WinS",      new Vector3(68f, 7.2f, -7.5f), new Color(1.00f, 0.82f, 0.54f), 34f, 16f),
                    ("Bounce_F18_WinC",      new Vector3(68f, 7.2f,  1.0f), new Color(1.00f, 0.82f, 0.54f), 36f, 16f),
                    ("Bounce_F18_WinN",      new Vector3(68f, 7.2f,  9.5f), new Color(1.00f, 0.82f, 0.54f), 34f, 16f),
                },
                probes = new[]
                {
                    ("TierRP_F18_Main", new Vector3(30f, 4.5f, 1f), new Vector3(84f, 12f, 36f), new Color(0.54f, 0.46f, 0.36f)),
                }
            },
            // Floor 19 — Outdoor Helipad & Bridge Climax
            new Act4Recipe
            {
                floorTag = "Floor_19",
                prefabPath = "Assets/_Project/Prefabs/Floors/Floor_19.prefab",
                isOutdoor = true,
                smoothBoost = 1.40f,
                postExposure = 0.06f, postContrast = 12f, postSaturation = 6f, postBloom = 0.42f, postVignette = 0.20f, postTemp = -2f,
                bounces = null,
                probes = new[]
                {
                    ("TierRP_F19_Helipad", new Vector3(16f, 3.2f, 0f), new Vector3(76f, 18f, 60f), new Color(0.18f, 0.17f, 0.22f)),
                }
            },
        };

        [MenuItem("All of the Lights/Graphics Tiers/Optimize Performance & Upgrade ALL Act 4 Floors (F14-F19)")]
        public static void OptimizeAndUpgradeAllAct4()
        {
            // Ensure finalized Low & Recommended URP assets exist (and Best is removed)
            GraphicsTierPipelineBuilder.BuildAllTiers();

            Directory.CreateDirectory(BatchedMeshDir);
            Directory.CreateDirectory(PostProfileDir);

            var recipes = GetAct4Recipes();
            int totalInstancedMats = 0;

            foreach (var r in recipes)
                OptimizeSingleAct4Floor(r, ref totalInstancedMats);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Act4PerfUpgrade] COMPLETE! Optimized all 6 Act 4 floors (F14-F19) + enabled GPU Instancing on {totalInstancedMats} material references.");
        }

        private static void OptimizeSingleAct4Floor(Act4Recipe r, ref int instancedMatCount)
        {
            if (!File.Exists(r.prefabPath))
            {
                Debug.LogWarning($"[Act4PerfUpgrade] Missing prefab: {r.prefabPath}");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(r.prefabPath);
            try
            {
                // Make repeated runs 100% idempotent: remove previous batched visuals & re-enable ONLY ACTIVE original renderers!
                var oldBatched = root.transform.Find("Environment_BatchedVisuals");
                if (oldBatched != null) Object.DestroyImmediate(oldBatched.gameObject);

                bool hasKenneySkyline = root.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("KenneyTower"));

                foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    // CRITICAL: On floors using new 3D KenneyTower skyline, keep ALL legacy Deco_City* box towers permanently OFF!
                    if (hasKenneySkyline && mr.gameObject.name.StartsWith("Deco_City"))
                    {
                        mr.enabled = false;
                        mr.gameObject.SetActive(false);
                        continue;
                    }
                    if (!mr.gameObject.activeInHierarchy) continue;
                    if (!mr.enabled && (IsBatchCandidateName(mr.gameObject.name) || (!hasKenneySkyline && mr.gameObject.name.StartsWith("Deco_City"))))
                        mr.enabled = true;
                }

                int beforeEnabledMrs = root.GetComponentsInChildren<MeshRenderer>(false).Count(m => m.enabled && m.gameObject.activeInHierarchy);
                int beforeShadows = root.GetComponentsInChildren<MeshRenderer>(false).Count(m => m.enabled && m.gameObject.activeInHierarchy && m.shadowCastingMode != ShadowCastingMode.Off);

                // 1) Enable GPU Instancing on all materials + prune unnecessary shadow casters on ACTIVE non-structural visuals!
                var touchedMats = new HashSet<Material>();
                int prunedShadows = 0;
                var combineGroups = new Dictionary<(Material mat, ShadowCastingMode shad), List<MeshRenderer>>();

                foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                    if (mr.gameObject.name.StartsWith("Deco_City")) continue;

                    // Enable GPU Instancing on every referenced material
                    foreach (var mat in mr.sharedMaterials)
                    {
                        if (mat != null && touchedMats.Add(mat) && !mat.enableInstancing && AssetDatabase.Contains(mat))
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

                    // Prune redundant shadow casters on pure decorative / distant skyline / no-collider railings (ZERO light leaks!)
                    if (!isStructural && !isDynamic && mr.shadowCastingMode != ShadowCastingMode.Off)
                    {
                        bool isDistantSkyline = nm.StartsWith("KenneyTower") || nm.Contains("Skyline") || nm.Contains("Distant");
                        bool isNonStructuralRail = nm.StartsWith("Rail") && !hasCol;
                        bool isTinyDeco = !hasCol && (nm.StartsWith("Deco") || nm.StartsWith("PendantRod") || nm.StartsWith("GuideFloorRing") || nm.StartsWith("Fixture")) &&
                                          mr.bounds.size.magnitude < 2.2f;

                        if (isDistantSkyline || isNonStructuralRail || isTinyDeco)
                        {
                            mr.shadowCastingMode = ShadowCastingMode.Off;
                            prunedShadows++;
                        }
                    }

                    // Collect pure static visual candidates for material-grouped mesh batching!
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

                // 2) Build combined static visual meshes per (Material, ShadowCastingMode) — preserving 100% of Colliders in place!
                var batchRoot = new GameObject("Environment_BatchedVisuals").transform;
                batchRoot.SetParent(root.transform, false);
                Matrix4x4 rootWorldToLocal = root.transform.worldToLocalMatrix;

                int batchedSourceCount = 0;
                int batchMeshIdx = 0;

                foreach (var kv in combineGroups)
                {
                    var list = kv.Value;
                    if (list.Count < 3) continue; // Only combine groups of 3+ identical-material renderers

                    // Split into chunks under 60,000 vertices (UInt16 safe, zero index overflow)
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

                // 3) Optimize URP Shadow Atlas Resolution Tiers on all lights in this Act 4 floor (0=Low 256px, 1=Med 512px, 2=High 1024px)!
                int loLights = 0, medLights = 0, hiLights = 0;
                foreach (var l in root.GetComponentsInChildren<Light>(true))
                {
                    if (l.GetComponent<AccentFillLight>() != null || l.shadows == LightShadows.None) continue;
                    var urp = l.GetComponent<UniversalAdditionalLightData>();
                    if (urp == null) continue;
                    int tierVal = l.range <= 2.5f ? 0 : (l.range <= 15f ? 1 : 2);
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

                // 4) Attach & Configure FloorGraphicsTierProfile (Low = Matte / Highest FPS, Recommended = Real-Time PBR)
                var prof = root.GetComponent<FloorGraphicsTierProfile>() ?? root.AddComponent<FloorGraphicsTierProfile>();
                prof.overrideAmbientOnHighTiers = !r.isOutdoor; // Outdoor floors let OutdoorDistanceFogController drive Day/Dusk/Night sky+fog!
                if (!r.isOutdoor)
                {
                    prof.lowAmbientSky = r.lowSky; prof.lowAmbientEquator = r.lowEq; prof.lowAmbientGround = r.lowGnd;
                    prof.recAmbientSky = r.recSky; prof.recAmbientEquator = r.recEq; prof.recAmbientGround = r.recGnd;
                }
                prof.highTierSmoothnessBoost = r.smoothBoost;
                prof.lowTierMaxSmoothness = 0.16f;
                prof.dampenFakePlasterEmissionOnHighTiers = false;

                var oldExtras = root.transform.Find("GraphicsTierExtras");
                if (oldExtras != null) Object.DestroyImmediate(oldExtras.gameObject);

                var extras = new GameObject("GraphicsTierExtras").transform;
                extras.SetParent(root.transform, false);

                // Approved short-range AccentFillLights (indoor F17 & F18 only — active on Recommended, off on Low)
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
                        var afl = lGo.AddComponent<AccentFillLight>();
                        afl.minTier = GraphicsQualityTier.Recommended;
                        afl.turnOffOnFloorDark = !r.isOutdoor;
                    }
                }

                // Per-zone 512px Box-Projected Reflection Probes (Recommended only; off on Low)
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
                        rp.intensity = r.isOutdoor ? 0.65f : 0.72f;
                        rp.backgroundColor = p.bg;
                        rp.clearFlags = ReflectionProbeClearFlags.SolidColor;
                    }
                }

                // Per-Floor Post-Processing Volume (Recommended only; off on Low) — persist VolumeComponents as real sub-assets!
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
                var bl = AddComp<Bloom>(); bl.threshold.Override(1.06f); bl.intensity.Override(r.postBloom); bl.scatter.Override(0.68f);
                var ca = AddComp<ColorAdjustments>(); ca.postExposure.Override(r.postExposure); ca.contrast.Override(r.postContrast); ca.saturation.Override(r.postSaturation);
                var wb = AddComp<WhiteBalance>(); wb.temperature.Override(r.postTemp);
                var vg = AddComp<Vignette>(); vg.intensity.Override(r.postVignette); vg.smoothness.Override(0.45f);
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

                Debug.Log($"[Act4PerfUpgrade] {r.floorTag} | EnabledMRs: {beforeEnabledMrs} -> {afterEnabledMrs} (batched {batchedSourceCount} into {batchMeshIdx} meshes) | ShadowCasters: {beforeShadows} -> {afterShadows} (pruned {prunedShadows}) | LightRes(Hi/Med/Lo)={hiLights}/{medLights}/{loLights}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool IsStructuralName(string n)
        {
            return n.StartsWith("Wall_") || n.StartsWith("Header_") || n.StartsWith("FloorSlab") || n.StartsWith("CeilingSlab") ||
                   n.EndsWith("_Sill") || n.EndsWith("_Header") || n == "DoorLeaf" || n == "StairDoor" ||
                   n == "Frame_L" || n == "Frame_R" || n == "Frame_Top" || n.StartsWith("StairFrame_") ||
                   n.StartsWith("Bridge") || n.StartsWith("Pier") || n.StartsWith("Col_") || n.StartsWith("ElevPocket");
        }

        private static bool IsBatchCandidateName(string n)
        {
            if (n.StartsWith("Deco_City") || n.StartsWith("Deco_Sun")) return false; // Never batch legacy skyline boxes or transparent sun glow!
            return n.StartsWith("Rail") || n.StartsWith("Deco") || n.StartsWith("KenneyTower") ||
                   n.StartsWith("PendantRod") || n.StartsWith("HighBayHood") || n.StartsWith("Planter") ||
                   n.StartsWith("GuideFloorRing") || n.StartsWith("TurbinePipeTop");
        }

        private static bool IsDynamicHierarchy(MeshRenderer mr)
        {
            if (mr.GetComponentInParent<LightSwitch>() != null) return true;
            if (mr.GetComponentInParent<DoorController>() != null) return true;
            if (mr.GetComponentInParent<LightZone>() != null) return true;
            if (mr.GetComponentInParent<FogVent>() != null) return true;
            if (mr.GetComponentInParent<ExitSignController>() != null) return true;
            if (mr.GetComponents<MonoBehaviour>().Length > 0) return true;
            // Also preserve any emissive lamp/sign/glass panes individually
            string low = mr.gameObject.name.ToLowerInvariant();
            if (low.Contains("glass") || low.Contains("switch") || low.Contains("door") || low.Contains("crane")) return true;
            return false;
        }

        private static string Sanitize(string s)
        {
            var chars = s.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray();
            return chars.Length > 0 ? new string(chars) : "Mat";
        }
    }
}

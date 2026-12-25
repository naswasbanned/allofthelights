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
    /// Fixes Act 4 lighting consistency & Outer Lobby (Floor 18) skyline + sun:
    ///   1. Replaces Floor_18's legacy Deco_City* box towers with the retextured 3D Kenney commercial skyscraper kit
    ///      (warm golden-hour facade materials derived from Mat_Skyline_Facade001/006/015_Day, open scenic vista east!).
    ///   2. Replaces the flat opaque beige Deco_SunDisc sphere (which overlapped towers!) with a soft atmospheric
    ///      radial sun-glow quad sitting far out on the SkyDome horizon BEHIND & ABOVE every skyscraper.
    ///   3. Re-aims Floor_18 GoldenShaft_01 logically downward along the exact sun -> window vector.
    ///   4. Balances Floor_17 (Turbine Hall) & Floor_18 (Outer Lobby) ceiling spot intensities/angles so no pitch-black
    ///      cutoffs appear on pillars, beams, or catwalk undersides.
    /// </summary>
    public static class Act4LightingSkylinePolish
    {
        private const string KenneyMeshDir = "Assets/_Project/ThirdParty/Tier1_Skyline/Kenney_Retextured/Meshes";
        private const string KenneyMatDir  = "Assets/_Project/ThirdParty/Tier1_Skyline/Kenney_Retextured/Materials";
        private const string TexDir        = "Assets/_Project/Textures/Act4";
        private const string MatDir        = "Assets/_Project/Materials";

        [MenuItem("All of the Lights/Polish/Fix Act 4 Lighting Consistency & Outer Lobby Skyline + Sun")]
        public static void Run()
        {
            var sunGlowMat = CreateOrUpdateSunGlowMaterial(out _);
            var goldenMats = CreateGoldenSkylineMaterials();

            PolishFloor18SkylineSunAndLights(sunGlowMat, goldenMats);
            PolishFloor17Lights();
            PolishOutdoorSunDiscs(sunGlowMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Re-run Act 4 optimizer so the new Floor_18 KenneyTower meshes are cleanly batched, instanced & wired
            // with the updated balanced Floor_17/18 ambient + 8/7 AccentFillLights!
            Act4PerformanceAndTierBuilder.OptimizeAndUpgradeAllAct4();

            Debug.Log("[ACT4_POLISH] COMPLETE! Floor 18 skyline upgraded to 3D Kenney towers, sun glow fixed behind horizon, F17/F18 lighting balanced.");
        }

        private static Material CreateOrUpdateSunGlowMaterial(out Texture2D tex)
        {
            Directory.CreateDirectory(TexDir);
            string texPath = $"{TexDir}/Tex_Act4_SunGlow.png";

            int sz = 256;
            tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float half = (sz - 1) * 0.5f;
            var pixels = new Color32[sz * sz];

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    // Crisp bright solar disc core + wide soft exponential atmospheric corona!
                    float core = 1f - Mathf.SmoothStep(0.08f, 0.16f, r);
                    float innerHalo = Mathf.Exp(-r * r * 14f) * 0.72f;
                    float outerHalo = Mathf.Exp(-r * r * 3.8f) * 0.32f;
                    float edgeFade = 1f - Mathf.SmoothStep(0.82f, 1.0f, r);

                    float a = Mathf.Clamp01((core + innerHalo + outerHalo) * edgeFade);
                    Color c = Color.Lerp(new Color(1.0f, 0.76f, 0.44f), new Color(1.0f, 0.98f, 0.90f), Mathf.Clamp01(core + innerHalo * 0.55f));
                    pixels[y * sz + x] = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255f),
                        (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);

            var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }

            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            string matPath = $"{MatDir}/Mat_Act4_SunGlow.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(unlit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = unlit;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(1.0f, 0.95f, 0.85f, 1.0f));
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetFloat("_Cull", 0f);    // Off (double-sided)
            mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.One); // Soft additive glow!
            mat.renderQueue = (int)RenderQueue.Transparent - 10;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material[] CreateGoldenSkylineMaterials()
        {
            string[] srcNames = { "Mat_Skyline_Facade001", "Mat_Skyline_Facade006", "Mat_Skyline_Facade015_Day" };
            var tints = new[]
            {
                new Color(0.96f, 0.88f, 0.78f, 1f),
                new Color(0.92f, 0.82f, 0.72f, 1f),
                new Color(0.98f, 0.88f, 0.74f, 1f),
            };
            var list = new List<Material>();
            for (int i = 0; i < srcNames.Length; i++)
            {
                string srcPath = $"{KenneyMatDir}/{srcNames[i]}.mat";
                string dstPath = $"{KenneyMatDir}/{srcNames[i]}_Golden.mat";
                var src = AssetDatabase.LoadAssetAtPath<Material>(srcPath);
                if (src == null) continue;

                var dst = AssetDatabase.LoadAssetAtPath<Material>(dstPath);
                if (dst == null)
                {
                    dst = new Material(src);
                    AssetDatabase.CreateAsset(dst, dstPath);
                }
                else
                {
                    dst.CopyPropertiesFromMaterial(src);
                }
                dst.SetColor("_BaseColor", tints[i]);
                dst.SetFloat("_Smoothness", 0.16f);
                dst.SetFloat("_Metallic", 0.18f);
                dst.EnableKeyword("_EMISSION");
                dst.SetColor("_EmissionColor", new Color(0.14f, 0.11f, 0.08f)); // Subtle golden atmospheric bounce so skyscrapers aren't muddy silhouettes!
                dst.enableInstancing = true;
                EditorUtility.SetDirty(dst);
                list.Add(dst);
            }
            return list.ToArray();
        }

        private static void PolishFloor18SkylineSunAndLights(Material sunGlowMat, Material[] goldenMats)
        {
            string path = "Assets/_Project/Prefabs/Floors/Floor_18.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                // 1) Permanently hide ALL legacy Deco_City* box towers/crowns/spires/beacons on Floor_18!
                int hiddenLegacy = 0;
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name.StartsWith("Deco_City"))
                    {
                        var mr = tr.GetComponent<MeshRenderer>();
                        if (mr != null) mr.enabled = false;
                        tr.gameObject.SetActive(false);
                        hiddenLegacy++;
                    }
                    else if (tr.name == "Deco_SunDisc" || tr.name == "Deco_SunGlowBillboard")
                    {
                        Object.DestroyImmediate(tr.gameObject);
                    }
                }

                // Expand SkyDome cleanly so ALL 3D Kenney skyscrapers sit comfortably INSIDE the dome!
                Vector3 center = new Vector3(32f, 0f, 1f);
                float domeR = 205f;
                var dome = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Deco_SkyDome");
                if (dome != null)
                {
                    dome.position = center + new Vector3(0f, -26f, 0f);
                    dome.localScale = Vector3.one * domeR;
                }

                // 2) Spawn 3D Retextured Kenney Skyscraper Skyline (same kit as F14/F15/F16/F19!)
                var oldKit = root.transform.Find("Environment/KenneySkyline_F18");
                if (oldKit != null) Object.DestroyImmediate(oldKit.gameObject);

                var env = root.transform.Find("Environment") ?? root.transform;
                var skyRoot = new GameObject("KenneySkyline_F18").transform;
                skyRoot.SetParent(env, false);

                string[] meshNames =
                {
                    "Baked_building-skyscraper-a",
                    "Baked_building-skyscraper-b",
                    "Baked_building-skyscraper-c",
                    "Baked_building-skyscraper-d",
                    "Baked_building-skyscraper-e",
                    "Baked_building-j",
                    "Baked_building-k",
                    "Baked_building-l",
                    "Baked_building-n",
                };
                var meshes = meshNames
                    .Select(n => AssetDatabase.LoadAssetAtPath<Mesh>($"{KenneyMeshDir}/{n}.asset"))
                    .Where(m => m != null)
                    .ToArray();

                var rng = new System.Random(1818);
                int spawned = 0;

                // Focus rich downtown cluster across the full East panorama (-95°..+95°) + wrap around N/S/W!
                int totalSlots = 28;
                for (int i = 0; i < totalSlots; i++)
                {
                    float angle = (i / (float)totalSlots) * Mathf.PI * 2f;
                    // Keep a clean scenic golden-hour corridor straight East (angle ≈ 0°) so the sun sits cleanly between towers!
                    float normDeg = Mathf.DeltaAngle(0f, angle * Mathf.Rad2Deg);
                    if (Mathf.Abs(normDeg) < 9.5f) continue;

                    bool isFar = (i % 2 == 1);
                    float dist = isFar ? (116f + (float)rng.NextDouble() * 24f) : (78f + (float)rng.NextDouble() * 18f);
                    float x = center.x + Mathf.Cos(angle) * dist;
                    float z = center.z + Mathf.Sin(angle) * dist;

                    var mesh = meshes[rng.Next(meshes.Length)];
                    var mat = goldenMats.Length > 0 ? goldenMats[rng.Next(goldenMats.Length)] : null;
                    if (mesh == null || mat == null) continue;

                    var go = new GameObject($"KenneyTower_{spawned:D2}_{(isFar ? "Far" : "Near")}");
                    go.transform.SetParent(skyRoot, false);
                    go.transform.position = new Vector3(x, -56f, z);
                    go.transform.rotation = Quaternion.Euler(0f, rng.Next(4) * 90f, 0f);

                    float wScale = isFar ? (1.05f + (float)rng.NextDouble() * 0.25f) : (0.90f + (float)rng.NextDouble() * 0.25f);
                    // Keep towers framing the sun modestly tall so golden sun clearly rises above the horizon gap!
                    float hScale = Mathf.Abs(normDeg) < 25f
                        ? (0.72f + (float)rng.NextDouble() * 0.22f)
                        : (0.85f + (float)rng.NextDouble() * 0.42f);
                    go.transform.localScale = new Vector3(wScale, hScale, wScale);

                    var mf = go.AddComponent<MeshFilter>();
                    mf.sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    spawned++;
                }

                // 3) Add soft glowing Sun billboard far on the SkyDome horizon BEHIND all buildings (never overlaps towers!)
                var sunQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sunQuad.name = "Deco_SunGlowBillboard";
                sunQuad.transform.SetParent(env, false);
                Vector3 sunPos = center + new Vector3(domeR * 0.78f, 38f, 0f); // Safely inside SkyDome (160m vs 205m) AND well behind far skyline (140m) — zero clip edge!
                sunQuad.transform.position = sunPos;
                sunQuad.transform.LookAt(new Vector3(42f, 6f, 1f), Vector3.up); // Face straight back toward Lobby glass curtain wall
                sunQuad.transform.localScale = Vector3.one * 68f;
                var smr = sunQuad.GetComponent<MeshRenderer>();
                smr.sharedMaterial = sunGlowMat;
                smr.shadowCastingMode = ShadowCastingMode.Off;
                smr.receiveShadows = false;
                Object.DestroyImmediate(sunQuad.GetComponent<Collider>());

                // Also warm the CeilingSlab on Floor_18 slightly (Mat_T2_WornConcreteWarm) so ceiling beams don't read as cold dark steel against golden walls!
                var ceilTr = root.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(m => m.gameObject.name == "CeilingSlab");
                var warmMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_T2_WornConcreteWarm.mat")
                              ?? root.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(m => m.gameObject.name == "Wall_South")?.sharedMaterial;
                if (ceilTr != null && warmMat != null)
                    ceilTr.sharedMaterial = warmMat;

                // 4) Balance Floor_18 lights: natural golden sunlight shaft downward from window + soft warm ceiling spots!
                foreach (var l in root.GetComponentsInChildren<Light>(true))
                {
                    if (l.GetComponent<AccentFillLight>() != null) continue;

                    if (l.name == "GoldenShaft_01")
                    {
                        l.transform.position = new Vector3(76.5f, 10.6f, 1.0f);
                        l.transform.rotation = Quaternion.Euler(20f, 270f, 0f); // Natural downward golden-hour shaft matching sun elevation!
                        l.color = new Color(1.00f, 0.84f, 0.58f);
                        l.intensity = 76f;
                        l.range = 92f;
                        l.spotAngle = 92f;
                        l.innerSpotAngle = 38f;
                    }
                    else if (l.name.StartsWith("Light_"))
                    {
                        // Softer, wider, warmer ceiling fixtures that harmonize with the golden-hour atrium!
                        l.color = new Color(1.00f, 0.90f, 0.74f);
                        l.intensity = 86f;
                        l.range = 34f;
                        l.spotAngle = 154f;
                        l.innerSpotAngle = 46f;
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[ACT4_POLISH] Floor_18: hid {hiddenLegacy} legacy box towers, spawned {spawned} 3D Kenney golden skyscrapers, placed horizon SunGlow behind skyline, balanced lights!");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void PolishFloor17Lights()
        {
            string path = "Assets/_Project/Prefabs/Floors/Floor_17.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int adjusted = 0;
                foreach (var l in root.GetComponentsInChildren<Light>(true))
                {
                    if (l.GetComponent<AccentFillLight>() != null) continue;
                    if (l.name.StartsWith("Light_"))
                    {
                        // Soften ultra-harsh 240-intensity downward spots so they don't burn pools beside pitch-black walls
                        if (l.transform.position.y > 12f)
                        {
                            l.intensity = 155f;
                            l.range = 42f;
                            l.spotAngle = 156f;
                            l.innerSpotAngle = 52f;
                            adjusted++;
                        }
                        else
                        {
                            // Catwalk wall fixtures: slightly softer & wider for smoother gradient along the underside!
                            l.intensity = 58f;
                            l.range = 30f;
                            l.spotAngle = 148f;
                            l.innerSpotAngle = 48f;
                            adjusted++;
                        }
                    }
                    else if (l.name.StartsWith("DayShaft_F17_"))
                    {
                        l.intensity = 64f;
                        l.range = 48f;
                        l.spotAngle = 62f;
                        l.innerSpotAngle = 30f;
                        adjusted++;
                    }
                }

                // Rebuild physical under-catwalk bulkhead strip lamps (idempotent) so every pool of light
                // beneath FloorSlab_CatwalkN (Y_bottom=4.04m, Z=15..20m) has an obvious physical lamp source
                // centered mid-bay (4.5m clear of Deco_CatLeg columns at X=-4,5,14,23,32,41,50,59,68, Z=15.20).
                RebuildFloor17UnderCatwalkFixtures(root);

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[ACT4_POLISH] Floor_17: balanced {adjusted} hall & catwalk Spot lights + installed 4 physical under-catwalk strip bulkhead fixtures!");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("All of the Lights/Polish/Fix Floor 17 Catwalk Lights & Reflection Seam")]
        public static void RunFloor17Only()
        {
            PolishFloor17Lights();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Act4PerformanceAndTierBuilder.OptimizeAndUpgradeAllAct4();
            Debug.Log("[ACT4_POLISH] Floor_17-only polish complete!");
        }

        private static void RebuildFloor17UnderCatwalkFixtures(GameObject root)
        {
            var env = root.transform.Find("Environment") ?? root.transform;
            var oldGroup = env.Find("UnderCatwalkFixtures");
            if (oldGroup != null) Object.DestroyImmediate(oldGroup.gameObject);

            // Also clean any stale references inside Zone_Catwalk Mid before adding fresh ones
            LightZone catZone = root.GetComponentsInChildren<LightZone>(true)
                .FirstOrDefault(z => z.name == "Zone_Catwalk Mid");
            var zoneLightsList = new List<Light>();
            var zoneFixturesList = new List<Renderer>();
            SerializedObject zoneSo = null;
            SerializedProperty lightsProp = null;
            SerializedProperty fixturesProp = null;

            if (catZone != null)
            {
                zoneSo = new SerializedObject(catZone);
                lightsProp = zoneSo.FindProperty("zoneLights");
                fixturesProp = zoneSo.FindProperty("emissiveFixtures");

                if (lightsProp != null)
                {
                    for (int i = 0; i < lightsProp.arraySize; i++)
                    {
                        var l = lightsProp.GetArrayElementAtIndex(i).objectReferenceValue as Light;
                        if (l != null && !l.name.StartsWith("UnderCatwalkLight_"))
                            zoneLightsList.Add(l);
                    }
                }
                if (fixturesProp != null)
                {
                    for (int i = 0; i < fixturesProp.arraySize; i++)
                    {
                        var r = fixturesProp.GetArrayElementAtIndex(i).objectReferenceValue as Renderer;
                        if (r != null && !r.name.StartsWith("UnderCatwalkLens_"))
                            zoneFixturesList.Add(r);
                    }
                }
            }

            var housingMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Act4_FixtureHousing.mat");
            var lensMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Act4_FixtureLens.mat");

            var container = new GameObject("UnderCatwalkFixtures").transform;
            container.SetParent(env, false);

            // Exact mid-bay X coordinates between Deco_CatLeg columns (-4, 5, 14, 23, 32, 41, 50, 59, 68)
            // Z = 17.50m sits 2.30m behind the columns (Z=15.20m) and 2.38m clear of Wall_North (Z=19.88m).
            float[] bayXs = { 0.5f, 18.5f, 36.5f, 54.5f };
            Color coolWhite = new Color(0.80f, 0.89f, 0.96f);

            for (int i = 0; i < bayXs.Length; i++)
            {
                float x = bayXs[i];
                // Unscaled (1,1,1) anchor container for light & meshes (AGENTS.md Patch #1 rule #3)
                var unit = new GameObject($"UnderCatwalkLamp_{i}").transform;
                unit.SetParent(container, false);
                unit.position = new Vector3(x, 0f, 17.50f);

                // Industrial sheet-metal bulkhead housing flush under FloorSlab_CatwalkN (Y_bottom = 4.04m)
                var housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
                housing.name = $"UnderCatwalkHousing_{i}";
                housing.transform.SetParent(unit, false);
                housing.transform.localPosition = new Vector3(0f, 4.00f, 0f);
                housing.transform.localScale = new Vector3(2.20f, 0.08f, 0.30f);
                Object.DestroyImmediate(housing.GetComponent<Collider>());
                var hmr = housing.GetComponent<MeshRenderer>();
                if (housingMat != null) hmr.sharedMaterial = housingMat;
                hmr.shadowCastingMode = ShadowCastingMode.Off;
                hmr.receiveShadows = true;

                // Glowing cool-white diffuser strip
                var lens = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lens.name = $"UnderCatwalkLens_{i}";
                lens.transform.SetParent(unit, false);
                lens.transform.localPosition = new Vector3(0f, 3.945f, 0f);
                lens.transform.localScale = new Vector3(2.00f, 0.03f, 0.18f);
                Object.DestroyImmediate(lens.GetComponent<Collider>());
                var lmr = lens.GetComponent<MeshRenderer>();
                if (lensMat != null) lmr.sharedMaterial = lensMat;
                lmr.shadowCastingMode = ShadowCastingMode.Off;
                lmr.receiveShadows = false;

                // Unscaled downward zero-leak Spot light (never blocks itself, never creates column dot!)
                var lGo = new GameObject($"UnderCatwalkLight_{i}");
                lGo.transform.SetParent(unit, false);
                lGo.transform.localPosition = new Vector3(0f, 3.85f, 0f);
                lGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var light = lGo.AddComponent<Light>();
                LightingStandards.ApplyZeroLeakSpot(
                    light,
                    coolWhite,
                    intensity: 26f,
                    range: 20f,
                    spotAngle: 152f,
                    innerSpotAngle: 68f,
                    shadows: LightShadows.Soft,
                    resolutionTier: UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);

                zoneLightsList.Add(light);
                zoneFixturesList.Add(lmr);
            }

            if (zoneSo != null && lightsProp != null && fixturesProp != null)
            {
                lightsProp.arraySize = zoneLightsList.Count;
                for (int i = 0; i < zoneLightsList.Count; i++)
                    lightsProp.GetArrayElementAtIndex(i).objectReferenceValue = zoneLightsList[i];

                fixturesProp.arraySize = zoneFixturesList.Count;
                for (int i = 0; i < zoneFixturesList.Count; i++)
                    fixturesProp.GetArrayElementAtIndex(i).objectReferenceValue = zoneFixturesList[i];

                zoneSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void PolishOutdoorSunDiscs(Material sunGlowMat)
        {
            // Also upgrade hard solid beige Deco_SunDisc spheres on Floor_14/15/16 to soft atmospheric SunGlow behind the skyline!
            foreach (var p in new[] {
                "Assets/_Project/Prefabs/Floors/Floor_14.prefab",
                "Assets/_Project/Prefabs/Floors/Floor_15.prefab",
                "Assets/_Project/Prefabs/Floors/Floor_16.prefab",
            })
            {
                var root = PrefabUtility.LoadPrefabContents(p);
                try
                {
                    var oldSun = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Deco_SunDisc");
                    var dome = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Deco_SkyDome");
                    if (oldSun != null && dome != null)
                    {
                        Vector3 center = new Vector3(dome.position.x, 0f, dome.position.z);
                        Vector3 dir = (oldSun.position - center); dir.y = 0f; dir.Normalize();
                        float r = dome.localScale.x * 0.78f;
                        var env = oldSun.parent;
                        Object.DestroyImmediate(oldSun.gameObject);

                        var sunQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        sunQuad.name = "Deco_SunGlowBillboard";
                        sunQuad.transform.SetParent(env, false);
                        sunQuad.transform.position = center + dir * r + new Vector3(0f, 46f, 0f);
                        sunQuad.transform.LookAt(center + new Vector3(0f, 6f, 0f), Vector3.up);
                        sunQuad.transform.localScale = Vector3.one * 60f;
                        var mr = sunQuad.GetComponent<MeshRenderer>();
                        mr.sharedMaterial = sunGlowMat;
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                        Object.DestroyImmediate(sunQuad.GetComponent<Collider>());
                        PrefabUtility.SaveAsPrefabAsset(root, p);
                        Debug.Log($"[ACT4_POLISH] {root.name}: upgraded Deco_SunDisc -> soft atmospheric SunGlowBillboard!");
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Imports the uploaded Freestanding Toggle Switch Pedestal Mount (floor pivot Y=0, ~1.13m tall)
    /// and creates reusable Prop_StandingSwitch.prefab (ready for Act 4 AND Act 5!) with:
    /// - Exact README snap coordinates: (0, 1.0630, 0.0357), rot=(-20, 0, 0) compensated for -0.052m SwitchVisual
    /// - Soft translucent vertical Guiding Lightbeam (auto-turns OFF when switch is flipped!)
    /// - Reusable BuildFloorFogVent(...) helper for recessed industrial floor-mounted fog grates!
    /// </summary>
    public static partial class GreyboxCoreLoopBuilder
    {
        private const string StandModelPath = "Assets/_Project/Models/StandingSwitch/ToggleSwitch_StandingMount.obj";
        private const string StandTexDir = "Assets/_Project/Textures/StandingSwitch";
        private const string StandPrefabPath = "Assets/_Project/Prefabs/Props/Prop_StandingSwitch.prefab";
        private const float StandPedestalScale = 1.48f; // Head 0.157x0.249m cleanly frames 0.141x0.224m switch faceplate!

        private static GameObject _standingMountModel;
        private static Material _matStandingSteel;
        private static Material _matStandingFloorRing;

        private static void PrepareStandingSwitchAssets()
        {
            if (!File.Exists(StandModelPath)) return;

            ConfigureElevTexture($"{StandTexDir}/PedestalSteel_Albedo.png", isNormal: false, isLinear: false);
            ConfigureElevTexture($"{StandTexDir}/PedestalSteel_MetallicSmoothness.png", isNormal: false, isLinear: true);
            ConfigureElevTexture($"{StandTexDir}/PedestalSteel_Normal.png", isNormal: true, isLinear: true);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            _matStandingSteel = CreateOrUpdatePackedMetalMat(
                $"{MatDir}/Mat_StandingMountSteel.mat", urpLit,
                Color.white,
                LoadTex($"{StandTexDir}/PedestalSteel_Albedo.png"),
                LoadTex($"{StandTexDir}/PedestalSteel_MetallicSmoothness.png"),
                LoadTex($"{StandTexDir}/PedestalSteel_Normal.png"),
                bumpScale: 0.48f, tiling: Vector2.one, metallicMul: 0.88f, smoothnessMul: 0.80f);

            AssetDatabase.ImportAsset(StandModelPath, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(StandModelPath) as ModelImporter;
            if (imp != null)
            {
                imp.importNormals = ModelImporterNormals.Calculate;
                imp.normalSmoothingAngle = 32f;
                imp.isReadable = true;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
                imp.SaveAndReimport();
            }
            _standingMountModel = AssetDatabase.LoadAssetAtPath<GameObject>(StandModelPath);

            // Crisp glowing emerald concentric floor highlight circle (Alpha Blend so it POPs cleanly on BOTH bright sunlit concrete & pitch-dark floors!)
            var ringTex = GetOrCreateFloorRingTexture();
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (urpUnlit == null) urpUnlit = urpLit;
            _matStandingFloorRing = CreateOrUpdateCustomMat($"{MatDir}/Mat_StandingFloorRing.mat", urpUnlit);
            _matStandingFloorRing.SetColor("_BaseColor", new Color(0.04f, 1.0f, 0.46f, 1.0f));
            _matStandingFloorRing.SetTexture("_BaseMap", ringTex);
            _matStandingFloorRing.SetFloat("_Surface", 1f);
            _matStandingFloorRing.SetFloat("_Blend", 0f); // Alpha blend = razor-clear in bright daylight AND dark rooms!
            _matStandingFloorRing.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            _matStandingFloorRing.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            _matStandingFloorRing.SetInt("_ZWrite", 0);
            _matStandingFloorRing.SetFloat("_Cull", 0f);
            _matStandingFloorRing.DisableKeyword("_BLENDMODE_ADD");
            _matStandingFloorRing.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _matStandingFloorRing.renderQueue = (int)RenderQueue.Transparent + 30;
            EditorUtility.SetDirty(_matStandingFloorRing);

            BuildReusableStandingSwitchPrefab();
        }

        private static Texture2D GetOrCreateFloorRingTexture()
        {
            const string path = "Assets/_Project/Textures/StandingSwitch/StandingFloorRing.png";
            const int sz = 256;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Crisp thick outer emerald locator ring + sharp inner ring + soft translucent halo
                    float outerRing = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.075f, 2f)) * 1.0f;
                    float innerRing = Mathf.Exp(-Mathf.Pow((r - 0.46f) / 0.042f, 2f)) * 0.68f;
                    float softPool = Mathf.Pow(Mathf.Clamp01(1f - r / 0.88f), 2.1f) * 0.30f;
                    float edgeFade = 1f - Mathf.SmoothStep(0.86f, 0.99f, r);
                    float a = Mathf.Clamp01((outerRing + innerRing + softPool) * edgeFade);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void BuildReusableStandingSwitchPrefab()
        {
            if (_standingMountModel == null) return;
            Directory.CreateDirectory(PropsPrefabDir);

            var root = new GameObject("Prop_StandingSwitch");
            var ped = (GameObject)PrefabUtility.InstantiatePrefab(_standingMountModel);
            ped.name = "StandingPedestal_Model";
            ped.transform.SetParent(root.transform, false);
            ped.transform.localPosition = Vector3.zero;
            ped.transform.localRotation = Quaternion.identity;
            ped.transform.localScale = Vector3.one * StandPedestalScale;

            foreach (var r in ped.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.TwoSided;
                r.sharedMaterial = _matStandingSteel;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var mc = r.gameObject.GetComponent<MeshCollider>();
                    if (mc == null) mc = r.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }

            // Scaled README snap: socket at 1.48 * (0, 1.0630, 0.0357), tilted -20° X!
            // Compensate +0.052m along tilted forward so SwitchVisual (-0.052m) kisses gasket flush!
            Quaternion socketRot = Quaternion.Euler(-20f, 0f, 0f);
            Vector3 socketPos = new Vector3(0f, 1.0630f, 0.0357f) * StandPedestalScale + socketRot * new Vector3(0f, 0f, 0.052f);
            var swGo = new GameObject("Switch_Head");
            swGo.transform.SetParent(root.transform, false);
            swGo.transform.localPosition = socketPos;
            swGo.transform.localRotation = socketRot;

            var (leverPivot, lensRend, pilotLedRend) = BuildIndustrialSwitchVisual(swGo.transform);

            var indLightGo = new GameObject("IndicatorGlow");
            indLightGo.transform.SetParent(swGo.transform, false);
            indLightGo.transform.localPosition = new Vector3(0f, 0.04f, 0.12f);
            indLightGo.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            var indLight = indLightGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                indLight, ArtPalette.SwitchLedGreen, 1.25f, 2.2f,
                LightingStandards.SwitchIndicatorSpotAngle, LightingStandards.SwitchIndicatorInnerSpotAngle,
                LightShadows.Hard, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow,
                LightingStandards.IndicatorShadowBias, LightingStandards.IndicatorShadowNormalBias);

            var col = swGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0f, 0.01f);
            col.size = new Vector3(0.46f, 0.62f, 0.34f);

            var ringGo = CreateFloorRingChild(root.transform, 2.05f);

            var sw = swGo.AddComponent<LightSwitch>();
            sw.Configure(null, leverPivot, lensRend, indLight, _switchAssets.toggleClip, pilotLedRend, ringGo, standingMount: true);

            SaveAndDestroyPrefab(root, StandPrefabPath);
        }

        private static GameObject CreateFloorRingChild(Transform parent, float diameter = 2.05f)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ring.name = "GuideFloorRing";
            ring.transform.SetParent(parent, false);
            // Y = 0.042m guarantees zero burial beneath Deco_HelipadPaint (0.021m), Runner Rug (0.015m) & FloorVent collars!
            ring.transform.localPosition = new Vector3(0f, 0.042f, 0f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = new Vector3(diameter, diameter, 1f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            var mr = ring.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _matStandingFloorRing;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            ring.AddComponent<StandingFloorPulse>();
            return ring;
        }

        /// <summary>
        /// Spawns a scaled freestanding pedestal toggle switch with a glowing green floor highlight circle,
        /// paired with a LightZone whose lights turn off cleanly when flipped.
        /// Reusable directly in Act 4 AND Act 5!
        /// </summary>
        private static LightSwitch BuildAct4StandingZoneAndSwitch(
            string zoneName,
            Transform zonesParent,
            Transform switchesParent,
            Vector3[] lightPositions,
            Act4MountStyle mountStyle,
            float baseFloorY,
            Vector3 standWorldPos,
            float standYawDeg,
            Color lightColor,
            float intensity,
            float range,
            float spotAngle = 140f,
            float fixtureAttachY = 0f,
            float beamHeight = 14f,
            Vector3? wallMountNormal = null)
        {
            if (_standingMountModel == null || _matStandingFloorRing == null)
                PrepareStandingSwitchAssets();

            var zone = BuildAct4LightZoneOnly(zoneName, zonesParent, lightPositions, mountStyle, baseFloorY, lightColor, intensity, range, spotAngle, fixtureAttachY, wallMountNormal);

            var standRoot = new GameObject($"StandingSwitch_{zoneName}");
            standRoot.transform.SetParent(switchesParent, false);
            standRoot.transform.position = standWorldPos;
            standRoot.transform.rotation = Quaternion.Euler(0f, standYawDeg, 0f);

            // Real uploaded pedestal mesh scaled 1.48x to cleanly frame the 1.9x switch faceplate!
            if (_standingMountModel != null)
            {
                var ped = (GameObject)PrefabUtility.InstantiatePrefab(_standingMountModel);
                ped.name = "StandingPedestal_Model";
                ped.transform.SetParent(standRoot.transform, false);
                ped.transform.localPosition = Vector3.zero;
                ped.transform.localRotation = Quaternion.identity;
                ped.transform.localScale = Vector3.one * StandPedestalScale;
                foreach (var r in ped.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.TwoSided;
                    r.sharedMaterial = _matStandingSteel;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        var mc = r.gameObject.GetComponent<MeshCollider>();
                        if (mc == null) mc = r.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                    }
                }
            }

            // Switch head snapped flush onto pedestal's scaled angled -20° control head gasket!
            Quaternion socketRot = Quaternion.Euler(-20f, 0f, 0f);
            Vector3 socketPos = new Vector3(0f, 1.0630f, 0.0357f) * StandPedestalScale + socketRot * new Vector3(0f, 0f, 0.052f);
            var swGo = new GameObject($"Switch_{zoneName}");
            swGo.transform.SetParent(standRoot.transform, false);
            swGo.transform.localPosition = socketPos;
            swGo.transform.localRotation = socketRot;

            var (leverPivot, lensRend, pilotLedRend) = BuildIndustrialSwitchVisual(swGo.transform);

            var indLightGo = new GameObject("IndicatorGlow");
            indLightGo.transform.SetParent(swGo.transform, false);
            indLightGo.transform.localPosition = new Vector3(0f, 0.04f, 0.12f);
            indLightGo.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            var indLight = indLightGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                indLight, ArtPalette.SwitchLedGreen, 1.35f, 2.5f,
                LightingStandards.SwitchIndicatorSpotAngle, LightingStandards.SwitchIndicatorInnerSpotAngle,
                LightShadows.Hard, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow,
                LightingStandards.IndicatorShadowBias, LightingStandards.IndicatorShadowNormalBias);

            var col = swGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0f, 0.01f);
            col.size = new Vector3(0.46f, 0.62f, 0.34f);

            var ringGo = CreateFloorRingChild(standRoot.transform, 2.05f);

            var sw = swGo.AddComponent<LightSwitch>();
            sw.Configure(zone, leverPivot, lensRend, indLight, _switchAssets.toggleClip, pilotLedRend, ringGo, standingMount: true);
            return sw;
        }

        /// <summary>
        /// Recessed industrial FLOOR-mounted poison fog grate reusing the HD WallVent_PoisonGrille OBJ!
        /// Smoke rises organically out of the grate and hugs the floor before thickening upward.
        /// </summary>
        private static FogVent BuildFloorFogVent(string name, Transform parent, Vector3 floorWorldPos, float scale = 4.2f)
        {
            if (_hdVentModel == null) PrepareHdVentAssets();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(floorWorldPos.x, floorWorldPos.y + 0.028f, floorWorldPos.z);
            go.transform.rotation = Quaternion.identity;

            // Thin flush perimeter steel collar (no snagging, zero Z-fighting against FloorSlab top Y=0.00!)
            float frameSz = 0.32f * scale + 0.14f;
            CreateBox("FloorVent_Collar", go.transform, new Vector3(0f, -0.008f, 0f), new Vector3(frameSz, 0.024f, frameSz), _matAct4FixtureHousing, collider: false, castShadows: false);

            if (_hdVentModel != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(_hdVentModel);
                inst.name = "Vent_HD_FloorGrille";
                inst.transform.SetParent(go.transform, false);
                inst.transform.localPosition = new Vector3(0f, 0.006f, 0f);
                inst.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // Lies flat facing UP (+Y)!
                inst.transform.localScale = Vector3.one * scale;

                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    var sm = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < sm.Length; i++)
                    {
                        if (sm[i] == null) continue;
                        string mn = sm[i].name.Replace(" (Instance)", "").Trim();
                        if (mn == "Mat_WallVentGrille") { sm[i] = _matWallVentGrille; changed = true; }
                        else if (mn == "Mat_VentDarkInterior") { sm[i] = _matVentDarkInterior; changed = true; }
                    }
                    if (changed) r.sharedMaterials = sm;
                }
            }

            // Upward-facing crimson warning Spot illuminating rising smoke (unscaled parent per Patch #1!)
            var lGo = new GameObject("WarningLight");
            lGo.transform.SetParent(go.transform, false);
            lGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            lGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // Aims straight UP into rising smoke!
            var l = lGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                l,
                ArtPalette.SignalDanger,
                7.2f,
                8.5f,
                LightingStandards.VentWarningSpotAngle,
                LightingStandards.VentWarningInnerSpotAngle,
                LightShadows.Hard,
                UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);
            l.enabled = false;

            var vent = go.AddComponent<FogVent>();
            vent.Configure(l, null, plume: null, floorVent: true);
            return vent;
        }
    }
}

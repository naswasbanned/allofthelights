using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Creates and configures the 2 finalized URP Pipeline & Renderer assets in Assets/Resources/GraphicsTiers/:
    ///   - Low         (Matte: 2048 atlas, 4 lights/obj, 2 cascades, 65m shadow dist, SSAO Off)
    ///   - Recommended (Real-Time: 4096 atlas, 8 lights/obj, 4 cascades, 135m shadow dist, SSAO Medium)
    /// </summary>
    public static class GraphicsTierPipelineBuilder
    {
        private const string BaseRpPath    = "Assets/Settings/PC_RPAsset.asset";
        private const string BaseRendPath  = "Assets/Settings/PC_Renderer.asset";
        private const string OutDir        = "Assets/Resources/GraphicsTiers";
        private const string VmRendDst     = "Assets/Resources/GraphicsTiers/PC_Renderer_Viewmodel.asset";

        [MenuItem("All of the Lights/Graphics Tiers/Rebuild Low & Recommended URP Assets")]
        public static void BuildAllTiers()
        {
            Directory.CreateDirectory(OutDir);
            AssetDatabase.Refresh();

            // Clean up any deprecated Best / separate Viewmodel renderer assets (URP camera stacking requires Base & Overlay to share Renderer 0!)
            if (File.Exists(VmRendDst)) AssetDatabase.DeleteAsset(VmRendDst);
            if (File.Exists($"{OutDir}/PC_RPAsset_Best.asset")) AssetDatabase.DeleteAsset($"{OutDir}/PC_RPAsset_Best.asset");
            if (File.Exists($"{OutDir}/PC_Renderer_Best.asset")) AssetDatabase.DeleteAsset($"{OutDir}/PC_Renderer_Best.asset");

            // IMPORTANT Unity 6 URP Enum Values:
            //   AOMethodOptions:    BlueNoise=0, InterleavedGradient=1 (1 eliminates blue-noise speckle!)
            //   AOSampleOption:     High=0, Medium=1, Low=2 (0 = High 12-sample smooth AO!)
            //   BlurQualityOptions: High=0 (Bilateral), Medium=1 (Gaussian), Low=2 (Kawase)
            //   NormalQuality:      Low=0, Medium=1, High=2
            BuildTier("Low",         null, addLights: 4, shadowAtlas: 2048, mainShadow: 2048, shadowDist: 65f,  cascades: 2, softQ: 1, ssaoActive: false, ssaoInt: 0.0f,  ssaoRad: 0.22f, ssaoDir: 0.0f, ssaoSamp: 1, ssaoBlur: 0, ssaoMethod: 1);
            BuildTier("Recommended", null, addLights: 8, shadowAtlas: 4096, mainShadow: 4096, shadowDist: 135f, cascades: 4, softQ: 3, ssaoActive: true,  ssaoInt: 0.28f, ssaoRad: 0.22f, ssaoDir: 0.0f, ssaoSamp: 0, ssaoBlur: 0, ssaoMethod: 1);

            // Keep base PC_RPAsset & PC_Renderer synced to Recommended (smooth High Bilateral InterleavedGradient SSAO, zero grain!)
            ConfigureRp(BaseRpPath, null, null, 8, 4096, 4096, 135f, 4, 3);
            ConfigureRendererSsao(BaseRendPath, ssaoActive: true, ssaoInt: 0.28f, ssaoRad: 0.22f, ssaoDir: 0.0f, ssaoSamp: 0, ssaoBlur: 0, ssaoMethod: 1);

            // Safety guard: ensure active QualitySettings & GraphicsSettings NEVER point to a deleted/null pipeline!
            var baseRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(BaseRpPath);
            if (baseRp != null)
            {
                UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = baseRp;
                QualitySettings.renderPipeline = baseRp;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GraphicsTierPipelineBuilder] Built PC_RPAsset_{Low,Recommended} + PC_Renderer_{Low,Recommended} in Assets/Resources/GraphicsTiers/");
        }

        private static ScriptableRendererData BuildCleanViewmodelRenderer()
        {
            if (File.Exists(VmRendDst)) AssetDatabase.DeleteAsset(VmRendDst);
            AssetDatabase.CopyAsset(BaseRendPath, VmRendDst);
            AssetDatabase.Refresh();

            var vmRend = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(VmRendDst);
            if (vmRend != null)
            {
                foreach (var f in vmRend.rendererFeatures)
                {
                    if (f == null) continue;
                    // Disable SSAO and Volumetric Fog on ViewmodelCamera so first-person hand & flashlight are 100% crisp & grain-free!
                    if (f.name.Contains("AmbientOcclusion") || f.name.Contains("Volumetric") || f.name.Contains("Fog"))
                    {
                        var so = new SerializedObject(f);
                        var act = so.FindProperty("m_Active");
                        if (act != null) act.boolValue = false;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(f);
                    }
                }
                EditorUtility.SetDirty(vmRend);
            }
            return vmRend;
        }

        private static void ConfigureRendererSsao(
            string rendPath, bool ssaoActive, float ssaoInt, float ssaoRad, float ssaoDir, int ssaoSamp, int ssaoBlur, int ssaoMethod)
        {
            var rend = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendPath);
            if (rend == null) return;
            foreach (var f in rend.rendererFeatures)
            {
                if (f == null || !f.name.Contains("AmbientOcclusion")) continue;
                var so = new SerializedObject(f);
                var act = so.FindProperty("m_Active");
                if (act != null) act.boolValue = ssaoActive;
                var set = so.FindProperty("m_Settings");
                if (set != null)
                {
                    SetInt(set, "AOMethod", ssaoMethod);
                    SetInt(set, "Downsample", 0);
                    SetInt(set, "NormalSamples", 2);
                    SetFloat(set, "Intensity", ssaoInt);
                    SetFloat(set, "Radius", ssaoRad);
                    SetFloat(set, "DirectLightingStrength", ssaoDir);
                    SetInt(set, "Samples", ssaoSamp);
                    SetInt(set, "BlurQuality", ssaoBlur);
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(f);
            }
            EditorUtility.SetDirty(rend);
        }

        private static void BuildTier(
            string tierName, ScriptableRendererData vmRend, int addLights, int shadowAtlas, int mainShadow, float shadowDist, int cascades, int softQ,
            bool ssaoActive, float ssaoInt, float ssaoRad, float ssaoDir, int ssaoSamp, int ssaoBlur, int ssaoMethod)
        {
            string rendDst = $"{OutDir}/PC_Renderer_{tierName}.asset";
            string rpDst   = $"{OutDir}/PC_RPAsset_{tierName}.asset";

            // Temporarily bind base pipeline before deleting/copying so Unity never logs transient 'Default Renderer is missing' errors
            var baseRpSafe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(BaseRpPath);
            if (baseRpSafe != null)
            {
                UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = baseRpSafe;
                QualitySettings.renderPipeline = baseRpSafe;
            }

            if (File.Exists(rendDst)) AssetDatabase.DeleteAsset(rendDst);
            if (File.Exists(rpDst))   AssetDatabase.DeleteAsset(rpDst);

            AssetDatabase.CopyAsset(BaseRendPath, rendDst);
            AssetDatabase.CopyAsset(BaseRpPath, rpDst);
            AssetDatabase.Refresh();

            var rend = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendDst);
            if (rend != null)
            {
                ConfigureRendererSsao(rendDst, ssaoActive, ssaoInt, ssaoRad, ssaoDir, ssaoSamp, ssaoBlur, ssaoMethod);

                // On tiers with SSAO active, attach ViewmodelSkipSsaoFeature so Overlay ViewmodelCamera (hand & flashlight) stays 100% smooth & grain-free!
                if (ssaoActive && !rend.rendererFeatures.Exists(f => f is ViewmodelSkipSsaoFeature))
                {
                    var skipFeat = ScriptableObject.CreateInstance<ViewmodelSkipSsaoFeature>();
                    skipFeat.name = "ViewmodelSkipSsaoFeature";
                    AssetDatabase.AddObjectToAsset(skipFeat, rend);
                    var rso = new SerializedObject(rend);
                    var featsProp = rso.FindProperty("m_RendererFeatures");
                    var mapProp   = rso.FindProperty("m_RendererFeatureMap");
                    if (featsProp != null && mapProp != null)
                    {
                        int idx = featsProp.arraySize;
                        featsProp.InsertArrayElementAtIndex(idx);
                        featsProp.GetArrayElementAtIndex(idx).objectReferenceValue = skipFeat;
                        mapProp.InsertArrayElementAtIndex(idx);
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(skipFeat, out _, out long localId);
                        mapProp.GetArrayElementAtIndex(idx).longValue = localId;
                        rso.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                EditorUtility.SetDirty(rend);
            }

            ConfigureRp(rpDst, rend, vmRend, addLights, shadowAtlas, mainShadow, shadowDist, cascades, softQ);
        }

        private static void ConfigureRp(string rpPath, ScriptableRendererData rend, ScriptableRendererData vmRend, int addLights, int shadowAtlas, int mainShadow, float shadowDist, int cascades, int softQ)
        {
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPath);
            if (rp == null) return;
            var so = new SerializedObject(rp);
            var list = so.FindProperty("m_RendererDataList");
            if (list != null)
            {
                if (rend != null && list.arraySize > 0)
                    list.GetArrayElementAtIndex(0).objectReferenceValue = rend;
                if (vmRend != null)
                {
                    if (list.arraySize < 2) list.arraySize = 2;
                    list.GetArrayElementAtIndex(1).objectReferenceValue = vmRend;
                }
                else if (list.arraySize > 1)
                {
                    list.arraySize = 1;
                }
            }
            SetInt(so, "m_AdditionalLightsPerObjectLimit", addLights);
            SetInt(so, "m_AdditionalLightsShadowmapResolution", shadowAtlas);
            SetInt(so, "m_MainLightShadowmapResolution", mainShadow);
            SetFloat(so, "m_ShadowDistance", shadowDist);
            SetInt(so, "m_ShadowCascadeCount", cascades);
            SetInt(so, "m_SoftShadowQuality", softQ);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rp);
        }

        private static void SetInt(SerializedObject so, string prop, int val)
        {
            var p = so.FindProperty(prop);
            if (p != null) p.intValue = val;
        }

        private static void SetFloat(SerializedObject so, string prop, float val)
        {
            var p = so.FindProperty(prop);
            if (p != null) p.floatValue = val;
        }

        private static void SetInt(SerializedProperty parent, string rel, int val)
        {
            var p = parent.FindPropertyRelative(rel);
            if (p != null) p.intValue = val;
        }

        private static void SetFloat(SerializedProperty parent, string rel, float val)
        {
            var p = parent.FindPropertyRelative(rel);
            if (p != null) p.floatValue = val;
        }
    }
}

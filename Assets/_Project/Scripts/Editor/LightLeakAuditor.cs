using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Automated zero-light-leak validator for All of the Lights.
    /// Run after building or modifying any floor prefab or lighting setup.
    /// </summary>
    public static class LightLeakAuditor
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/Floors";
        private const string RpAssetPath = "Assets/Settings/PC_RPAsset.asset";

        [MenuItem("All of the Lights/Audit Scene & Prefabs (Zero Light Leaks)")]
        public static void RunFullAuditMenu()
        {
            string report = RunFullAudit();
            if (report.StartsWith("PASS"))
                Debug.Log($"[LightLeakAuditor] {report}");
            else
                Debug.LogError($"[LightLeakAuditor] {report}");
        }

        public static string RunFullAudit()
        {
            var issues = new List<string>();
            int lightsChecked = 0;
            int structuralChecked = 0;

            // 1. Check URP Pipeline Asset shadow atlas & biases
            var rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RpAssetPath);
            if (rpAsset == null)
            {
                issues.Add($"Missing URP asset at {RpAssetPath}");
            }
            else
            {
                if (rpAsset.additionalLightsShadowmapResolution < LightingStandards.RequiredShadowAtlasResolution)
                    issues.Add($"PC_RPAsset additionalLightsShadowmapResolution={rpAsset.additionalLightsShadowmapResolution} < {LightingStandards.RequiredShadowAtlasResolution}");
                if (rpAsset.shadowNormalBias > LightingStandards.MaxPipelineNormalBias)
                    issues.Add($"PC_RPAsset shadowNormalBias={rpAsset.shadowNormalBias:F2} > {LightingStandards.MaxPipelineNormalBias:F2} (causes thin-wall leaks!)");
            }

            // 2. Audit open scene lights (skip transient __EDITOR_FLOOR_PREVIEW__ objects already audited via prefabs in step 3)
            var sceneLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var l in sceneLights)
            {
                if (l.transform.root != null && l.transform.root.name == FloorPreviewWindow.PreviewRootName)
                    continue;
                AuditLight(l, $"Scene/{l.transform.name}", issues, ref lightsChecked);
            }

            // 3. Audit every floor prefab in PrefabDir
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                foreach (var l in prefab.GetComponentsInChildren<Light>(true))
                    AuditLight(l, $"{prefab.name}/{GetPath(l.transform, prefab.transform)}", issues, ref lightsChecked);

                foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    string n = r.gameObject.name;
                    bool isStructural =
                        n.StartsWith("Wall_") || n.StartsWith("Header_") || n.StartsWith("FloorSlab") || n.StartsWith("CeilingSlab") ||
                        n.EndsWith("_Sill") || n.EndsWith("_Header") || n == "DoorLeaf" || n == "StairDoor" ||
                        n == "Frame_L" || n == "Frame_R" || n == "Frame_Top" || n.StartsWith("StairFrame_");
                    bool isGlass = !isStructural && (n.EndsWith("_Glass") || n.Contains("_Glass_") || n.Contains("GlassPane"));

                    if (isGlass && !n.Contains("Divider") && r.shadowCastingMode != ShadowCastingMode.Off)
                        issues.Add($"{prefab.name}/{n}: translucent glass has shadowCastingMode={r.shadowCastingMode} (should be Off)");

                    if (isStructural && !n.EndsWith("_Baseboard") && !n.EndsWith("_Crown") && !n.EndsWith("_AeroStripe"))
                    {
                        structuralChecked++;
                        if (r.shadowCastingMode != ShadowCastingMode.TwoSided)
                            issues.Add($"{prefab.name}/{n}: structural mesh has shadowCastingMode={r.shadowCastingMode} (must be TwoSided)");
                    }
                }
            }

            if (issues.Count == 0)
                return $"PASS — {lightsChecked} lights & {structuralChecked} structural meshes verified (0 leaks, 0 unshadowed lights, atlas={rpAsset?.additionalLightsShadowmapResolution}).";

            var sb = new StringBuilder();
            sb.AppendLine($"FAIL — {issues.Count} light-leak issue(s) found:");
            foreach (var issue in issues)
                sb.AppendLine($"  - {issue}");
            return sb.ToString();
        }

        private static void AuditLight(Light l, string label, List<string> issues, ref int count)
        {
            count++;
            if (l.shadows == LightShadows.None)
                issues.Add($"{label}: shadows == None (causes light bleed through walls!)");

            if (l.type == LightType.Point)
                issues.Add($"{label}: LightType.Point detected (use directional Spot via LightingStandards.ApplyZeroLeakSpot to avoid 6-face shadow atlas overflow!)");

            if (l.transform.parent != null && l.transform.parent.lossyScale != Vector3.one)
            {
                Vector3 ps = l.transform.parent.lossyScale;
                if (Mathf.Abs(ps.x - 1f) > 0.01f || Mathf.Abs(ps.y - 1f) > 0.01f || Mathf.Abs(ps.z - 1f) > 0.01f)
                    issues.Add($"{label}: parent '{l.transform.parent.name}' has non-uniform scale {ps} (distorts Spot cone & shadows!)");
            }

            var urp = l.GetComponent<UniversalAdditionalLightData>();
            if (urp == null || urp.usePipelineSettings)
                issues.Add($"{label}: UniversalAdditionalLightData missing or usePipelineSettings=true (tight thin-wall bias ignored!)");
            else if (l.shadowNormalBias > 0.02f || l.shadowBias > 0.01f)
                issues.Add($"{label}: shadowBias={l.shadowBias:F3} / shadowNormalBias={l.shadowNormalBias:F3} exceeds thin-door limit (0.01 / 0.02)!");
        }

        private static string GetPath(Transform t, Transform root)
        {
            var sb = new StringBuilder(t.name);
            var cur = t.parent;
            while (cur != null && cur != root)
            {
                sb.Insert(0, cur.name + "/");
                cur = cur.parent;
            }
            return sb.ToString();
        }
    }
}

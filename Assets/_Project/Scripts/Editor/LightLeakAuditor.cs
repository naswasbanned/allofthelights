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
            int switchesChecked = 0;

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
            int sceneDirCount = 0;
            foreach (var l in sceneLights)
            {
                if (l.transform.root != null && l.transform.root.name == FloorPreviewWindow.PreviewRootName)
                    continue;
                bool allowDir = l.transform.root != null && AllowsDirectionalSun(l.transform.root.name);
                AuditLight(l, $"Scene/{l.transform.name}", issues, ref lightsChecked, allowDir, ref sceneDirCount);
            }

            // 3. Audit every floor prefab in PrefabDir
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                bool allowDir = AllowsDirectionalSun(prefab.name);
                int prefabDirCount = 0;
                foreach (var l in prefab.GetComponentsInChildren<Light>(true))
                    AuditLight(l, $"{prefab.name}/{GetPath(l.transform, prefab.transform)}", issues, ref lightsChecked, allowDir, ref prefabDirCount);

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

                // 4. Mandatory strict switch mounting / anti-embedding check (AGENTS.md Patch #6)
                AuditSwitchesInPrefab(prefab, issues, ref switchesChecked);
            }

            if (issues.Count == 0)
                return $"PASS — {lightsChecked} lights, {structuralChecked} structural meshes & {switchesChecked} switches verified (0 leaks, 0 unshadowed lights, 0 buried/floating switches, atlas={rpAsset?.additionalLightsShadowmapResolution}).";

            var sb = new StringBuilder();
            sb.AppendLine($"FAIL — {issues.Count} audit issue(s) found:");
            foreach (var issue in issues)
                sb.AppendLine($"  - {issue}");
            return sb.ToString();
        }

        private static bool IsAct5Name(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.StartsWith("Floor_20") || name.StartsWith("Floor_21") || name.StartsWith("Floor_22") ||
                   name.StartsWith("Floor_23") || name.StartsWith("Floor_24") || name.StartsWith("Floor_25") ||
                   name.StartsWith("Floor_26") || name.StartsWith("Floor_27") || name.Contains("Act5");
        }

        private static bool AllowsDirectionalSun(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return IsAct5Name(name) ||
                   name.Contains("Act6") || name.Contains("Act7") ||
                   name.StartsWith("Floor_28") || name.StartsWith("Floor_29") ||
                   name.StartsWith("Floor_14") || name.StartsWith("Floor_15") ||
                   name.StartsWith("Floor_16") || name.StartsWith("Floor_19");
        }

        private static void AuditLight(Light l, string label, List<string> issues, ref int count, bool allowDirectionalSun, ref int directionalCount)
        {
            count++;

            // Patch #1 v2: Approved short-range AccentFillLight / BounceFill (disabled on Low, replaced by Baked GI on Best)
            var accent = l.GetComponent<AccentFillLight>();
            if (accent != null)
            {
                if (l.range > 18f)
                    issues.Add($"{label}: AccentFillLight range={l.range:F1}m exceeds 18m short-range containment limit!");
                return;
            }

            if (l.shadows == LightShadows.None)
                issues.Add($"{label}: shadows == None (causes light bleed through walls! Add AccentFillLight for approved short-range bounce fill)");

            if (l.type == LightType.Point)
                issues.Add($"{label}: LightType.Point detected without AccentFillLight (use directional Spot via LightingStandards.ApplyZeroLeakSpot or AccentFillLight for short-range bounce!)");

            if (l.type == LightType.Directional)
            {
                directionalCount++;
                if (!allowDirectionalSun)
                    issues.Add($"{label}: LightType.Directional only allowed on outdoor Act 4 & Act 5 floors (see AGENTS.md Patch #1 v2)!");
                else if (directionalCount > 1)
                    issues.Add($"{label}: more than 1 Directional light in floor (count={directionalCount}, max=1)!");
            }

            if (l.transform.parent != null && l.transform.parent.lossyScale != Vector3.one)
            {
                Vector3 ps = l.transform.parent.lossyScale;
                if (Mathf.Abs(ps.x - 1f) > 0.01f || Mathf.Abs(ps.y - 1f) > 0.01f || Mathf.Abs(ps.z - 1f) > 0.01f)
                    issues.Add($"{label}: parent '{l.transform.parent.name}' has non-uniform scale {ps} (distorts Spot cone & shadows!)");
            }

            var urp = l.GetComponent<UniversalAdditionalLightData>();
            if (urp == null || urp.usePipelineSettings)
            {
                issues.Add($"{label}: UniversalAdditionalLightData missing or usePipelineSettings=true (tight thin-wall bias ignored!)");
            }
            else
            {
                bool allowAdaptiveBias = l.type == LightType.Directional || (allowDirectionalSun && l.range >= 20f);
                float maxBias = allowAdaptiveBias ? 0.055f : 0.01f;
                float maxNorm = allowAdaptiveBias ? 0.055f : 0.02f;
                if (l.shadowNormalBias > maxNorm || l.shadowBias > maxBias)
                    issues.Add($"{label}: shadowBias={l.shadowBias:F3} / shadowNormalBias={l.shadowNormalBias:F3} exceeds limit ({maxBias:F3} / {maxNorm:F3})!");
            }
        }

        private static void AuditSwitchesInPrefab(GameObject prefabAsset, List<string> issues, ref int count)
        {
            var switchesCheck = prefabAsset.GetComponentsInChildren<LightSwitch>(true);
            if (switchesCheck == null || switchesCheck.Length == 0) return;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset);
            if (inst == null) return;

            try
            {
                inst.transform.position = Vector3.zero;
                inst.transform.rotation = Quaternion.identity;
                Physics.SyncTransforms();

                var switches = inst.GetComponentsInChildren<LightSwitch>(true);
                foreach (var sw in switches)
                {
                    count++;
                    string label = $"{prefabAsset.name}/{sw.name}";
                    Vector3 pos = sw.transform.position;
                    Vector3 fwd = sw.transform.forward;

                    // Trigger collider check
                    var swCol = sw.GetComponent<BoxCollider>();
                    if (swCol == null || !swCol.isTrigger)
                        issues.Add($"{label}: missing trigger BoxCollider (switch cannot be interacted with!)");

                    var fp = sw.transform.Find("SwitchVisual/Switch_Faceplate")?.GetComponent<Renderer>();
                    var mf = fp != null ? fp.GetComponent<MeshFilter>() : null;
                    if (fp == null || mf == null || mf.sharedMesh == null)
                    {
                        issues.Add($"{label}: missing SwitchVisual/Switch_Faceplate mesh");
                        continue;
                    }

                    // Compute exact faceplate back & front depth along switch forward axis
                    float fpFront = float.NegativeInfinity;
                    float fpBack = float.PositiveInfinity;
                    foreach (var v in mf.sharedMesh.vertices)
                    {
                        Vector3 wp = fp.transform.TransformPoint(v);
                        float d = Vector3.Dot(wp - pos, fwd);
                        if (d > fpFront) fpFront = d;
                        if (d < fpBack) fpBack = d;
                    }

                    // Find closest backing collider STRICTLY inside this floor prefab (never hit open scene!)
                    RaycastHit[] hits = Physics.RaycastAll(pos + fwd * 0.90f, -fwd, 1.35f, ~0, QueryTriggerInteraction.Ignore);
                    float wallD = float.NegativeInfinity;
                    string wallName = null;
                    foreach (var h in hits)
                    {
                        if (!h.collider.transform.IsChildOf(inst.transform)) continue;
                        if (h.collider.transform.IsChildOf(sw.transform)) continue;
                        float d = Vector3.Dot(h.point - pos, fwd);
                        if (d > -0.35f && d > wallD)
                        {
                            wallD = d;
                            wallName = h.collider.name;
                        }
                    }

                    if (wallName == null)
                    {
                        issues.Add($"{label}: FLOATING switch — no solid backing wall/post collider within 0.35m behind faceplate");
                        continue;
                    }

                    if (wallName.Contains("Glass") && !wallName.Contains("Post") && !wallName.Contains("Frame"))
                        issues.Add($"{label}: mounted on glass '{wallName}' — mount strictly on solid walls, columns, or steel posts!");

                    float gap = fpBack - wallD;
                    float frontClear = fpFront - wallD;

                    if (frontClear < 0.019f || gap < -0.006f)
                        issues.Add($"{label}: BURIED/EMBEDDED in '{wallName}' (gap={gap:F3}m, frontClear={frontClear:F3}m — place switch at wallSurface + 0.060m * normal!)");
                    else if (gap > 0.025f)
                        issues.Add($"{label}: DETACHED/FLOATING from '{wallName}' (gap={gap:F3}m > 0.025m)");

                    // Front overlap check (catches columns, racks, railings, guards overlapping faceplate front!)
                    Vector3 frontProbe = pos + fwd * (fpFront + 0.010f);
                    var overlaps = Physics.OverlapBox(frontProbe, new Vector3(0.055f, 0.095f, 0.009f), sw.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
                    foreach (var ov in overlaps)
                    {
                        if (!ov.transform.IsChildOf(inst.transform)) continue;
                        if (ov.transform.IsChildOf(sw.transform)) continue;
                        issues.Add($"{label}: faceplate front overlaps solid collider '{ov.name}'!");
                        break;
                    }

                    // Walkable ground check directly in front of the switch
                    Vector3 footOrigin = pos + fwd * 0.85f + Vector3.up * 0.25f;
                    bool hasGround = false;
                    foreach (var gh in Physics.RaycastAll(footOrigin, Vector3.down, 2.2f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (gh.collider.transform.IsChildOf(inst.transform)) { hasGround = true; break; }
                    }
                    if (!hasGround)
                        issues.Add($"{label}: NO walkable floor collider 0.85m in front of switch");
                }
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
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

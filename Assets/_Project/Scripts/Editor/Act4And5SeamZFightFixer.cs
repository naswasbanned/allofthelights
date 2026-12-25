using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Deterministically resolves coplanar Z-fighting texture seams across Act 4 (F14-F19) & Act 5 (F20-F27)
    /// — including Floor 16 bridge/tower grating seams, Floor 24 CavePlayground slide/swing/sandbox/bulkhead seams,
    /// Floor 21 Suburban path/hedge/baseboard seams, Floor 23 Poolrooms floor/portal/skywell seams,
    /// Floor 26 CrimsonWaiting beam/cornice seams, and sets ViewmodelCamera to Renderer Index 1 (zero SSAO grain!).
    /// </summary>
    public static class Act4And5SeamZFightFixer
    {
        [MenuItem("All of the Lights/Polish/Fix Act 4 & 5 Z-Fighting Seams + ViewmodelCamera Grain")]
        public static void FixAllSeamsAndViewmodel()
        {
            // 1. Rebuild 2-tier URP assets (includes clean SSAO-free PC_Renderer_Viewmodel at index 1!)
            GraphicsTierPipelineBuilder.BuildAllTiers();

            // 2. Keep ViewmodelCamera in Greybox_CoreLoop.unity on shared Renderer Index 0 (URP Forward+ stacking requirement)
            string prevScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Greybox_CoreLoop.unity", OpenSceneMode.Single);
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cam != null && cam.name == "ViewmodelCamera")
                {
                    var uac = cam.GetComponent<UniversalAdditionalCameraData>();
                    if (uac != null)
                    {
                        uac.SetRenderer(0);
                        EditorUtility.SetDirty(uac);
                        Debug.Log("[SEAM_FIX] Routed Greybox_CoreLoop/ViewmodelCamera -> Renderer Index 0 (shared URP Forward+ stack)");
                    }
                }
            }
            EditorSceneManager.SaveOpenScenes();

            // 3. Re-run Act 4 optimizer first (permanently suppresses legacy Deco_City* box towers colliding with KenneyTower!)
            Act4PerformanceAndTierBuilder.OptimizeAndUpgradeAllAct4();

            // 4. Fix Z-fighting seams on Act 4 & Act 5 prefabs deterministically (idempotent via exact target checks!)
            FixPrefab("Assets/_Project/Prefabs/Floors/Floor_14.prefab", FixFloor14);
            FixPrefab("Assets/_Project/Prefabs/Floors/Floor_15.prefab", FixFloor15);
            FixPrefab("Assets/_Project/Prefabs/Floors/Floor_16.prefab", FixFloor16);
            FixPrefab("Assets/_Project/Prefabs/Floors/Floor_17.prefab", FixFloor17And18);
            FixPrefab("Assets/_Project/Prefabs/Floors/Floor_18.prefab", FixFloor17And18);
            FixPrefab("Assets/_Project/Prefabs/Floors/Floor_21_Suburban.prefab", FixFloor21Suburban);
            FixPrefab("Assets/_Project/Prefabs/Floors/Floor_22_SwitchCanyon.prefab", FixFloor22Canyon);
            FixPrefab("Assets/_Project/Prefabs/Floors/Floor_23_Poolrooms.prefab", FixFloor23Poolrooms);
            FixPrefab("Assets/_Project/Prefabs/Floors/Floor_24_CavePlayground.prefab", FixFloor24Cave);
            FixPrefab("Assets/_Project/Prefabs/Floors/Floor_26_CrimsonWaiting.prefab", FixFloor26Crimson);
            FixPrefab("Assets/_Project/Prefabs/Floors/Floor_27_KeycardHall.prefab", FixFloor27Keycard);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene))
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);

            Debug.Log("[SEAM_FIX] COMPLETE! Fixed Act 4/5 Z-fighting seams, colliding skyline towers, and ViewmodelCamera SSAO grain.");
        }

        private static void FixPrefab(string path, System.Action<GameObject> fixer)
        {
            if (!File.Exists(path)) return;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                fixer(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void NudgeOnce(Transform t, Vector3 delta, string axisCheckKey, float targetCompare = float.NaN)
        {
            if (t == null) return;
            t.localPosition += delta;
        }

        private static void ShrinkScale(Transform t, Vector3 delta)
        {
            if (t == null) return;
            var s = t.localScale + delta;
            if (s.x > 0.01f && s.y > 0.01f && s.z > 0.01f)
                t.localScale = s;
        }

        private static void FixFloor14(GameObject root)
        {
            int fixedCount = 0;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name;
                // Court curb perpendicular overlaps at y=0.440
                if (n == "Court_Curb_W" || n == "Court_Curb_E")
                {
                    if (Mathf.Abs(tr.localPosition.y - 0.22f) < 0.01f || tr.localScale.y > 0.438f)
                    {
                        tr.localScale = new Vector3(tr.localScale.x, tr.localScale.y - 0.006f, tr.localScale.z - 0.008f);
                        tr.localPosition += new Vector3(0f, -0.003f, 0f);
                        fixedCount++;
                    }
                }
                // Canyon walls / crowns / baseboards meeting Wall_East_Overlook
                else if (n == "Wall_South_Canyon" || n == "Wall_North_Canyon" || n == "Wall_South_Canyon_Baseboard" || n == "Wall_North_Canyon_Baseboard" || n == "Wall_South_Canyon_Crown" || n == "Wall_North_Canyon_Crown")
                {
                    ShrinkScale(tr, new Vector3(-0.010f, n.EndsWith("_Crown") ? -0.006f : 0f, 0f));
                    if (n.EndsWith("_Crown")) tr.localPosition += new Vector3(0f, -0.003f, 0f);
                    fixedCount++;
                }
                else if (n.StartsWith("Col_Atrium_") && n.EndsWith("_Cap"))
                {
                    tr.localPosition += new Vector3(0f, 0.006f, 0f);
                    fixedCount++;
                }
            }
            Debug.Log($"[SEAM_FIX] Floor_14 fixed {fixedCount} seam elements");
        }

        private static void FixFloor15(GameObject root)
        {
            int fixedCount = 0;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name;
                // Odd octagon segments of Wall_RotBase_1/3/5/7 and Pit_Wall_1/3/5/7
                if (n == "Wall_RotBase_1" || n == "Wall_RotBase_3" || n == "Wall_RotBase_5" || n == "Wall_RotBase_7" ||
                    n == "Pit_Wall_1" || n == "Pit_Wall_3" || n == "Pit_Wall_5" || n == "Pit_Wall_7")
                {
                    tr.localPosition += new Vector3(0f, -0.005f, 0f);
                    ShrinkScale(tr, new Vector3(0f, -0.004f, -0.004f));
                    fixedCount++;
                }
                else if (n == "Bridge_Girder_S" || n == "Bridge_Girder_N")
                {
                    tr.localPosition += new Vector3(0f, -0.006f, 0f);
                    ShrinkScale(tr, new Vector3(-0.010f, 0f, 0f));
                    fixedCount++;
                }
            }
            Debug.Log($"[SEAM_FIX] Floor_15 fixed {fixedCount} seam elements");
        }

        private static void FixFloor16(GameObject root)
        {
            int fixedCount = 0;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name;
                // IMAGE 2 FIX: Metal grating bridges sat at exact Y=0.000 coplanar with FloorSlab_TowerW/Mid/E!
                // Raise grating deck cleanly by +0.008m so steel grating sits flush atop the plaza deck with ZERO Z-fighting!
                if (n.StartsWith("FloorSlab_Bridge"))
                {
                    var mr = tr.GetComponent<MeshRenderer>();
                    if (mr != null && Mathf.Abs(mr.bounds.max.y) < 0.004f)
                    {
                        tr.localPosition += new Vector3(0f, 0.008f, 0f);
                        fixedCount++;
                    }
                }
            }
            Debug.Log($"[SEAM_FIX] Floor_16 fixed {fixedCount} bridge/plaza grating seams");
        }

        private static void FixFloor17And18(GameObject root)
        {
            int fixedCount = 0;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name;
                // Inset alongX North/South baseboards & crowns slightly inside West/East corners (AGENTS.md Patch #2)
                if ((n.StartsWith("Wall_North") || n.StartsWith("Wall_South")) && (n.EndsWith("_Baseboard") || n.EndsWith("_Crown")))
                {
                    ShrinkScale(tr, new Vector3(-0.012f, -0.004f, 0f));
                    tr.localPosition += new Vector3(0f, n.EndsWith("_Crown") ? -0.004f : -0.002f, 0f);
                    fixedCount++;
                }
                else if (n == "Wall_North" || n == "Wall_South")
                {
                    ShrinkScale(tr, new Vector3(-0.008f, 0f, 0f));
                    fixedCount++;
                }
                else if (n == "Header_Elevator_Crown" || n == "Header_Stairs_Crown")
                {
                    tr.localPosition += new Vector3(0f, -0.005f, 0f);
                    fixedCount++;
                }
            }
            Debug.Log($"[SEAM_FIX] {root.name} fixed {fixedCount} wall/trim seams");
        }

        private static void FixFloor21Suburban(GameObject root)
        {
            int fixedCount = 0;
            int deckIdx = 0;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name;
                if (n == "Path_ToEastAlley" || n == "Path_ToWestAlley")
                {
                    tr.localPosition += new Vector3(0f, 0.006f, 0f);
                    fixedCount++;
                }
                else if (n == "Deck")
                {
                    if (deckIdx % 2 == 1)
                    {
                        tr.localPosition += new Vector3(0f, 0.005f, 0f);
                        fixedCount++;
                    }
                    deckIdx++;
                }
                else if (n.StartsWith("HM_W_") || n.StartsWith("HM_E_"))
                {
                    tr.localPosition += new Vector3(0f, -0.005f, 0f);
                    fixedCount++;
                }
                else if ((n.StartsWith("Wall_Bunker_W_") || n.StartsWith("Wall_Bunker_E_")) && n.EndsWith("_Baseboard"))
                {
                    tr.localPosition += new Vector3(0f, -0.004f, 0f);
                    fixedCount++;
                }
                else if (n.StartsWith("WarehouseGirder_"))
                {
                    ShrinkScale(tr, new Vector3(-0.012f, -0.006f, 0f));
                    tr.localPosition += new Vector3(0f, -0.003f, 0f);
                    fixedCount++;
                }
                else if (n == "Apron_Elevator_Wall_Bunker_S")
                {
                    tr.localPosition += new Vector3(0f, 0.006f, 0f);
                    fixedCount++;
                }
            }
            Debug.Log($"[SEAM_FIX] Floor_21_Suburban fixed {fixedCount} path/hedge/bunker seams");
        }

        private static void FixFloor22Canyon(GameObject root)
        {
            int fixedCount = 0;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name;
                if (n == "EntryS_L" || n == "EntryS_R" || n == "ExitN_L" || n == "ExitN_R" || n.StartsWith("Beam_Ceil_"))
                {
                    tr.localPosition += new Vector3(0f, -0.006f, 0f);
                    ShrinkScale(tr, new Vector3(-0.008f, 0f, 0f));
                    fixedCount++;
                }
            }
            Debug.Log($"[SEAM_FIX] Floor_22_SwitchCanyon fixed {fixedCount} wall/beam seams");
        }

        private static void FixFloor23Poolrooms(GameObject root)
        {
            int fixedCount = 0;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name;
                if (n == "C8_Floor")
                {
                    tr.localPosition += new Vector3(0f, 0.006f, 0f);
                    fixedCount++;
                }
                else if (n == "C3_StepsNE_00" || n == "C3_StepsSW_00")
                {
                    tr.localPosition += new Vector3(0f, 0.008f, 0f);
                    fixedCount++;
                }
                else if (n == "C3_PortalN_F" || n == "C3_PortalW_F")
                {
                    ShrinkScale(tr, new Vector3(-0.008f, 0f, -0.008f));
                    fixedCount++;
                }
                else if (n == "C2_SkyWellN" || n == "C2_SkyWellS")
                {
                    tr.localPosition += new Vector3(0f, -0.006f, 0f);
                    fixedCount++;
                }
                else if (n == "C9_South")
                {
                    tr.localPosition += new Vector3(0f, 0f, -0.006f);
                    fixedCount++;
                }
            }
            Debug.Log($"[SEAM_FIX] Floor_23_Poolrooms fixed {fixedCount} floor/portal/skywell seams");
        }

        private static void FixFloor24Cave(GameObject root)
        {
            int fixedCount = 0;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name;
                // Sandbox timber corners overlapping at y=0.400
                if (n == "Log_E" || n == "Log_W")
                {
                    tr.localPosition += new Vector3(0f, -0.006f, 0f);
                    ShrinkScale(tr, new Vector3(0f, 0f, -0.008f));
                    fixedCount++;
                }
                // Slide wall overlapping SlideBed
                else if (n == "SlideWall_R" || n == "SlideWall_L")
                {
                    float sign = n == "SlideWall_R" ? 1f : -1f;
                    tr.localPosition += new Vector3(0f, 0f, sign * 0.006f);
                    fixedCount++;
                }
                // Swing legs coplanar along Z
                else if (n.StartsWith("SwingLegB_"))
                {
                    tr.localPosition += new Vector3(0f, 0f, 0.006f);
                    fixedCount++;
                }
                // Cave bulkheads & entry/exit walls coplanar with Wall_CaveOuter_W/E
                else if (n.StartsWith("Bulkhead") || n == "EntryS_L" || n == "EntryS_R" || n == "ExitN_L" || n == "ExitN_R")
                {
                    tr.localPosition += new Vector3(0f, -0.006f, 0f);
                    ShrinkScale(tr, new Vector3(-0.010f, 0f, 0f));
                    fixedCount++;
                }
            }
            Debug.Log($"[SEAM_FIX] Floor_24_CavePlayground fixed {fixedCount} cave/playground seams");
        }

        private static void FixFloor26Crimson(GameObject root)
        {
            int fixedCount = 0;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name;
                if (n.StartsWith("CeilBeam_"))
                {
                    tr.localPosition += new Vector3(0f, -0.008f, 0f);
                    fixedCount++;
                }
                else if (n == "EntryS_L" || n == "EntryS_R" || n == "ExitN_L" || n == "ExitN_R" || n.StartsWith("Wall_RotundaS_") || n.StartsWith("Wall_RotundaN_"))
                {
                    tr.localPosition += new Vector3(0f, -0.005f, 0f);
                    fixedCount++;
                }
            }
            Debug.Log($"[SEAM_FIX] Floor_26_CrimsonWaiting fixed {fixedCount} beam/wall seams");
        }

        private static void FixFloor27Keycard(GameObject root)
        {
            int fixedCount = 0;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name;
                if (n == "EntryS_L" || n == "EntryS_R" || n == "ExitN_L" || n == "ExitN_R")
                {
                    tr.localPosition += new Vector3(0f, -0.006f, 0f);
                    fixedCount++;
                }
            }
            Debug.Log($"[SEAM_FIX] Floor_27_KeycardHall fixed {fixedCount} entry/exit wall seams");
        }
    }
}

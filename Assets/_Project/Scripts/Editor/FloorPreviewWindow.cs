using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Hybrid Floor Previewer: keeps Play Mode & builds 100% dynamic (1 floor active at a time),
    /// while letting designers preview any single floor or stack all floors vertically in Edit Mode
    /// with optional top-down cutaway (hides CeilingSlab renderers inside preview only).
    /// Preview objects are NEVER saved into scenes or builds and are auto-cleared before Play Mode.
    /// </summary>
    [InitializeOnLoad]
    public class FloorPreviewWindow : EditorWindow
    {
        public const string PreviewRootName = "__EDITOR_FLOOR_PREVIEW__";
        private const string FloorSoDir = "Assets/_Project/ScriptableObjects/Floors";
        private const string PrefKeyMode = "AOTL_FloorPreview_Mode";
        private const string PrefKeyIndex = "AOTL_FloorPreview_Index";
        private const string PrefKeyHideCeilings = "AOTL_FloorPreview_HideCeilings";
        private const string PrefKeyStackSpacing = "AOTL_FloorPreview_StackSpacing";
        private const string PrefKeyStackLights = "AOTL_FloorPreview_StackLights";
        private const string PrefKeyRestoreAfterPlay = "AOTL_FloorPreview_RestoreAfterPlay";

        private enum PreviewMode
        {
            None = 0,
            Single = 1,
            StackAll = 2
        }

        private static bool _suppressRestoreOnSave;
        private Vector2 _scroll;
        private static readonly List<FloorDefinitionSO> _cachedDefs = new List<FloorDefinitionSO>();

        static FloorPreviewWindow()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorSceneManager.sceneSaving += OnSceneSaving;
            EditorSceneManager.sceneSaved += OnSceneSaved;
            EditorSceneManager.sceneOpened += OnSceneOpened;
        }

        // =====================================================================
        // MENU SHORTCUTS
        // =====================================================================
        [MenuItem("All of the Lights/Floor Preview/Open Preview Window", priority = 10)]
        public static void OpenWindow()
        {
            var win = GetWindow<FloorPreviewWindow>("Floor Preview");
            win.minSize = new Vector2(280f, 340f);
            win.Show();
        }

        [MenuItem("All of the Lights/Floor Preview/Clear Preview", priority = 20)]
        public static void ClearPreviewMenu() => ClearPreview(persistNone: true);

        [MenuItem("All of the Lights/Floor Preview/Stack All Floors (Building View)", priority = 21)]
        public static void StackAllMenu() => PreviewStackAll();

        [MenuItem("All of the Lights/Floor Preview/Preview Hotel Lobby", priority = 40)]
        public static void PreviewLobbyMenu() => PreviewSingleByIndex(0);

        [MenuItem("All of the Lights/Floor Preview/Preview Floor 1", priority = 41)]
        public static void PreviewFloor1Menu() => PreviewSingleByIndex(1);

        [MenuItem("All of the Lights/Floor Preview/Preview Floor 2", priority = 42)]
        public static void PreviewFloor2Menu() => PreviewSingleByIndex(2);

        [MenuItem("All of the Lights/Floor Preview/Preview Floor 3", priority = 43)]
        public static void PreviewFloor3Menu() => PreviewSingleByIndex(3);

        // =====================================================================
        // PUBLIC STATIC API (callable from Menu, Window, or CLI verification)
        // =====================================================================
        public static void RefreshFloorDefs()
        {
            _cachedDefs.Clear();
            if (!Directory.Exists(FloorSoDir)) return;

            string[] guids = AssetDatabase.FindAssets("t:FloorDefinitionSO", new[] { FloorSoDir });
            var paths = new List<string>(guids.Length);
            foreach (string guid in guids)
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths.Sort(System.StringComparer.OrdinalIgnoreCase);

            foreach (string p in paths)
            {
                var def = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(p);
                if (def != null && def.layoutPrefab != null)
                    _cachedDefs.Add(def);
            }
        }

        public static string PreviewSingleByIndex(int index, bool frameCamera = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return "SKIP: Exit Play Mode before previewing floors.";

            ExitPrefabStageIfOpen();
            RefreshFloorDefs();
            if (index < 0 || index >= _cachedDefs.Count)
                return $"ERROR: Floor index {index} out of range (count={_cachedDefs.Count}).";

            EditorPrefs.SetInt(PrefKeyMode, (int)PreviewMode.Single);
            EditorPrefs.SetInt(PrefKeyIndex, index);
            return RebuildPreview(frameCamera);
        }

        public static string PreviewStackAll(bool frameCamera = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return "SKIP: Exit Play Mode before previewing floors.";

            ExitPrefabStageIfOpen();
            EditorPrefs.SetInt(PrefKeyMode, (int)PreviewMode.StackAll);
            return RebuildPreview(frameCamera);
        }

        public static void ClearPreview(bool persistNone = false)
        {
            if (persistNone)
                EditorPrefs.SetInt(PrefKeyMode, (int)PreviewMode.None);

            ExitPrefabStageIfOpen();
            DestroyExistingPreviewRoots();
            SceneView.RepaintAll();
        }

        public static void ExitPrefabStageIfOpen()
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
                StageUtility.GoToMainStage();
        }

        public static void SetHideCeilings(bool hide)
        {
            EditorPrefs.SetBool(PrefKeyHideCeilings, hide);
            ApplyPreviewDisplayOptions();
            SceneView.RepaintAll();
        }

        public static string RebuildPreview(bool frameCamera = false)
        {
            DestroyExistingPreviewRoots();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return "Cleared (Play Mode active).";

            var mode = (PreviewMode)EditorPrefs.GetInt(PrefKeyMode, (int)PreviewMode.None);
            if (mode == PreviewMode.None)
                return "Preview cleared (None).";

            RefreshFloorDefs();
            if (_cachedDefs.Count == 0)
                return "No FloorDefinitionSO assets with prefabs found.";

            var root = new GameObject(PreviewRootName);
            root.tag = "EditorOnly";
            root.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;

            int activeIndex = Mathf.Clamp(EditorPrefs.GetInt(PrefKeyIndex, 0), 0, _cachedDefs.Count - 1);
            float spacing = Mathf.Clamp(EditorPrefs.GetFloat(PrefKeyStackSpacing, 4.4f), 3.4f, 12f);
            bool hideCeilings = EditorPrefs.GetBool(PrefKeyHideCeilings, false);
            bool stackLights = EditorPrefs.GetBool(PrefKeyStackLights, true);

            var combinedBounds = new Bounds();
            bool hasBounds = false;
            int spawned = 0;

            if (mode == PreviewMode.Single)
            {
                var def = _cachedDefs[activeIndex];
                var inst = InstantiateFloorPreview(def, root.transform, Vector3.zero, hideCeilings, enableLights: true);
                if (inst != null)
                {
                    spawned++;
                    AccumulateBounds(inst, ref combinedBounds, ref hasBounds);
                }
            }
            else if (mode == PreviewMode.StackAll)
            {
                for (int i = 0; i < _cachedDefs.Count; i++)
                {
                    var def = _cachedDefs[i];
                    var offset = new Vector3(0f, i * spacing, 0f);
                    var inst = InstantiateFloorPreview(def, root.transform, offset, hideCeilings, enableLights: stackLights);
                    if (inst != null)
                    {
                        spawned++;
                        AccumulateBounds(inst, ref combinedBounds, ref hasBounds);
                    }
                }
            }

            if (frameCamera && hasBounds && SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.Frame(combinedBounds, instant: true);
            }

            SceneView.RepaintAll();
            return $"Preview active: mode={mode}, floors={spawned}, hideCeilings={hideCeilings}, stackLights={stackLights}";
        }

        // =====================================================================
        // EDITOR WINDOW GUI
        // =====================================================================
        private void OnEnable()
        {
            RefreshFloorDefs();
        }

        private void OnGUI()
        {
            RefreshFloorDefs();

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Hybrid Floor Previewer", EditorStyles.boldLabel);

            var activeStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (activeStage != null)
            {
                EditorGUILayout.HelpBox(
                    $"Currently inside Prefab Edit Mode:\n{Path.GetFileName(activeStage.assetPath)}\n" +
                    "Preview buttons will automatically return to the main scene.",
                    MessageType.Warning);
                GUI.backgroundColor = new Color(1f, 0.85f, 0.45f);
                if (GUILayout.Button("Exit Prefab Edit Mode (Back to Scene)", GUILayout.Height(30f)))
                    StageUtility.GoToMainStage();
                GUI.backgroundColor = Color.white;
                EditorGUILayout.Space(4f);
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "Edit Mode: preview any floor or stack the whole building.\n" +
                    "Play Mode & Build: auto-cleared (100% dynamic runtime).",
                    MessageType.Info);
            }

            var mode = (PreviewMode)EditorPrefs.GetInt(PrefKeyMode, (int)PreviewMode.None);
            int activeIndex = EditorPrefs.GetInt(PrefKeyIndex, 0);
            bool hideCeilings = EditorPrefs.GetBool(PrefKeyHideCeilings, false);
            float spacing = EditorPrefs.GetFloat(PrefKeyStackSpacing, 4.4f);
            bool stackLights = EditorPrefs.GetBool(PrefKeyStackLights, true);
            bool restoreAfterPlay = EditorPrefs.GetBool(PrefKeyRestoreAfterPlay, true);

            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = mode == PreviewMode.None ? new Color(0.65f, 0.85f, 1f) : Color.white;
            if (GUILayout.Button("Clear", GUILayout.Height(26f)))
                ClearPreview(persistNone: true);

            GUI.backgroundColor = mode == PreviewMode.StackAll ? new Color(0.55f, 0.95f, 0.72f) : Color.white;
            if (GUILayout.Button("Stack All Floors", GUILayout.Height(26f)))
                PreviewStackAll(frameCamera: true);
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField($"Floors ({_cachedDefs.Count})", EditorStyles.boldLabel);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            for (int i = 0; i < _cachedDefs.Count; i++)
            {
                var def = _cachedDefs[i];
                bool isSelected = mode == PreviewMode.Single && activeIndex == i;

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUI.backgroundColor = isSelected ? new Color(0.55f, 0.95f, 0.72f) : Color.white;
                string label = $"[{def.floorDisplayCode}] {def.floorTitle}";
                if (GUILayout.Button(label, GUILayout.Height(24f)))
                    PreviewSingleByIndex(i, frameCamera: false);
                GUI.backgroundColor = Color.white;

                if (GUILayout.Button("Frame", GUILayout.Width(52f), GUILayout.Height(24f)))
                    PreviewSingleByIndex(i, frameCamera: true);

                if (GUILayout.Button(new GUIContent("Open", "Opens this floor prefab in isolation mode. Click 'Exit Prefab Edit Mode' or '<' in Hierarchy to return."), GUILayout.Width(48f), GUILayout.Height(24f)))
                    AssetDatabase.OpenAsset(def.layoutPrefab);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("View Options (Preview Only)", EditorStyles.boldLabel);

            bool newHide = EditorGUILayout.Toggle("Hide Ceilings (Cutaway)", hideCeilings);
            if (newHide != hideCeilings) SetHideCeilings(newHide);

            float newSpacing = EditorGUILayout.Slider("Stack Y-Spacing (m)", spacing, 3.4f, 10.0f);
            if (!Mathf.Approximately(newSpacing, spacing))
            {
                EditorPrefs.SetFloat(PrefKeyStackSpacing, newSpacing);
                if (mode == PreviewMode.StackAll) RebuildPreview(frameCamera: false);
            }

            bool newStackLights = EditorGUILayout.Toggle("Stack Lights Enabled", stackLights);
            if (newStackLights != stackLights)
            {
                EditorPrefs.SetBool(PrefKeyStackLights, newStackLights);
                if (mode == PreviewMode.StackAll) RebuildPreview(frameCamera: false);
            }

            bool newRestore = EditorGUILayout.Toggle("Restore After Play Mode", restoreAfterPlay);
            if (newRestore != restoreAfterPlay)
                EditorPrefs.SetBool(PrefKeyRestoreAfterPlay, newRestore);

            EditorGUILayout.Space(4f);
            if (GUILayout.Button("Refresh Floor List"))
            {
                RefreshFloorDefs();
                if (mode != PreviewMode.None) RebuildPreview(frameCamera: false);
            }
        }

        // =====================================================================
        // HELPERS & LIFECYCLE SAFETY HOOKS
        // =====================================================================
        private static GameObject InstantiateFloorPreview(
            FloorDefinitionSO def,
            Transform parent,
            Vector3 localOffset,
            bool hideCeilings,
            bool enableLights)
        {
            var inst = PrefabUtility.InstantiatePrefab(def.layoutPrefab, parent) as GameObject;
            if (inst == null) return null;

            inst.name = $"[Preview] {def.floorDisplayCode} — {def.floorTitle}";
            inst.transform.localPosition = localOffset;
            inst.transform.localRotation = Quaternion.identity;

            // Mark entire preview hierarchy non-saved & EditorOnly so Unity can never persist it
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.tag = "EditorOnly";
                t.gameObject.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            }

            if (hideCeilings)
            {
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.gameObject.name == "CeilingSlab")
                        r.enabled = false;
                }
            }

            if (!enableLights)
            {
                foreach (var l in inst.GetComponentsInChildren<Light>(true))
                    l.enabled = false;
            }

            return inst;
        }

        private static void ApplyPreviewDisplayOptions()
        {
            var root = GameObject.Find(PreviewRootName);
            if (root == null) return;

            bool hideCeilings = EditorPrefs.GetBool(PrefKeyHideCeilings, false);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.name == "CeilingSlab")
                    r.enabled = !hideCeilings;
            }
        }

        private static void DestroyExistingPreviewRoots()
        {
            // CRITICAL: HideFlags.DontSave moves objects into Unity's unnamed hidden scene (scene.name == ""),
            // which SceneManager.GetSceneAt(i) NEVER sees! Always scan Resources.FindObjectsOfTypeAll!
            var toDestroy = new List<GameObject>();
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go == null || EditorUtility.IsPersistent(go)) continue;
                if (go.name == PreviewRootName && go.transform.parent == null)
                    toDestroy.Add(go);
            }

            foreach (var go in toDestroy)
                DestroyImmediate(go);
        }

        private static void AccumulateBounds(GameObject go, ref Bounds combined, ref bool hasBounds)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled) continue;
                if (!hasBounds) { combined = r.bounds; hasBounds = true; }
                else combined.Encapsulate(r.bounds);
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.EnteredPlayMode)
            {
                // Guarantee zero preview bleed into Play Mode!
                DestroyExistingPreviewRoots();
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                if (EditorPrefs.GetBool(PrefKeyRestoreAfterPlay, true))
                {
                    EditorApplication.delayCall += () =>
                    {
                        if (!EditorApplication.isPlayingOrWillChangePlaymode)
                            RebuildPreview(frameCamera: false);
                    };
                }
            }
        }

        private static void OnSceneSaving(Scene scene, string path)
        {
            _suppressRestoreOnSave = HasAnyPreviewRoot();
            DestroyExistingPreviewRoots();
        }

        private static bool HasAnyPreviewRoot()
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go != null && !EditorUtility.IsPersistent(go) && go.name == PreviewRootName)
                    return true;
            }
            return false;
        }

        private static void OnSceneSaved(Scene scene)
        {
            if (_suppressRestoreOnSave)
            {
                _suppressRestoreOnSave = false;
                EditorApplication.delayCall += () =>
                {
                    if (!EditorApplication.isPlayingOrWillChangePlaymode)
                        RebuildPreview(frameCamera: false);
                };
            }
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (GameObject.Find("ActiveFloorContainer") != null &&
                EditorPrefs.GetInt(PrefKeyMode, (int)PreviewMode.None) != (int)PreviewMode.None)
            {
                EditorApplication.delayCall += () =>
                {
                    if (!EditorApplication.isPlayingOrWillChangePlaymode)
                        RebuildPreview(frameCamera: false);
                };
            }
        }
    }
}

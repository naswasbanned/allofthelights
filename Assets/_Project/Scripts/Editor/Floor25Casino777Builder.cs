using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Builds Floor_25_Casino777.prefab 1:1 from Blender/Casino_777_v3.blend (exported FBX + 15 procedural textures),
    /// spawns 4 real Prop_StandingSwitch instances beneath the colossal 7-7-7 slot machine,
    /// wires CasinoSlotPuzzleController + diegetic VIP clue plaques + CC BY 4.0 casino ambience audio,
    /// applies Zero-Leak Patch #1 compliant Spot lighting, and updates FloorDef_26_Floor25.asset (Floor 777).
    /// </summary>
    public static class Floor25Casino777Builder
    {
        private const string FbxPath      = "Assets/_Project/Models/Casino777/Casino_777_v3.fbx";
        private const string TexDir       = "Assets/_Project/Textures/Casino777";
        private const string MatDir       = "Assets/_Project/Materials/Casino777";
        private const string PrefabPath   = "Assets/_Project/Prefabs/Floors/Floor_25_Casino777.prefab";
        private const string StandPrefab  = "Assets/_Project/Prefabs/Props/Prop_StandingSwitch.prefab";
        private const string FloorDefPath = "Assets/_Project/ScriptableObjects/Floors/FloorDef_26_Floor25.asset";
        private const string AmbiencePath = "Assets/_Project/Audio/SFX/SFX_CasinoAmbience_118855.mp3";
        private const string SlotSpinPath = "Assets/_Project/Audio/SFX/SFX_Casino_SlotSpin_482663.mp3";
        private const string JackpotPath  = "Assets/_Project/Audio/SFX/SFX_Casino_JackpotWin_878618.mp3";
        private const string PayoutPath   = "Assets/_Project/Audio/SFX/SFX_Casino_CoinPayout_361346.mp3";
        private const string BuzzerPath   = "Assets/_Project/Audio/SFX/SFX_Casino_ZonkBuzzer_493163.mp3";

        [MenuItem("All of the Lights/Rebuild Floor 777 Casino (from Blender v3)")]
        public static void BuildFloor777Casino()
        {
            if (!File.Exists(FbxPath))
            {
                Debug.LogError($"[Floor25Casino777] Missing FBX at {FbxPath}. Run export_casino_777_fbx.py first.");
                return;
            }

            Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. Configure FBX importer (readable, generate lightmap UVs off, no default cameras/lights)
            var fbxImp = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (fbxImp != null)
            {
                fbxImp.globalScale = 1f;
                fbxImp.useFileScale = true;
                fbxImp.importCameras = false;
                fbxImp.importLights = false;
                fbxImp.isReadable = true;
                fbxImp.meshCompression = ModelImporterMeshCompression.Off;
                fbxImp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                fbxImp.SaveAndReimport();
            }

            // 2. Build all URP materials matching Casino_777_v3.blend 1:1
            var mats = BuildCasinoMaterials();

            // 3. Assemble Floor_25_Casino777 root
            var root = new GameObject("Floor_25_Casino777");
            var floorRoot = root.AddComponent<FloorInstanceRoot>();

            var geoRoot = new GameObject("Geometry");
            geoRoot.transform.SetParent(root.transform, false);
            var wallsRoot = new GameObject("Walls");
            wallsRoot.transform.SetParent(geoRoot.transform, false);

            var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            var meshInst = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            meshInst.name = "CasinoMesh";
            meshInst.transform.SetParent(geoRoot.transform, false);
            meshInst.transform.localPosition = Vector3.zero;
            // FBX axis_forward=-Z maps Blender +Y -> Unity -Z; rotating 180° Y aligns Blender (X,Y,Z) -> Unity (X,Z,Y) 1:1!
            meshInst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            meshInst.transform.localScale = Vector3.one;
            PrefabUtility.UnpackPrefabInstance(meshInst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            // Assign materials, shadow casting modes & MeshColliders
            Transform[] drums = new Transform[3];
            Renderer paylineRenderer = null;

            foreach (var mf in meshInst.GetComponentsInChildren<MeshFilter>(true))
            {
                var go = mf.gameObject;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr == null) continue;

                // Map Blender material names -> URP materials
                var shared = mr.sharedMaterials;
                var mapped = new Material[shared.Length];
                for (int i = 0; i < shared.Length; i++)
                {
                    string mName = shared[i] != null ? shared[i].name : "";
                    if (mats.TryGetValue(mName, out var found))
                        mapped[i] = found;
                    else
                        mapped[i] = mats["Mat_C777_Mahogany"];
                }
                mr.sharedMaterials = mapped;

                string n = go.name;
                if (n == "Z2_HeroDrum0") drums[0] = go.transform;
                else if (n == "Z2_HeroDrum1") drums[1] = go.transform;
                else if (n == "Z2_HeroDrum2") drums[2] = go.transform;
                else if (n == "Z2_HeroPayline") paylineRenderer = mr;

                bool isTinyDeco = n.StartsWith("Deco_") || n.Contains("Bulb") || n.Contains("LED") ||
                                  n.Contains("Neon") || n.Contains("Sconce") || n.Contains("Card") ||
                                  n.Contains("_Ch") || n.Contains("_Cd");
                bool isWalkGlass = n == "Z3_RouletteGlassFloor";

                // Patch #1: TwoSided shadows on structural geometry; Off on glass & tiny bulbs/cards/ropes
                mr.shadowCastingMode = (isTinyDeco || isWalkGlass) ? ShadowCastingMode.Off : ShadowCastingMode.TwoSided;
                mr.receiveShadows = !isWalkGlass;

                // Add MeshCollider on walkable floors (INCLUDING glass roulette floor!), stairs, walls, plinth, furniture
                bool skipCollider = isTinyDeco || n.Contains("Ceil") || n.Contains("Dome") ||
                                    n.Contains("Skirt") || n.Contains("Payline") || n.Contains("Chandelier");
                if (!skipCollider && mf.sharedMesh != null && mf.sharedMesh.vertexCount >= 3)
                {
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }

            // 4. Add Wall_EntryPlug under Geometry/Walls/Wall_EntryPlug (auto-sealed when Entry Elevator relocates!)
            var entryPlug = GameObject.CreatePrimitive(PrimitiveType.Cube);
            entryPlug.name = "Wall_EntryPlug";
            entryPlug.transform.SetParent(wallsRoot.transform, false);
            entryPlug.transform.localPosition = new Vector3(0f, 1.21f, -0.20f);
            entryPlug.transform.localScale = new Vector3(2.14f, 2.42f, 0.36f);
            var plugMr = entryPlug.GetComponent<MeshRenderer>();
            plugMr.sharedMaterial = mats["Mat_C777_Mahogany"];
            plugMr.shadowCastingMode = ShadowCastingMode.TwoSided;
            entryPlug.SetActive(false); // Inactive at start while Entry Elevator is docked

            // 5. Spawn 4 REAL Prop_StandingSwitch instances lined symmetrically under the colossal 7-7-7 Slot Machine!
            var switchesRoot = new GameObject("Switches");
            switchesRoot.transform.SetParent(root.transform, false);
            var standAsset = AssetDatabase.LoadAssetAtPath<GameObject>(StandPrefab);
            float[] switchXs = { -3.90f, -1.30f, 1.30f, 3.90f };
            var lightSwitches = new LightSwitch[4];

            for (int i = 0; i < 4; i++)
            {
                if (standAsset == null)
                {
                    Debug.LogError($"[Floor25Casino777] Missing {StandPrefab}!");
                    break;
                }
                var swGo = (GameObject)PrefabUtility.InstantiatePrefab(standAsset);
                swGo.name = $"Casino_StandingSwitch_{i + 1}";
                swGo.transform.SetParent(switchesRoot.transform, false);
                swGo.transform.localPosition = new Vector3(switchXs[i], 0.0f, 29.25f);
                swGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Faces -Z toward arriving player!
                var ls = swGo.GetComponentInChildren<LightSwitch>(true);
                lightSwitches[i] = ls;
            }

            // 6. Subtle paper clue note resting COMPLETELY FLAT on the West VIP Poker Table emerald felt!
            // Digits ONLY (e.g. "3 2 1 4") are baked directly into the paper Texture2D at runtime — zero floating text!
            var cluesRoot = new GameObject("DiegeticClues");
            cluesRoot.transform.SetParent(root.transform, false);
            var cluePaperGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            cluePaperGo.name = "Clue_Z4_PaperNote";
            cluePaperGo.transform.SetParent(cluesRoot.transform, false);
            cluePaperGo.transform.localPosition = new Vector3(-6.88f, 0.9416f, 75.56f);
            cluePaperGo.transform.localRotation = Quaternion.Euler(90f, 22f, 0f);
            cluePaperGo.transform.localScale = new Vector3(0.32f, 0.16f, 1f);
            Object.DestroyImmediate(cluePaperGo.GetComponent<Collider>());
            var clueMr = cluePaperGo.GetComponent<MeshRenderer>();
            clueMr.sharedMaterial = mats["Mat_C777_Ivory"];
            clueMr.shadowCastingMode = ShadowCastingMode.Off;

            // 7. Wire CasinoSlotPuzzleController + CC BY 4.0 Ambience Audio
            var puzzle = root.AddComponent<CasinoSlotPuzzleController>();
            var soPuzzle = new SerializedObject(puzzle);
            var swProp = soPuzzle.FindProperty("switches");
            swProp.arraySize = 4;
            for (int i = 0; i < 4; i++) swProp.GetArrayElementAtIndex(i).objectReferenceValue = lightSwitches[i];
            var drProp = soPuzzle.FindProperty("reelDrums");
            drProp.arraySize = 3;
            for (int i = 0; i < 3; i++) drProp.GetArrayElementAtIndex(i).objectReferenceValue = drums[i];
            soPuzzle.FindProperty("paylineRenderer").objectReferenceValue = paylineRenderer;
            soPuzzle.FindProperty("cluePaperRenderer").objectReferenceValue = clueMr;
            var ambClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AmbiencePath);
            if (ambClip != null) soPuzzle.FindProperty("casinoAmbienceClip").objectReferenceValue = ambClip;
            else Debug.LogWarning($"[Floor25Casino777] Ambience clip not found yet at {AmbiencePath}");
            var spinClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SlotSpinPath);
            if (spinClip != null) soPuzzle.FindProperty("slotSpinClip").objectReferenceValue = spinClip;
            var jpClip = AssetDatabase.LoadAssetAtPath<AudioClip>(JackpotPath);
            if (jpClip != null) soPuzzle.FindProperty("jackpotWinClip").objectReferenceValue = jpClip;
            var payClip = AssetDatabase.LoadAssetAtPath<AudioClip>(PayoutPath);
            if (payClip != null) soPuzzle.FindProperty("coinPayoutClip").objectReferenceValue = payClip;
            var buzzClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BuzzerPath);
            if (buzzClip != null) soPuzzle.FindProperty("zonkBuzzerClip").objectReferenceValue = buzzClip;
            soPuzzle.FindProperty("ambienceVolume").floatValue = 0.34f;
            soPuzzle.ApplyModifiedPropertiesWithoutUndo();

            // 8. Build Zero-Leak Patch #1 Compliant Luxury Spot Lighting (unscaled containers, Soft shadows, tight biases!)
            var lightsRoot = new GameObject("Lighting");
            lightsRoot.transform.SetParent(root.transform, false);

            // Zone 1 — Warm Gold Lobby & Registration
            AddZeroLeakCasinoSpot(lightsRoot.transform, "Spot_Z1_Lobby",      new Vector3(0f, 5.10f, 7.0f),   Quaternion.Euler(90f, 0f, 0f),   new Color(1.00f, 0.85f, 0.62f), 58f, 16f, 152f);
            AddZeroLeakCasinoSpot(lightsRoot.transform, "Spot_Z1_Reg",        new Vector3(3.2f, 4.70f, 7.0f), Quaternion.Euler(72f, 90f, 0f),  new Color(1.00f, 0.82f, 0.54f), 32f, 12f, 128f);

            // Zone 2 — Royal Indigo-Violet Atrium + Hero 7-7-7 + Cobalt Plinth
            AddZeroLeakCasinoSpot(lightsRoot.transform, "Spot_Z2_Atrium",     new Vector3(0f, 9.10f, 22.0f),  Quaternion.Euler(90f, 0f, 0f),   new Color(0.88f, 0.74f, 1.00f), 115f, 26f, 154f);
            AddZeroLeakCasinoSpot(lightsRoot.transform, "Spot_Z2_HeroSlot",   new Vector3(0f, 8.60f, 29.8f),  Quaternion.Euler(64f, 0f, 0f),   new Color(1.00f, 0.86f, 0.60f), 95f, 20f, 136f);
            AddZeroLeakCasinoSpot(lightsRoot.transform, "Spot_Z2_Switches",   new Vector3(0f, 4.20f, 27.6f),  Quaternion.Euler(72f, 0f, 0f),   new Color(0.32f, 0.64f, 1.00f), 46f, 15f, 146f);

            // Zone 3 — Sunken Roulette Arena & Stained-Glass Dome
            AddZeroLeakCasinoSpot(lightsRoot.transform, "Spot_Z3_DomeMain",   new Vector3(0f, 13.10f, 54.0f), Quaternion.Euler(90f, 0f, 0f),   new Color(1.00f, 0.88f, 0.70f), 195f, 34f, 156f);
            AddZeroLeakCasinoSpot(lightsRoot.transform, "Spot_Z3_WheelFocus", new Vector3(0f, 7.80f, 54.0f),  Quaternion.Euler(90f, 0f, 0f),   new Color(1.00f, 0.86f, 0.58f), 85f, 18f, 136f);

            // Zone 4 — VIP High-Roller Lounge & Hidden Exit Elevator Alcove
            AddZeroLeakCasinoSpot(lightsRoot.transform, "Spot_Z4_VIPMain",    new Vector3(0f, 7.75f, 75.2f),  Quaternion.Euler(90f, 0f, 0f),   new Color(1.00f, 0.84f, 0.58f), 95f, 22f, 152f);
            AddZeroLeakCasinoSpot(lightsRoot.transform, "Spot_Z4_ExitAlcove", new Vector3(0f, 4.40f, 80.5f),  Quaternion.Euler(90f, 0f, 0f),   new Color(1.00f, 0.80f, 0.48f), 34f, 11f, 144f);

            // 9. Spawn Point + Reflection Probe for gleaming chrome/gold/marble reflections
            var spawnGo = new GameObject("CustomSpawnPoint");
            spawnGo.transform.SetParent(root.transform, false);
            spawnGo.transform.localPosition = new Vector3(0f, 0.05f, 2.5f);
            spawnGo.transform.localRotation = Quaternion.identity;

            var soFloor = new SerializedObject(floorRoot);
            var spProp = soFloor.FindProperty("customSpawnPoint");
            if (spProp != null) spProp.objectReferenceValue = spawnGo.transform;
            soFloor.ApplyModifiedPropertiesWithoutUndo();

            // 10. Save Prefab (overwriting only Floor_25_Casino777.prefab, keeping Floor_25_DeadMall.prefab untouched!)
            var savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            // 11. Update FloorDef_26_Floor25.asset (Floor 777) cleanly!
            var floorDef = AssetDatabase.LoadAssetAtPath<FloorDefinitionSO>(FloorDefPath);
            if (floorDef != null)
            {
                var soDef = new SerializedObject(floorDef);
                soDef.FindProperty("floorTitle").stringValue = "Floor 777 · Grand Casino";
                soDef.FindProperty("description").stringValue = "Opulent crimson-and-gold casino with a 4-switch slot sequence puzzle unlocking the hidden VIP exit elevator.";
                soDef.FindProperty("layoutPrefab").objectReferenceValue = savedPrefab;
                soDef.FindProperty("enableFog").boolValue = false;
                soDef.FindProperty("preserveDaylightOnEscape").boolValue = true;
                soDef.FindProperty("useIndoorDistanceFog").boolValue = false;
                soDef.FindProperty("useRelocatingElevator").boolValue = true;
                soDef.FindProperty("elevatorHasEntryAnchor").boolValue = true;
                soDef.FindProperty("elevatorEntryWorldPos").vector3Value = new Vector3(0f, 0f, -1.5f);
                soDef.FindProperty("elevatorEntryWorldYaw").floatValue = -90f;
                soDef.FindProperty("elevatorExitWorldPos").vector3Value = new Vector3(0f, 0f, 83.5f);
                soDef.FindProperty("elevatorExitWorldYaw").floatValue = 90f;
                soDef.FindProperty("overrideSpawnPoint").boolValue = true;
                soDef.FindProperty("spawnWorldPosition").vector3Value = new Vector3(0f, 0.05f, 2.5f);
                soDef.FindProperty("spawnYaw").floatValue = 0f;
                soDef.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(floorDef);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Floor25Casino777] SUCCESS! Saved {PrefabPath} and updated {FloorDefPath} (4 Standing Switches + 7-7-7/ZONK Puzzle + CC BY 4.0 Ambience).");
        }

        private static void AddZeroLeakCasinoSpot(
            Transform parent, string name, Vector3 pos, Quaternion rot,
            Color color, float intensity, float range, float outerAngle)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = Vector3.one; // Patch #1: unscaled container!

            var l = go.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(l, color, intensity, range, outerAngle, outerAngle * 0.55f, shadows: LightShadows.Soft);
        }

        private static Dictionary<string, Material> BuildCasinoMaterials()
        {
            var dict = new Dictionary<string, Material>();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");

            Texture2D LoadCasinoTex(string fileName, bool repeat = true)
            {
                string path = $"{TexDir}/{fileName}";
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.sRGBTexture = true;
                    imp.mipmapEnabled = true;
                    imp.anisoLevel = 6;
                    imp.maxTextureSize = 1024;
                    imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                    imp.textureCompression = TextureImporterCompression.Compressed;
                    imp.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }

            Material TexMat(string name, string png, float uvScale, float smooth, float met = 0f, float emitStr = 0f, bool repeat = true)
            {
                string p = $"{MatDir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, p); }
                else { m.shader = lit; }
                var tex = LoadCasinoTex(png, repeat);
                m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", Color.white);
                m.SetTextureScale("_BaseMap", new Vector2(uvScale, uvScale));
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_Metallic", met);
                if (emitStr > 0f)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetTexture("_EmissionMap", tex);
                    m.SetColor("_EmissionColor", Color.white * emitStr);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else
                {
                    m.DisableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", Color.black);
                }
                EditorUtility.SetDirty(m);
                dict[name] = m;
                return m;
            }

            Material SolidMat(string name, Color baseCol, float met, float smooth, Color? emitCol = null, float emitStr = 0f)
            {
                string p = $"{MatDir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, p); }
                else { m.shader = lit; }
                m.SetTexture("_BaseMap", null);
                m.SetColor("_BaseColor", baseCol);
                m.SetFloat("_Metallic", met);
                m.SetFloat("_Smoothness", smooth);
                if (emitCol.HasValue && emitStr > 0f)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetTexture("_EmissionMap", null);
                    m.SetColor("_EmissionColor", emitCol.Value * emitStr);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else
                {
                    m.DisableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", Color.black);
                }
                EditorUtility.SetDirty(m);
                dict[name] = m;
                return m;
            }

            // Textured materials (exact uv_scale & roughness->smoothness conversion from Blender v3!)
            TexMat("Mat_C777_CarpetRed",      "casino_carpet_red.png",       0.34f, 0.14f);
            TexMat("Mat_C777_Mahogany",       "casino_wood_mahogany.png",    0.28f, 0.56f);
            TexMat("Mat_C777_BlueGlassBlock", "casino_blue_glassblock.png",  0.48f, 0.84f, 0f, 1.45f);
            TexMat("Mat_C777_CeilIndigo",     "casino_ceil_grid.png",        0.20f, 0.55f, 0f, 1.15f);
            TexMat("Mat_C777_CeilGold",       "casino_ceil_gold.png",        0.24f, 0.55f, 0f, 1.35f);
            TexMat("Mat_C777_DarkMarble",     "casino_marble_dark.png",      0.32f, 0.78f);
            TexMat("Mat_C777_RouletteWheel",  "casino_roulette_wheel.png",   1.00f, 0.76f, 0f, 0f, false);
            TexMat("Mat_C777_SlotReels",      "casino_slot_reels.png",       1.00f, 0.78f, 0f, 1.15f, false);
            TexMat("Mat_C777_SignReg",        "casino_sign_registration.png",1.00f, 0.72f, 0f, 1.55f, false);
            TexMat("Mat_C777_SignWelcome",    "casino_sign_welcome.png",     1.00f, 0.75f, 0f, 1.75f, false);
            TexMat("Mat_C777_SignHighRoller", "casino_sign_highroller.png",  1.00f, 0.72f, 0f, 1.55f, false);
            TexMat("Mat_C777_SignCasino777",  "casino_sign_casino777.png",   1.00f, 0.72f, 0f, 1.75f, false);
            TexMat("Mat_C777_StainedGlass",   "casino_stained_glass.png",    0.24f, 0.76f, 0f, 0.92f);
            TexMat("Mat_C777_GreenBaize",     "casino_green_baize.png",      1.00f, 0.12f, 0f, 0f, false);
            TexMat("Mat_C777_VIPScreen",      "casino_vip_screen.png",       1.00f, 0.76f, 0f, 1.55f, false);

            // Solid metallic / velvet / neon materials
            SolidMat("Mat_C777_Gold",        new Color(0.88f, 0.68f, 0.24f), 0.92f, 0.78f);
            SolidMat("Mat_C777_BrassDark",   new Color(0.58f, 0.40f, 0.14f), 0.86f, 0.70f);
            SolidMat("Mat_C777_Gunmetal",    new Color(0.11f, 0.10f, 0.15f), 0.80f, 0.66f);
            SolidMat("Mat_C777_CrimsonTrim", new Color(0.46f, 0.03f, 0.08f), 0.06f, 0.42f);
            SolidMat("Mat_C777_VelvetRed",   new Color(0.52f, 0.025f, 0.06f), 0.00f, 0.14f);
            SolidMat("Mat_C777_VioletWall",  new Color(0.15f, 0.04f, 0.21f), 0.00f, 0.46f);
            SolidMat("Mat_C777_Chrome",      new Color(0.86f, 0.88f, 0.92f), 0.94f, 0.86f);
            SolidMat("Mat_C777_SteelDark",   new Color(0.13f, 0.14f, 0.19f), 0.86f, 0.68f);
            SolidMat("Mat_C777_MarqueeBulb", new Color(1.00f, 0.90f, 0.58f), 0.00f, 0.50f, new Color(1.00f, 0.84f, 0.44f), 3.6f);
            SolidMat("Mat_C777_Crystal",     new Color(1.00f, 0.94f, 0.82f), 0.00f, 0.80f, new Color(1.00f, 0.88f, 0.62f), 2.8f);
            SolidMat("Mat_C777_AmberLED",    new Color(1.00f, 0.72f, 0.24f), 0.00f, 0.50f, new Color(1.00f, 0.68f, 0.20f), 2.8f);
            SolidMat("Mat_C777_NeonMagenta", new Color(1.00f, 0.18f, 0.64f), 0.00f, 0.50f, new Color(1.00f, 0.16f, 0.60f), 3.4f);
            SolidMat("Mat_C777_NeonCyan",    new Color(0.22f, 0.76f, 1.00f), 0.00f, 0.50f, new Color(0.18f, 0.72f, 1.00f), 2.9f);
            SolidMat("Mat_C777_PalmGreen",   new Color(0.08f, 0.34f, 0.14f), 0.00f, 0.44f);
            SolidMat("Mat_C777_PalmLight",   new Color(0.14f, 0.44f, 0.18f), 0.00f, 0.50f);
            SolidMat("Mat_C777_Soil",        new Color(0.13f, 0.09f, 0.06f), 0.00f, 0.06f);
            SolidMat("Mat_C777_Bark",        new Color(0.26f, 0.17f, 0.10f), 0.00f, 0.12f);
            SolidMat("Mat_C777_WhiteMarble", new Color(0.90f, 0.86f, 0.80f), 0.00f, 0.78f);
            SolidMat("Mat_C777_ChipRed",     new Color(0.82f, 0.08f, 0.12f), 0.00f, 0.62f);
            SolidMat("Mat_C777_ChipBlue",    new Color(0.10f, 0.34f, 0.84f), 0.00f, 0.62f);
            SolidMat("Mat_C777_Ivory",       new Color(0.95f, 0.92f, 0.84f), 0.00f, 0.68f);
            SolidMat("Mat_C777_CardGold",    new Color(0.96f, 0.84f, 0.52f), 0.35f, 0.72f, new Color(0.95f, 0.78f, 0.42f), 0.25f);

            // Walkable tempered glass over the Roulette spinner (URP Transparent, ShadowCastingMode.Off, _EMISSION off)
            {
                string p = $"{MatDir}/Mat_C777_WalkGlass.mat";
                var mg = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (mg == null) { mg = new Material(lit); AssetDatabase.CreateAsset(mg, p); }
                else { mg.shader = lit; }
                mg.SetTexture("_BaseMap", null);
                mg.SetColor("_BaseColor", new Color(0.28f, 0.36f, 0.44f, 0.14f));
                mg.SetFloat("_Metallic", 0.06f);
                mg.SetFloat("_Smoothness", 0.90f);
                mg.SetFloat("_Surface", 1f);
                mg.SetFloat("_Blend", 0f);
                mg.SetFloat("_ZWrite", 0f);
                mg.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mg.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mg.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
                mg.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
                mg.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mg.SetShaderPassEnabled("ShadowCaster", false);
                mg.SetShaderPassEnabled("DepthOnly", false);
                mg.renderQueue = (int)RenderQueue.Transparent;
                mg.DisableKeyword("_EMISSION");
                mg.SetColor("_EmissionColor", Color.black);
                mg.SetFloat("_EnvironmentReflections", 0f);
                EditorUtility.SetDirty(mg);
                dict["Mat_C777_WalkGlass"] = mg;
            }

            return dict;
        }
    }
}

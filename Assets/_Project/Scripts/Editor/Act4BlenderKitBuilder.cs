using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Imports Blender-authored essential Act 4 architectural hero assets & descending Abyss structures
    /// from Assets/_Project/Models/Act4/, remaps all material slots directly to our PBR Act 4 materials,
    /// and creates Act 4's colossal Exit-Room-style repeating Abyss Atrium Shafts + dense billowing cloud/smoke sea.
    /// </summary>
    public static partial class GreyboxCoreLoopBuilder
    {
        private const string Act4ModelDir = "Assets/_Project/Models/Act4";

        private static GameObject _mdlTelescope;
        private static GameObject _mdlTurbine;
        private static GameObject _mdlTowerCrane;
        private static GameObject _mdlWinchMachine;
        private static GameObject _mdlWaterTower;
        private static GameObject _mdlCobraLamp;
        private static GameObject _mdlVineCurtain;
        private static GameObject _mdlConcourseBench;
        private static GameObject _mdlAbyssWell;
        private static GameObject _mdlAbyssFoundation;
        private static GameObject _mdlRotundaRingFloor;

        private static Material _matAct4AbyssAtriumDay;
        private static Material _matAct4AbyssAtriumDusk;
        private static Material _matAct4CloudSeaDay;
        private static Material _matAct4CloudSeaDusk;
        private static Material _matAct4AbyssShadowVoid;

        private static Dictionary<string, Material> BuildAct4MaterialMap()
        {
            return new Dictionary<string, Material>
            {
                { "Mat_Concrete",       _matAct4Concrete },
                { "Mat_ConcreteDark",   _matAct4ConcreteDark },
                { "Mat_ConcreteWarm",   _matAct4ConcreteWarm },
                { "Mat_Steel",          _matAct4Steel },
                { "Mat_Brass",          _matAct4Brass },
                { "Mat_Rust",           _matAct4Rust },
                { "Mat_Dark",           _matAct4Dark },
                { "Mat_CraneYellow",    _matAct4CraneYellow },
                { "Mat_DomeGlass",      _matAct4DomeGlass },
                { "Mat_BeaconRed",      _matAct4BeaconRed },
                { "Mat_BeaconAmber",    _matAct4BeaconAmber },
                { "Mat_Moss",           _matAct4Moss },
                { "Mat_MossDark",       _matAct4MossDark },
                { "Mat_FixtureHousing", _matAct4FixtureHousing },
                { "Mat_FixtureLens",    _matAct4FixtureLens },
                { "Mat_Hazard",         _matAct4Hazard },
            };
        }

        private static GameObject ImportAct4Model(string fileName, Dictionary<string, Material> matMap)
        {
            string path = $"{Act4ModelDir}/{fileName}";
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[Act4BlenderKitBuilder] Missing model: {path}");
                return null;
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp != null)
            {
                imp.importNormals = ModelImporterNormals.Calculate;
                imp.normalSmoothingAngle = 35f;
                imp.isReadable = true;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
                foreach (var kv in matMap)
                {
                    if (kv.Value != null)
                        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                }
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static Texture2D GenerateCloudSeaTexture()
        {
            const int sz = 256;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    // Seamless periodic-like billowing multi-octave cloud noise
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float n1 = Mathf.Clamp01(Mathf.PerlinNoise(u * 4f + 2.3f, v * 4f + 5.7f));
                    float n2 = Mathf.Clamp01(Mathf.PerlinNoise(u * 9f + 11.1f, v * 9f + 3.4f));
                    float n3 = Mathf.Clamp01(Mathf.PerlinNoise(u * 18f + 7.9f, v * 18f + 14.2f));
                    float fbm = n1 * 0.56f + n2 * 0.30f + n3 * 0.14f;
                    // Radial edge soften so giant cloud slabs blend naturally into the sky horizon
                    float shade = Mathf.Lerp(0.68f, 1.0f, fbm);
                    float alpha = Mathf.SmoothStep(0.18f, 0.78f, fbm);
                    tex.SetPixel(x, y, new Color(shade, shade, shade, alpha));
                }
            }
            tex.Apply();
            return SaveAct4Texture("Act4_CloudSea.png", tex, srgb: true, wrap: TextureWrapMode.Repeat);
        }

        private static Material CreateCloudSeaMat(string path, Texture2D cloudTex, Color tint, Vector2 tiling, int queueOffset)
        {
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (urpUnlit == null) urpUnlit = Shader.Find("Universal Render Pipeline/Lit");
            var m = CreateOrUpdateCustomMat(path, urpUnlit);
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BaseMap", cloudTex);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent - 12 + queueOffset;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateAct4ExitAbyssMaterial(string path, Color topColor, Color midColor, Color voidColor, float topY, float bottomY, float fadePow)
        {
            var shader = Shader.Find("AllOfTheLights/AbyssAtriumLiminal");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = CreateOrUpdateCustomMat(path, shader);
            mat.SetColor("_TopColor", topColor);
            mat.SetColor("_MidColor", midColor);
            mat.SetColor("_VoidColor", voidColor);
            mat.SetFloat("_TopY", topY);
            mat.SetFloat("_BottomY", bottomY);
            mat.SetFloat("_FadePower", fadePow);
            mat.SetFloat("_RoomSeed", 0.45f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void PrepareAct4BlenderModels()
        {
            var map = BuildAct4MaterialMap();
            _mdlTelescope = ImportAct4Model("Act4_Telescope.obj", map);
            _mdlTurbine = ImportAct4Model("Act4_TurbineGenerator.obj", map);
            _mdlTowerCrane = ImportAct4Model("Act4_TowerCrane.obj", map);
            _mdlWinchMachine = ImportAct4Model("Act4_WinchMachine.obj", map);
            _mdlWaterTower = ImportAct4Model("Act4_WaterTower.obj", map);
            _mdlCobraLamp = ImportAct4Model("Act4_CobraStreetLamp.obj", map);
            _mdlVineCurtain = ImportAct4Model("Act4_VineCurtain.obj", map);
            _mdlConcourseBench = ImportAct4Model("Act4_ConcourseBench.obj", map);
            _mdlAbyssWell = ImportAct4Model("Act4_AbyssWell.obj", map);
            _mdlAbyssFoundation = ImportAct4Model("Act4_AbyssFoundation.obj", map);
            _mdlRotundaRingFloor = ImportAct4Model("Act4_RotundaRingFloor.obj", map);

            // Reuse Floor 13 Exit Room's exact AbyssAtriumLiminal shader scaled large for Act 4!
            _matAct4AbyssAtriumDay = CreateAct4ExitAbyssMaterial(
                $"{MatDir}/Mat_Act4_AbyssAtriumDay.mat",
                new Color(0.56f, 0.64f, 0.70f, 1f),
                new Color(0.14f, 0.19f, 0.25f, 1f),
                new Color(0.010f, 0.014f, 0.020f, 1f),
                topY: -1.5f, bottomY: 44.0f, fadePow: 1.40f);
            _matAct4AbyssAtriumDusk = CreateAct4ExitAbyssMaterial(
                $"{MatDir}/Mat_Act4_AbyssAtriumDusk.mat",
                new Color(0.24f, 0.22f, 0.29f, 1f),
                new Color(0.05f, 0.07f, 0.13f, 1f),
                new Color(0.004f, 0.006f, 0.010f, 1f),
                topY: -1.0f, bottomY: 40.0f, fadePow: 1.35f);

            // Dense billowing cloud/smoke sea layers + close dark abyssal shadow beneath buildings
            var cloudTex = GenerateCloudSeaTexture();
            _matAct4CloudSeaDay = CreateCloudSeaMat($"{MatDir}/Mat_Act4_CloudSeaDay.mat", cloudTex, ArtPalette.Hex("#B8CCD9", 0.76f), new Vector2(5f, 5f), 0);
            _matAct4CloudSeaDusk = CreateCloudSeaMat($"{MatDir}/Mat_Act4_CloudSeaDusk.mat", cloudTex, ArtPalette.Hex("#1A2232", 0.86f), new Vector2(5f, 5f), 0);
            _matAct4AbyssShadowVoid = CreateCloudSeaMat($"{MatDir}/Mat_Act4_AbyssShadowVoid.mat", cloudTex, ArtPalette.Hex("#030508", 0.90f), new Vector2(2f, 2f), -2);
        }

        private static GameObject SpawnAct4Model(
            GameObject asset,
            string name,
            Transform parent,
            Vector3 pos,
            Quaternion rot,
            float uniformScale = 1f,
            bool collider = false,
            bool castShadows = true,
            bool convexCollider = false)
        {
            if (asset == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = Vector3.one * uniformScale;

            var matMap = BuildAct4MaterialMap();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = castShadows ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
                var sm = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < sm.Length; i++)
                {
                    if (sm[i] == null) continue;
                    string mn = sm[i].name.Replace(" (Instance)", "").Trim();
                    if (matMap.TryGetValue(mn, out var targetMat) && targetMat != null)
                    {
                        sm[i] = targetMat;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = sm;

                if (collider)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        var mc = r.gameObject.GetComponent<MeshCollider>();
                        if (mc == null) mc = r.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                        mc.convex = convexCollider;
                    }
                }
            }
            return go;
        }

        /// <summary>
        /// Large-scale Act 4 adaptation of Floor 13's iconic Exit Room repeating AbyssAtriumLiminal shaft!
        /// Renders repeating inward-facing descending balcony tiers plunging straight down into pure pitch void (1 draw call!).
        /// </summary>
        private static void BuildLargeExitStyleAbyssShaft(Transform env, string assetName, Vector3 center, float innerW, float innerD, float topY, int tiers, bool isDusk)
        {
            string meshPath = $"Assets/_Project/Meshes/{assetName}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                Directory.CreateDirectory("Assets/_Project/Meshes");
                var verts = new List<Vector3>(8192);
                var norms = new List<Vector3>(8192);
                var tris = new List<int>(16384);

                float hw = innerW * 0.5f;
                float hd = innerD * 0.5f;
                float tierH = 4.2f;
                float slabT = 0.42f;
                float recess = 2.6f;
                float pierW = 0.65f;
                int baysX = Mathf.Max(4, Mathf.RoundToInt(innerW / 8f));
                int baysZ = Mathf.Max(4, Mathf.RoundToInt(innerD / 8f));

                void AddBox(Vector3 c, Vector3 s)
                {
                    Vector3 h = s * 0.5f;
                    Vector3 p000 = c + new Vector3(-h.x, -h.y, -h.z);
                    Vector3 p100 = c + new Vector3( h.x, -h.y, -h.z);
                    Vector3 p010 = c + new Vector3(-h.x,  h.y, -h.z);
                    Vector3 p110 = c + new Vector3( h.x,  h.y, -h.z);
                    Vector3 p001 = c + new Vector3(-h.x, -h.y,  h.z);
                    Vector3 p101 = c + new Vector3( h.x, -h.y,  h.z);
                    Vector3 p011 = c + new Vector3(-h.x,  h.y,  h.z);
                    Vector3 p111 = c + new Vector3( h.x,  h.y,  h.z);
                    void Quad(Vector3 a, Vector3 b, Vector3 q, Vector3 d, Vector3 n)
                    {
                        int idx = verts.Count;
                        verts.Add(a); verts.Add(b); verts.Add(q); verts.Add(d);
                        norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
                        tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                        tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
                    }
                    Quad(p011, p111, p110, p010, Vector3.up);
                    Quad(p000, p100, p101, p001, Vector3.down);
                    Quad(p100, p110, p111, p101, Vector3.right);
                    Quad(p001, p011, p010, p000, Vector3.left);
                    Quad(p101, p111, p011, p001, Vector3.forward);
                    Quad(p000, p010, p110, p100, Vector3.back);
                }

                for (int t = 0; t < tiers; t++)
                {
                    float yBot = -(t + 1) * tierH;
                    float yMid = yBot + tierH * 0.5f;
                    float ySlab = yBot + slabT * 0.5f;

                    // Continuous recessed perimeter balcony ledges
                    AddBox(new Vector3(-hw - recess * 0.5f, ySlab, 0f), new Vector3(recess, slabT, innerD + recess * 2f));
                    AddBox(new Vector3( hw + recess * 0.5f, ySlab, 0f), new Vector3(recess, slabT, innerD + recess * 2f));
                    AddBox(new Vector3(0f, ySlab, -hd - recess * 0.5f), new Vector3(innerW + recess * 2f, slabT, recess));
                    AddBox(new Vector3(0f, ySlab,  hd + recess * 0.5f), new Vector3(innerW + recess * 2f, slabT, recess));

                    // Back enclosure walls
                    AddBox(new Vector3(-hw - recess - 0.3f, yMid, 0f), new Vector3(0.6f, tierH, innerD + recess * 2f + 1.2f));
                    AddBox(new Vector3( hw + recess + 0.3f, yMid, 0f), new Vector3(0.6f, tierH, innerD + recess * 2f + 1.2f));
                    AddBox(new Vector3(0f, yMid, -hd - recess - 0.3f), new Vector3(innerW + recess * 2f + 1.2f, tierH, 0.6f));
                    AddBox(new Vector3(0f, yMid,  hd + recess + 0.3f), new Vector3(innerW + recess * 2f + 1.2f, tierH, 0.6f));

                    // Structural corner & bay piers
                    for (int bx = 0; bx <= baysX; bx++)
                    {
                        float px = Mathf.Lerp(-hw, hw, bx / (float)baysX);
                        AddBox(new Vector3(px, yMid, -hd - 0.3f), new Vector3(pierW, tierH, 0.6f));
                        AddBox(new Vector3(px, yMid,  hd + 0.3f), new Vector3(pierW, tierH, 0.6f));
                    }
                    for (int bz = 1; bz < baysZ; bz++)
                    {
                        float pz = Mathf.Lerp(-hd, hd, bz / (float)baysZ);
                        AddBox(new Vector3(-hw - 0.3f, yMid, pz), new Vector3(0.6f, tierH, pierW));
                        AddBox(new Vector3( hw + 0.3f, yMid, pz), new Vector3(0.6f, tierH, pierW));
                    }
                }
                // Deep dark bottom cap
                AddBox(new Vector3(0f, -tiers * tierH - 0.5f, 0f), new Vector3(innerW + recess * 2f + 2f, 1.0f, innerD + recess * 2f + 2f));

                mesh = new Mesh { name = assetName, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(verts);
                mesh.SetNormals(norms);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, meshPath);
                AssetDatabase.SaveAssets();
            }

            var go = new GameObject(assetName);
            go.transform.SetParent(env, false);
            go.transform.position = new Vector3(center.x, topY, center.z);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = isDusk ? _matAct4AbyssAtriumDusk : _matAct4AbyssAtriumDay;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            // Disabled (not deleted) so outdoor voids rely purely on distance fog while staying undoable.
            go.SetActive(false);
        }

        /// <summary>
        /// Fills the entire void beneath outdoor Act 4 floors with:
        ///   - Close dark abyssal shadow directly under the building footprint
        ///   - Dense billowing layered cloud/smoke sea stretching all the way to the distant skyscrapers!
        /// </summary>
        private static void BuildAbyssHazeLayers(Transform env, Vector3 center, float widthX, float depthZ, bool isDusk)
        {
            Material cloudMat = isDusk ? _matAct4CloudSeaDusk : _matAct4CloudSeaDay;
            float cloudSpan = Mathf.Max(widthX, depthZ, 260f);

            // 1. Dense billowing cloud/smoke banks far below (disabled, not deleted, so outdoor voids rely purely on distance fog)
            float[] cloudYs = { -22f, -34f, -48f, -64f };
            for (int i = 0; i < cloudYs.Length; i++)
            {
                var p = CreateBox($"Deco_CloudSea_{i}", env, new Vector3(center.x + (i * 7f - 10f), cloudYs[i], center.z + (i * 5f - 8f)),
                    new Vector3(cloudSpan, 0.05f, cloudSpan), cloudMat, collider: false, castShadows: false);
                p.GetComponent<Renderer>().receiveShadows = false;
                p.SetActive(false);
            }
            // 2. Deep solid shadow void floor beneath everything (disabled, not deleted)
            var voidBottom = CreateBox("Deco_AbyssVoidBottom", env, new Vector3(center.x, -76f, center.z), new Vector3(cloudSpan * 1.1f, 0.5f, cloudSpan * 1.1f), _matAct4Dark, collider: false, castShadows: false);
            voidBottom.SetActive(false);
            // 3. Soft pitch-dark abyss shadow blanket hugging closer beneath the building edge (disabled, not deleted)
            var nearShad = CreateBox("Deco_NearAbyssShadow", env, new Vector3(center.x, -14.5f, center.z), new Vector3(Mathf.Min(widthX * 0.65f, 84f), 0.05f, Mathf.Min(depthZ * 0.65f, 76f)), _matAct4AbyssShadowVoid, collider: false, castShadows: false);
            nearShad.GetComponent<Renderer>().receiveShadows = false;
            nearShad.SetActive(false);
        }

        /// <summary>
        /// Extends an Act4_TowerCrane open-lattice yellow mast down to bottomWorldY as a single draw-call mesh,
        /// matching Act4_TowerCrane.obj's exact ±0.95m corner chords and 3.20m bay pitch.
        /// </summary>
        private static void BuildCraneMastExtension(Transform parent, string name, Vector3 cranePos, Quaternion craneRot, float craneScale, float bottomWorldY)
        {
            float localBottomY = (bottomWorldY - cranePos.y) / Mathf.Max(0.01f, craneScale);
            if (localBottomY >= -0.2f) return;

            string meshPath = $"Assets/_Project/Meshes/{name}.asset";
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            var verts = new List<Vector3>(4096);
            var norms = new List<Vector3>(4096);
            var tris = new List<int>(8192);

            void AddStrut(Vector3 a, Vector3 b, float t)
            {
                Vector3 dir = b - a;
                float len = dir.magnitude;
                if (len < 0.01f) return;
                Quaternion q = Quaternion.FromToRotation(Vector3.up, dir / len);
                Vector3 c = (a + b) * 0.5f;
                Vector3 h = new Vector3(t * 0.5f, len * 0.5f, t * 0.5f);
                Vector3[] p =
                {
                    c + q * new Vector3(-h.x, -h.y, -h.z), c + q * new Vector3( h.x, -h.y, -h.z),
                    c + q * new Vector3(-h.x,  h.y, -h.z), c + q * new Vector3( h.x,  h.y, -h.z),
                    c + q * new Vector3(-h.x, -h.y,  h.z), c + q * new Vector3( h.x, -h.y,  h.z),
                    c + q * new Vector3(-h.x,  h.y,  h.z), c + q * new Vector3( h.x,  h.y,  h.z)
                };
                void Quad(int i0, int i1, int i2, int i3, Vector3 n)
                {
                    int idx = verts.Count;
                    verts.Add(p[i0]); verts.Add(p[i1]); verts.Add(p[i2]); verts.Add(p[i3]);
                    Vector3 wn = q * n;
                    norms.Add(wn); norms.Add(wn); norms.Add(wn); norms.Add(wn);
                    tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                    tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
                }
                Quad(6, 7, 3, 2, Vector3.up);
                Quad(0, 1, 5, 4, Vector3.down);
                Quad(1, 3, 7, 5, Vector3.right);
                Quad(4, 6, 2, 0, Vector3.left);
                Quad(5, 7, 6, 4, Vector3.forward);
                Quad(0, 2, 3, 1, Vector3.back);
            }

            const float r = 0.95f;
            const float bayH = 3.20f;
            Vector2[] corners = { new(-r, -r), new(r, -r), new(r, r), new(-r, r) };
            for (int c = 0; c < 4; c++)
                AddStrut(new Vector3(corners[c].x, 0.06f, corners[c].y), new Vector3(corners[c].x, localBottomY, corners[c].y), 0.16f);

            int bays = Mathf.CeilToInt(Mathf.Abs(localBottomY) / bayH);
            for (int b = 0; b < bays; b++)
            {
                float yTop = -b * bayH;
                float yBot = Mathf.Max(localBottomY, -(b + 1) * bayH);
                for (int c = 0; c < 4; c++)
                {
                    Vector2 c0 = corners[c];
                    Vector2 c1 = corners[(c + 1) % 4];
                    AddStrut(new Vector3(c0.x, yBot, c0.y), new Vector3(c1.x, yBot, c1.y), 0.11f);
                    // Alternating single diagonal matching crane truss silhouette
                    if ((b + c) % 2 == 0)
                        AddStrut(new Vector3(c0.x, yTop, c0.y), new Vector3(c1.x, yBot, c1.y), 0.085f);
                    else
                        AddStrut(new Vector3(c1.x, yTop, c1.y), new Vector3(c0.x, yBot, c0.y), 0.085f);
                }
            }

            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            Directory.CreateDirectory("Assets/_Project/Meshes");
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
                AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = cranePos;
            go.transform.rotation = craneRot;
            go.transform.localScale = Vector3.one * craneScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _matAct4CraneYellow;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }
    }
}

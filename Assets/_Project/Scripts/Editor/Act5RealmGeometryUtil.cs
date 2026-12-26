using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Shared procedural geometry, storytelling texture, lighting, and Patch #2/#6 architecture
    /// helpers for Act 5 Realms (Floors 22, 24, 25, 26, 27).
    /// Strictly obeys AGENTS.md Patches #1-#7 & Docs/ACT5_RULES.md.
    /// </summary>
    public static class Act5RealmGeometryUtil
    {
        public const string MatDir = "Assets/_Project/Materials/Act5_Realms";
        public const string TexDir = "Assets/_Project/Textures/Act5_Realms";
        public const string MeshDir = "Assets/_Project/Models/Act5_Realms";
        public const string PropDir = "Assets/_Project/Prefabs/Props";
        public const string PolishTexDir = "Assets/_Project/ThirdParty/Act5_Textures/AmbientCG_Polish";

        private static Material _matSwPoly, _matSwScrew, _matSwRecess, _matSwLens;
        private static AudioClip _swAudio;
        private static bool _polishImportersConfigured;

        /// <summary>
        /// Ensures all CC0 ambientCG textures in AmbientCG_Polish are imported with proper NormalMap,
        /// linear Roughness/AO/Metalness, 1K max size, DXT compression, mipmaps, and anisotropic filtering.
        /// </summary>
        public static void ConfigurePolishTextureImporters(bool force = false)
        {
            if (_polishImportersConfigured && !force) return;
            _polishImportersConfigured = true;
            if (!Directory.Exists(PolishTexDir)) return;

            bool anyChanged = false;
            var files = Directory.GetFiles(PolishTexDir, "*.jpg", SearchOption.AllDirectories);
            foreach (string rawPath in files)
            {
                string assetPath = rawPath.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp == null) continue;

                bool isNormal = assetPath.Contains("_NormalGL") || assetPath.Contains("_NormalDX");
                bool isLinear = assetPath.Contains("_Roughness") || assetPath.Contains("_AmbientOcclusion") || assetPath.Contains("_Metalness");
                bool dirty = false;

                TextureImporterType wantType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (imp.textureType != wantType) { imp.textureType = wantType; dirty = true; }
                if (!isNormal && imp.sRGBTexture == isLinear) { imp.sRGBTexture = !isLinear; dirty = true; }
                if (imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; dirty = true; }
                if (imp.textureCompression != TextureImporterCompression.Compressed) { imp.textureCompression = TextureImporterCompression.Compressed; dirty = true; }
                if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; dirty = true; }
                if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; dirty = true; }
                if (imp.anisoLevel < 6) { imp.anisoLevel = 6; dirty = true; }

                if (dirty)
                {
                    imp.SaveAndReimport();
                    anyChanged = true;
                }
            }
            if (anyChanged) AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        public static void EnsureSharedSwitchAssets()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MeshDir);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _matSwPoly = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SwitchPolymer.mat")
                ?? MakeMat($"{MatDir}/Mat_Act5R_SwPoly.mat", lit, ArtPalette.SwitchBodyWhite, 0.30f, 0f);
            _matSwScrew = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SwitchScrewMetal.mat")
                ?? MakeMat($"{MatDir}/Mat_Act5R_SwScrew.mat", lit, new Color(0.84f, 0.87f, 0.90f), 0.72f, 0.35f);
            _matSwRecess = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SwitchRecessDark.mat")
                ?? MakeMat($"{MatDir}/Mat_Act5R_SwRecess.mat", lit, new Color(0.06f, 0.07f, 0.08f), 0.12f, 0f);
            _matSwLens = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_SwitchIndicatorLens.mat")
                ?? MakeEmissiveMat($"{MatDir}/Mat_Act5R_SwLens.mat", lit, new Color(0.02f, 0.72f, 0.14f), ArtPalette.SwitchLedGreen * 2.1f);
            _swAudio = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_SwitchToggle_371372.mp3");
        }

        // =====================================================================
        // HIERARCHY & BASIC STRUCTURAL PRIMITIVES (TwoSided shadows + Patch #2)
        // =====================================================================
        public static Transform MakeChild(Transform parent, string path)
        {
            var cur = parent;
            foreach (string part in path.Split('/'))
            {
                var f = cur.Find(part);
                if (f == null) { var g = new GameObject(part); g.transform.SetParent(cur, false); f = g.transform; }
                cur = f;
            }
            return cur;
        }

        public static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true, bool castShadows = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        public static GameObject CreateCylinder(string name, Transform parent, Vector3 pos, float radius, float height, Material mat, bool collider = true, bool castShadows = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        // Patch #2: alongZ walls -0.004m thinner than alongX walls to eliminate Z-fighting!
        public static GameObject AddWallX(Transform parent, string name, float x0, float x1, float z, float botY, float height, Material mat, float thick = 0.280f)
        {
            float len = Mathf.Max(0.10f, Mathf.Abs(x1 - x0));
            return CreateBox(name, parent, new Vector3((x0 + x1) * 0.5f, botY + height * 0.5f, z), new Vector3(len + 0.04f, height, thick), mat, true, true);
        }

        public static GameObject AddWallZ(Transform parent, string name, float x, float z0, float z1, float botY, float height, Material mat, float thick = 0.276f)
        {
            float len = Mathf.Max(0.10f, Mathf.Abs(z1 - z0));
            return CreateBox(name, parent, new Vector3(x, botY + height * 0.5f, (z0 + z1) * 0.5f), new Vector3(thick, height, len + 0.04f), mat, true, true);
        }

        // =====================================================================
        // UNIFORM WORLD-SPACE TEXEL DENSITY BOXES, REFLECTION PROBES & DECALS
        // =====================================================================
        private static readonly Dictionary<string, Mesh> _tiledBoxMeshCache = new Dictionary<string, Mesh>();

        /// <summary>
        /// Creates a world-space UV-mapped box so every face has identical texel density (tilesPerMeter)
        /// regardless of box scale — eliminates stretched PBR textures on walls, floors, shutters & benches!
        /// Uses unit transform scale (1,1,1) with baked dimensions + cached Mesh asset for GPU instancing.
        /// </summary>
        public static GameObject CreateTiledBox(string name, Transform parent, Vector3 pos, Vector3 size, Material mat,
            float tilesPerMeter = 0.5f, bool collider = true, bool castShadows = true)
        {
            string key = $"TBox_{Mathf.RoundToInt(size.x * 100)}_{Mathf.RoundToInt(size.y * 100)}_{Mathf.RoundToInt(size.z * 100)}_{Mathf.RoundToInt(tilesPerMeter * 100)}";
            if (!_tiledBoxMeshCache.TryGetValue(key, out Mesh mesh) || mesh == null)
            {
                string meshPath = $"{MeshDir}/BoxUV/{key}.asset";
                float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
                float ux = size.x * tilesPerMeter, uy = size.y * tilesPerMeter, uz = size.z * tilesPerMeter;

                var verts = new List<Vector3>(24);
                var uvs = new List<Vector2>(24);
                var tris = new List<int>(36);

                void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u, float v)
                {
                    int i0 = verts.Count;
                    verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                    uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(u, 0f));
                    uvs.Add(new Vector2(u, v)); uvs.Add(new Vector2(0f, v));
                    tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1);
                    tris.Add(i0); tris.Add(i0 + 3); tris.Add(i0 + 2);
                }

                // +Z (North), -Z (South), +X (East), -X (West), +Y (Top), -Y (Bottom)
                Face(new Vector3( hx, -hy,  hz), new Vector3(-hx, -hy,  hz), new Vector3(-hx,  hy,  hz), new Vector3( hx,  hy,  hz), ux, uy);
                Face(new Vector3(-hx, -hy, -hz), new Vector3( hx, -hy, -hz), new Vector3( hx,  hy, -hz), new Vector3(-hx,  hy, -hz), ux, uy);
                Face(new Vector3( hx, -hy, -hz), new Vector3( hx, -hy,  hz), new Vector3( hx,  hy,  hz), new Vector3( hx,  hy, -hz), uz, uy);
                Face(new Vector3(-hx, -hy,  hz), new Vector3(-hx, -hy, -hz), new Vector3(-hx,  hy, -hz), new Vector3(-hx,  hy,  hz), uz, uy);
                Face(new Vector3(-hx,  hy, -hz), new Vector3( hx,  hy, -hz), new Vector3( hx,  hy,  hz), new Vector3(-hx,  hy,  hz), ux, uz);
                Face(new Vector3(-hx, -hy,  hz), new Vector3( hx, -hy,  hz), new Vector3( hx, -hy, -hz), new Vector3(-hx, -hy, -hz), ux, uz);

                mesh = SaveMeshAsset(meshPath, key, verts, uvs, tris);
                _tiledBoxMeshCache[key] = mesh;
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (collider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = size;
            }
            return go;
        }

        public static GameObject AddTiledWallX(Transform parent, string name, float x0, float x1, float z, float botY, float height, Material mat, float tilesPerMeter = 0.4f, float thick = 0.280f)
        {
            float len = Mathf.Max(0.10f, Mathf.Abs(x1 - x0));
            return CreateTiledBox(name, parent, new Vector3((x0 + x1) * 0.5f, botY + height * 0.5f, z), new Vector3(len + 0.04f, height, thick), mat, tilesPerMeter, true, true);
        }

        public static GameObject AddTiledWallZ(Transform parent, string name, float x, float z0, float z1, float botY, float height, Material mat, float tilesPerMeter = 0.4f, float thick = 0.276f)
        {
            float len = Mathf.Max(0.10f, Mathf.Abs(z1 - z0));
            return CreateTiledBox(name, parent, new Vector3(x, botY + height * 0.5f, (z0 + z1) * 0.5f), new Vector3(thick, height, len + 0.04f), mat, tilesPerMeter, true, true);
        }

        public static void AddTiledElevatorPocketAlongZ(Transform walls, string name, float xMin, float xMax, float elevCenterX, float z,
            float botY, float fullH, Material wallMat, Material sillMat, Transform propsParent, bool createEntryPlug, float tilesPerMeter = 0.4f)
        {
            const float doorHalfW = 1.04f;
            const float doorH = 2.400f;
            float topY = botY + fullH;
            if (elevCenterX - doorHalfW > xMin + 0.05f)
                AddTiledWallX(walls, $"{name}_L", xMin, elevCenterX - doorHalfW, z, botY, fullH, wallMat, tilesPerMeter);
            if (xMax > elevCenterX + doorHalfW + 0.05f)
                AddTiledWallX(walls, $"{name}_R", elevCenterX + doorHalfW, xMax, z, botY, fullH, wallMat, tilesPerMeter);
            float doorFloorY = Mathf.Max(0f, botY);
            float headBot = doorFloorY + doorH;
            float headH = Mathf.Max(0.20f, topY - headBot);
            CreateTiledBox($"Header_Elevator_{name}", walls, new Vector3(elevCenterX, headBot + headH * 0.5f, z),
                new Vector3(doorHalfW * 2f + 0.04f, headH, 0.256f), wallMat, tilesPerMeter, true, true);
            if (createEntryPlug)
            {
                CreateTiledBox("Wall_EntryPlug", walls, new Vector3(elevCenterX, doorFloorY + doorH * 0.5f, z),
                    new Vector3(doorHalfW * 2f + 0.04f, doorH + 0.04f, 0.256f), wallMat, tilesPerMeter, true, true);
            }
            if (sillMat != null && propsParent != null)
                CreateBox($"Sill_{name}", propsParent, new Vector3(elevCenterX, doorFloorY + 0.012f, z), new Vector3(2.16f, 0.014f, 0.22f), sillMat, false, false);
        }

        /// <summary>
        /// Adds a box-projected ReflectionProbe rendered ONCE on floor Awake (0.00ms/frame GPU cost!).
        /// Eliminates default Unity blue skybox reflections on polished marble, terrazzo, mirrors & puddles.
        /// </summary>
        public static ReflectionProbe AddBoxReflectionProbe(Transform parent, string name, Vector3 pos, Vector3 boxSize, Color bgColor, int resolution = 256, float intensity = 0.85f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var rp = go.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            rp.boxProjection = true;
            rp.size = boxSize;
            rp.resolution = resolution;
            rp.intensity = intensity;
            rp.clearFlags = ReflectionProbeClearFlags.SolidColor;
            rp.backgroundColor = bgColor;
            rp.nearClipPlane = 0.25f;
            rp.farClipPlane = Mathf.Max(boxSize.x, boxSize.y, boxSize.z) + 12f;
            rp.hdr = true;
            rp.importance = 2;
            return rp;
        }

        public static GameObject CreateDecalQuad(string name, Transform parent, Vector3 pos, Quaternion rot, Vector2 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>
        /// Spawns a reusable Blender V2 / Tier 3 FBX asset cleanly with optional material override & simple box collider.
        /// </summary>
        public static GameObject SpawnFbxProp(Transform parent, string fbxAssetPath, string instName, Vector3 pos, float yaw,
            float scale = 1f, Material matOverride = null, bool addSimpleBoxCollider = false, Vector3? eulerOverride = null)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxAssetPath);
            if (fbx == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, parent);
            inst.name = instName;
            inst.transform.localPosition = pos;
            inst.transform.localRotation = eulerOverride.HasValue ? Quaternion.Euler(eulerOverride.Value) : Quaternion.Euler(0f, yaw, 0f);
            if (Mathf.Abs(scale - 1f) > 0.001f) inst.transform.localScale = Vector3.one * scale;
            if (matOverride != null)
            {
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = matOverride;
            }
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            if (addSimpleBoxCollider && inst.GetComponentInChildren<Collider>(true) == null)
            {
                // Compute TRUE local-space mesh vertex bounds so rotated FBX props (yaw 90°/270°/45°)
                // NEVER get swapped X/Z or inflated diagonal BoxColliders!
                Bounds lb = new Bounds();
                bool hasB = false;
                Matrix4x4 invRoot = inst.transform.worldToLocalMatrix;
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var verts = mf.sharedMesh.vertices;
                    Matrix4x4 xform = invRoot * mf.transform.localToWorldMatrix;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        Vector3 lp = xform.MultiplyPoint3x4(verts[i]);
                        if (!hasB) { lb = new Bounds(lp, Vector3.zero); hasB = true; }
                        else lb.Encapsulate(lp);
                    }
                }
                if (hasB)
                {
                    var bc = inst.AddComponent<BoxCollider>();
                    bc.center = lb.center;
                    bc.size = new Vector3(Mathf.Max(0.15f, lb.size.x), Mathf.Max(0.15f, lb.size.y), Mathf.Max(0.15f, lb.size.z));
                }
            }
            return inst;
        }

        public static Mesh GetOrCreateTorusMesh(string meshName, float majorR, float minorR, int segs = 20, int tubeSegs = 10)
        {
            string path = $"{MeshDir}/{meshName}.asset";
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float u = (i / (float)segs) * Mathf.PI * 2f;
                Vector3 center = new Vector3(Mathf.Cos(u) * majorR, 0f, Mathf.Sin(u) * majorR);
                Vector3 radDir = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u));
                for (int j = 0; j <= tubeSegs; j++)
                {
                    float v = (j / (float)tubeSegs) * Mathf.PI * 2f;
                    Vector3 p = center + radDir * (Mathf.Cos(v) * minorR) + Vector3.up * (Mathf.Sin(v) * minorR);
                    verts.Add(p);
                    uvs.Add(new Vector2((i / (float)segs) * 4f, (j / (float)tubeSegs) * 2f));
                }
            }
            int stride = tubeSegs + 1;
            for (int i = 0; i < segs; i++)
                for (int j = 0; j < tubeSegs; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + j + 1;
                    int d = i * stride + j + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
            return SaveMeshAsset(path, meshName, verts, uvs, tris);
        }

        public static Mesh GetOrCreateTaperedConeMesh(string meshName, float bottomR, float topR, float height, int segs = 10, bool irregular = true, int seed = 7)
        {
            string path = $"{MeshDir}/{meshName}.asset";
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            const int rings = 5;
            for (int r = 0; r <= rings; r++)
            {
                float fy = r / (float)rings;
                float y = (fy - 0.5f) * height;
                float rad = Mathf.Lerp(bottomR, topR, fy);
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float jitter = 1f;
                    if (irregular && r > 0 && r < rings)
                    {
                        float h = Mathf.Abs(Mathf.Sin(s * 17.3f + r * 41.7f + seed * 13.1f) * 43758.5f % 1f);
                        jitter = 0.78f + h * 0.44f;
                    }
                    verts.Add(new Vector3(Mathf.Cos(a) * rad * jitter, y, Mathf.Sin(a) * rad * jitter));
                    uvs.Add(new Vector2((s / (float)segs) * 2f, fy * height * 0.6f));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s;
                    int b = (r + 1) * stride + s;
                    int c = (r + 1) * stride + s + 1;
                    int d = r * stride + s + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(d);
                }
            return SaveMeshAsset(path, meshName, verts, uvs, tris);
        }

        public static Mesh GetOrCreateDiskMesh(string meshName, float radius = 0.5f, int segs = 32)
        {
            string path = $"{MeshDir}/{meshName}.asset";
            var verts = new List<Vector3>(segs + 2) { Vector3.zero };
            var uvs = new List<Vector2>(segs + 2) { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>(segs * 3);
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float cx = Mathf.Cos(a);
                float cy = Mathf.Sin(a);
                verts.Add(new Vector3(cx * radius, cy * radius, 0f));
                uvs.Add(new Vector2(0.5f + cx * 0.5f, 0.5f + cy * 0.5f));
            }
            // Faces local -Z cleanly (matching Quad front orientation!)
            for (int i = 0; i < segs; i++)
            {
                tris.Add(0);
                tris.Add(i + 2);
                tris.Add(i + 1);
            }
            return SaveMeshAsset(path, meshName, verts, uvs, tris);
        }

        /// <summary>
        /// Patch #2 compliant Elevator pocket wall along X (constant Z, doorway at elevCenterX, doorHalfW=1.04m, doorH=2.400m).
        /// Creates Wall_EntryPlug at Geometry/Walls/Wall_EntryPlug when createEntryPlug=true!
        /// </summary>
        public static void AddElevatorPocketAlongZ(Transform walls, string name, float xMin, float xMax, float elevCenterX, float z,
            float botY, float fullH, Material wallMat, Material sillMat, Transform propsParent, bool createEntryPlug)
        {
            const float doorHalfW = 1.04f;
            const float doorH = 2.400f;
            float topY = botY + fullH;
            if (elevCenterX - doorHalfW > xMin + 0.05f)
                AddWallX(walls, $"{name}_L", xMin, elevCenterX - doorHalfW, z, botY, fullH, wallMat);
            if (xMax > elevCenterX + doorHalfW + 0.05f)
                AddWallX(walls, $"{name}_R", elevCenterX + doorHalfW, xMax, z, botY, fullH, wallMat);
            float headH = Mathf.Max(0.20f, topY - (botY + doorH));
            CreateBox($"Header_Elevator_{name}", walls, new Vector3(elevCenterX, botY + doorH + headH * 0.5f, z),
                new Vector3(doorHalfW * 2f + 0.04f, headH, 0.276f), wallMat, true, true);
            if (createEntryPlug)
            {
                CreateBox("Wall_EntryPlug", walls, new Vector3(elevCenterX, botY + doorH * 0.5f, z),
                    new Vector3(doorHalfW * 2f + 0.04f, doorH + 0.02f, 0.276f), wallMat, true, true);
            }
            if (sillMat != null && propsParent != null)
                CreateBox($"Sill_{name}", propsParent, new Vector3(elevCenterX, botY + 0.008f, z), new Vector3(2.24f, 0.016f, 0.24f), sillMat, false, false);
        }

        /// <summary>
        /// Patch #2 compliant Elevator pocket wall along Z (constant X, doorway at elevCenterZ, doorHalfW=1.04m, doorH=2.400m).
        /// </summary>
        public static void AddElevatorPocketAlongX(Transform walls, string name, float x, float zMin, float zMax, float elevCenterZ,
            float botY, float fullH, Material wallMat, Material sillMat, Transform propsParent, bool createEntryPlug)
        {
            const float doorHalfW = 1.04f;
            const float doorH = 2.400f;
            float topY = botY + fullH;
            if (elevCenterZ - doorHalfW > zMin + 0.05f)
                AddWallZ(walls, $"{name}_S", x, zMin, elevCenterZ - doorHalfW, botY, fullH, wallMat);
            if (zMax > elevCenterZ + doorHalfW + 0.05f)
                AddWallZ(walls, $"{name}_N", x, elevCenterZ + doorHalfW, zMax, botY, fullH, wallMat);
            float headH = Mathf.Max(0.20f, topY - (botY + doorH));
            CreateBox($"Header_Elevator_{name}", walls, new Vector3(x, botY + doorH + headH * 0.5f, elevCenterZ),
                new Vector3(0.272f, headH, doorHalfW * 2f + 0.04f), wallMat, true, true);
            if (createEntryPlug)
            {
                CreateBox("Wall_EntryPlug", walls, new Vector3(x, botY + doorH * 0.5f, elevCenterZ),
                    new Vector3(0.272f, doorH + 0.02f, doorHalfW * 2f + 0.04f), wallMat, true, true);
            }
            if (sillMat != null && propsParent != null)
                CreateBox($"Sill_{name}", propsParent, new Vector3(x, botY + 0.008f, elevCenterZ), new Vector3(0.24f, 0.016f, 2.24f), sillMat, false, false);
        }

        // =====================================================================
        // PATCH #1 & #6: LIGHTS & WALL SWITCHES (ZERO LEAKS, EXACT 0.060m MOUNT!)
        // =====================================================================
        public static Light AddSpot(Transform parent, string name, Vector3 pos, Quaternion rot, Color col,
            float intensity, float range, float spotAngle, float innerAngle, int shadowTier, float nearPlane = 0.12f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            var l = go.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(l, col, intensity, range, spotAngle, innerAngle,
                LightShadows.Soft, shadowTier, 0.005f, 0.015f, nearPlane);
            return l;
        }

        public static Light AddAct5DirectionalSun(Transform parent, string name, Quaternion rot, Color col, float intensity, float shadowStrength = 0.88f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = rot;
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = col;
            l.intensity = intensity;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = shadowStrength;
            l.shadowBias = 0.004f;
            l.shadowNormalBias = 0.015f;
            l.shadowNearPlane = 0.25f;
            var urp = go.GetComponent<UniversalAdditionalLightData>() ?? go.AddComponent<UniversalAdditionalLightData>();
            urp.usePipelineSettings = false;
            return l;
        }

        /// <summary>
        /// Exact Patch #6 wall-mounted LightSwitch: pass wallSurfacePos + outwardNormal!
        /// Automatically places switch at wallSurfacePos + 0.060f * outwardNormal (gap = +0.008m, frontClear = +0.033m).
        /// </summary>
        public static LightSwitch BuildWallSwitchZone(Transform zonesRoot, Transform switchesRoot, string zoneName,
            Vector3 wallSurfacePos, Vector3 outwardNormal, List<Light> extraZoneLights, List<Renderer> zoneFixtures,
            Vector3 primaryLightPos, Color lightCol, float intensity, float range, int shadowTier,
            float spotAngle = 152f, float innerAngle = 86f)
        {
            EnsureSharedSwitchAssets();
            Vector3 nrm = outwardNormal.normalized;
            Vector3 switchPos = wallSurfacePos + nrm * 0.060f;

            var zoneGo = new GameObject($"Zone_{zoneName}");
            zoneGo.transform.SetParent(zonesRoot, false);
            var lz = zoneGo.AddComponent<LightZone>();

            var zoneLights = new List<Light>();
            if (intensity > 0.01f)
            {
                var l = AddSpot(zoneGo.transform, "ZoneSpot", primaryLightPos, Quaternion.Euler(90f, 0f, 0f),
                    lightCol, intensity, range, spotAngle, innerAngle, shadowTier);
                zoneLights.Add(l);
            }
            if (extraZoneLights != null) zoneLights.AddRange(extraZoneLights);
            lz.Configure(zoneName, zoneLights, zoneFixtures ?? new List<Renderer>());

            var meshes = SwitchMeshGenerator.GenerateAll();
            var swGo = new GameObject($"Switch_{zoneName}");
            swGo.transform.SetParent(switchesRoot, false);
            swGo.transform.position = switchPos;
            swGo.transform.rotation = Quaternion.LookRotation(nrm, Vector3.up);
            var col = swGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0f, -0.02f);
            col.size = new Vector3(0.32f, 0.42f, 0.22f);

            var vis = new GameObject("SwitchVisual").transform;
            vis.SetParent(swGo.transform, false);
            vis.localPosition = new Vector3(0f, 0f, -0.052f);
            vis.localScale = Vector3.one * 1.9f;
            AddMeshGO("Switch_Faceplate", vis, meshes.faceplate, _matSwPoly, Vector3.zero);
            AddMeshGO("Switch_RecessPocket", vis, meshes.recessPocket, _matSwRecess, Vector3.zero);
            AddMeshGO("Switch_Screw_Top", vis, meshes.screwHead, _matSwScrew, Vector3.zero);
            AddMeshGO("Switch_Screw_Slot", vis, meshes.screwSlot, _matSwRecess, Vector3.zero);
            var lever = AddMeshGO("Switch_Lever", vis, meshes.lever, _matSwPoly, new Vector3(0f, -0.008f, 0.0055f));
            var lens = AddMeshGO("Switch_IndicatorLens", lever.transform, meshes.indicatorLens, _matSwLens, Vector3.zero);

            var indGo = new GameObject("IndicatorSpot");
            indGo.transform.SetParent(swGo.transform, false);
            indGo.transform.localPosition = new Vector3(0f, 0f, 0.03f);
            var ind = indGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(ind, ArtPalette.SwitchLedGreen, 1.35f, 1.6f, 120f, 55f,
                LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow, 0.005f, 0.015f, 0.12f);

            var sw = swGo.AddComponent<LightSwitch>();
            sw.Configure(lz, lever.transform, lens.GetComponent<Renderer>(), ind, _swAudio);
            return sw;
        }

        private static GameObject AddMeshGO(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        // =====================================================================
        // PATCH #5: REUSABLE 3D PROPS & AMBIENCE AUDIO
        // =====================================================================
        public static GameObject SpawnProp(Transform parent, string prefabName, string instName, Vector3 pos, float yaw, Vector3? eulerOverride = null, float uniformScale = 1f)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/{prefabName}.prefab");
            if (pf == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            inst.name = instName;
            inst.transform.localPosition = pos;
            inst.transform.localRotation = eulerOverride.HasValue ? Quaternion.Euler(eulerOverride.Value) : Quaternion.Euler(0f, yaw, 0f);
            if (Mathf.Abs(uniformScale - 1f) > 0.001f) inst.transform.localScale = Vector3.one * uniformScale;
            return inst;
        }

        public static void SpawnGuardTraceDesk(Transform parent, string name, Vector3 pos, float yaw, Material matNote, Material matDeadFlash)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = pos;
            g.localRotation = Quaternion.Euler(0f, yaw, 0f);
            SpawnProp(g, "Prop_OfficeDesk_OakWhite", "Desk", Vector3.zero, 0f);
            SpawnProp(g, "Prop_OfficeChair", "Chair", new Vector3(0.05f, 0f, 0.72f), 165f);
            var mug = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Props_Tier3/Prop_CoffeeMug_V2.fbx");
            if (mug != null) { var m = (GameObject)PrefabUtility.InstantiatePrefab(mug, g); m.transform.localPosition = new Vector3(0.28f, 0.76f, -0.05f); }
            if (matNote != null)
                CreateBox("FoldedNote", g, new Vector3(-0.18f, 0.765f, 0.04f), new Vector3(0.24f, 0.012f, 0.30f), matNote, false, false).transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
            if (matDeadFlash != null)
            {
                var fl = CreateCylinder("DeadFlashlight", g, new Vector3(0.22f, 0.79f, 0.08f), 0.032f, 0.28f, matDeadFlash, false, false);
                fl.transform.localRotation = Quaternion.Euler(90f, 28f, 0f);
            }
        }

        public static AudioSource AddFloorAmbienceAudio(Transform parent, string name, string clipPath, float vol)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false; src.loop = true; src.spatialBlend = 0f; src.volume = vol;
            var binder = go.AddComponent<Act5FluorescentAudio>();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            var so = new SerializedObject(binder);
            so.FindProperty("volume").floatValue = vol;
            if (clip != null) so.FindProperty("customHumClip").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
            return src;
        }

        // =====================================================================
        // PROCEDURAL UNCANNY MESH GENERATORS (Saved as Mesh assets -> fast & clean!)
        // =====================================================================

        /// <summary>
        /// Floor 22: Combined static 3D switch-bank wall module (48 physical raised switches + levers per panel!).
        /// Placed 21 times along the canyon -> 1,008 real 3D switches with only 21 draw calls & 0 extra lights!
        /// </summary>
        public static Mesh GetOrCreateSwitchBankPanelMesh(string meshName = "Mesh_F22_SwitchBank48")
        {
            string path = $"{MeshDir}/{meshName}.asset";
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddBox(Vector3 c, Vector3 s)
            {
                Vector3 h = s * 0.5f;
                Vector3[] p = {
                    c + new Vector3(-h.x,-h.y,-h.z), c + new Vector3( h.x,-h.y,-h.z), c + new Vector3( h.x, h.y,-h.z), c + new Vector3(-h.x, h.y,-h.z),
                    c + new Vector3(-h.x,-h.y, h.z), c + new Vector3( h.x,-h.y, h.z), c + new Vector3( h.x, h.y, h.z), c + new Vector3(-h.x, h.y, h.z),
                };
                int[,] f = { {0,3,2,1}, {4,5,6,7}, {0,1,5,4}, {2,3,7,6}, {0,4,7,3}, {1,2,6,5} };
                for (int fi = 0; fi < 6; fi++)
                {
                    int i0 = verts.Count;
                    for (int k = 0; k < 4; k++) { verts.Add(p[f[fi, k]]); uvs.Add(new Vector2((k == 1 || k == 2) ? 1f : 0f, (k >= 2) ? 1f : 0f)); }
                    tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                    tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 3);
                }
            }

            // 8 columns x 6 rows = 48 switches spanning X=[-2.1..+2.1], Y=[0.6..4.8] facing +Z!
            for (int r = 0; r < 6; r++)
            {
                for (int col = 0; col < 8; col++)
                {
                    float x = -1.925f + col * 0.55f;
                    float y = 0.85f + r * 0.72f;
                    // Back faceplate
                    AddBox(new Vector3(x, y, 0.020f), new Vector3(0.24f, 0.34f, 0.040f));
                    // Protruding toggle lever (some flipped up, some down for uncanny irregularity!)
                    float tiltY = (((r * 7 + col * 3) % 5) == 0) ? 0.03f : -0.03f;
                    AddBox(new Vector3(x, y + tiltY, 0.062f), new Vector3(0.06f, 0.11f, 0.055f));
                }
            }
            return SaveMeshAsset(path, meshName, verts, uvs, tris);
        }

        /// <summary>
        /// Floor 24: Smooth 24-segment ribbed plastic playground crawl tube (with flat walkable interior floor & flanged rings!).
        /// Oriented along local +Z from z=0 to z=length.
        /// </summary>
        public static GameObject CreateRibbedPlaygroundTube(string name, Transform parent, Vector3 startPos, float yaw,
            float length, float innerRadius, int ribCount, Material tubeMat, Material ringMat)
        {
            const int segs = 24;
            float outerR = innerRadius + 0.14f;
            float floorCutY = -innerRadius * 0.78f; // flat comfortable floor inside tube so player never rolls sideways!

            string meshName = $"Mesh_Tube_{name}";
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int rings = Mathf.Max(4, ribCount * 2 + 2);
            for (int r = 0; r <= rings; r++)
            {
                float z = (r / (float)rings) * length;
                // Keep entry & exit ends strictly cylindrical (bulge = 0) so tube meets bulkhead collars with zero Z-fighting!
                bool isEnd = (r <= 1 || r >= rings - 1);
                float bulge = (!isEnd && r % 2 == 1) ? 0.042f : 0f;
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    float x = Mathf.Cos(a) * (innerRadius + bulge);
                    float y = Mathf.Max(floorCutY, Mathf.Sin(a) * (innerRadius + bulge));
                    verts.Add(new Vector3(x, y + innerRadius * 0.82f, z));
                    uvs.Add(new Vector2((s / (float)segs) * 4f, z * 0.6f));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s;
                    int b = (r + 1) * stride + s;
                    int c = (r + 1) * stride + s + 1;
                    int d = r * stride + s + 1;
                    // Inward-facing tube surface (TwoSided casts airtight shadows both ways!)
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(d);
                }
            }
            var mesh = SaveMeshAsset($"{MeshDir}/{meshName}.asset", meshName, verts, uvs, tris);
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = startPos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = tubeMat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            mr.receiveShadows = true;
            var mc = root.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            return root;
        }

        /// <summary>
        /// Floor 24: Airtight circular/flat-bottom basalt bulkhead wall sealing around a CreateRibbedPlaygroundTube
        /// with ZERO rectangular corners or void gaps, plus molded plastic flange collar rings on both faces.
        /// </summary>
        public static GameObject CreateCircularTunnelBulkhead(string name, Transform parent, float zCenter,
            float tubeInnerRadius, float wallHalfW, float wallTopH, float thickness,
            Material rockMat, Material collarMat, int segs = 24, int collarSideSign = 0)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0f, 0f, zCenter);

            float floorCutY = -tubeInnerRadius * 0.78f;
            float centerOffsetY = tubeInnerRadius * 0.82f;
            // +0.065m radial clearance keeps basalt rock strictly outside the plastic tube ribs (zero rock poking inside!)
            float holeR = tubeInnerRadius + 0.065f;
            float hz = thickness * 0.5f;
            // Extend bottom well below FloorSlab (-4.8m) so lower-left/right radial projections hit ±wallHalfW
            // below Y=0 with ZERO sliced-off triangular floor corner gaps!
            float outerHalfW = wallHalfW + 0.40f;
            float wallBotY = -4.80f;
            float outerTopH = wallTopH + 0.40f;

            // Inner hole loop matching exact tube cross-section (CCW in XY looking toward +Z)
            var inner = new Vector2[segs];
            var outer = new Vector2[segs];
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float dx = Mathf.Cos(a);
                float dy = Mathf.Sin(a);
                inner[i] = new Vector2(dx * holeR, Mathf.Max(floorCutY, dy * holeR) + centerOffsetY);

                // Project ray from hole center (0, centerOffsetY) outward onto oversized airtight rectangle
                float tx = Mathf.Abs(dx) > 1e-4f ? ((dx > 0f ? outerHalfW : -outerHalfW) / dx) : 1e6f;
                float ty = Mathf.Abs(dy) > 1e-4f ? ((dy > 0f ? (outerTopH - centerOffsetY) : (wallBotY - centerOffsetY)) / dy) : 1e6f;
                float t = Mathf.Min(tx, ty);
                outer[i] = new Vector2(dx * t, centerOffsetY + dy * t);
            }

            // Build solid front, back, and inner rim faces
            var verts = new List<Vector3>(segs * 12);
            var uvs = new List<Vector2>(segs * 12);
            var tris = new List<int>(segs * 18);

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i0 = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 3);
            }

            const float uvScale = 0.28f;
            for (int i = 0; i < segs; i++)
            {
                int j = (i + 1) % segs;
                Vector2 i0 = inner[i], i1 = inner[j];
                Vector2 o0 = outer[i], o1 = outer[j];

                // Front face (-Z normal, CW viewed from -Z)
                AddQuad(
                    new Vector3(i0.x, i0.y, -hz), new Vector3(i1.x, i1.y, -hz),
                    new Vector3(o1.x, o1.y, -hz), new Vector3(o0.x, o0.y, -hz),
                    i0 * uvScale, i1 * uvScale, o1 * uvScale, o0 * uvScale);

                // Back face (+Z normal, CW viewed from +Z)
                AddQuad(
                    new Vector3(i0.x, i0.y, hz), new Vector3(o0.x, o0.y, hz),
                    new Vector3(o1.x, o1.y, hz), new Vector3(i1.x, i1.y, hz),
                    i0 * uvScale, o0 * uvScale, o1 * uvScale, i1 * uvScale);

                // Inner circular tunnel sleeve (inward normal toward tube center)
                float u0 = (i / (float)segs) * 4f;
                float u1 = ((i + 1) / (float)segs) * 4f;
                AddQuad(
                    new Vector3(i0.x, i0.y, -hz), new Vector3(i0.x, i0.y,  hz),
                    new Vector3(i1.x, i1.y,  hz), new Vector3(i1.x, i1.y, -hz),
                    new Vector2(u0, 0f), new Vector2(u0, 0.4f), new Vector2(u1, 0.4f), new Vector2(u1, 0f));
            }

            var mesh = SaveMeshAsset($"{MeshDir}/Mesh_Bulkhead_{name}.asset", $"Mesh_Bulkhead_{name}", verts, uvs, tris);
            var wallGo = new GameObject($"{name}_Rock");
            wallGo.transform.SetParent(root.transform, false);
            wallGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = wallGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = rockMat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            mr.receiveShadows = true;
            wallGo.AddComponent<MeshCollider>().sharedMesh = mesh;

            // Molded plastic circular flange collar rings on BOTH faces (frames tube entry cleanly, zero inner clip!)
            if (collarMat != null)
            {
                float cIn = tubeInnerRadius + 0.018f;
                float cOut = tubeInnerRadius + 0.21f;
                float cDepth = 0.11f;
                var cv = new List<Vector3>(segs * 12);
                var cu = new List<Vector2>(segs * 12);
                var ct = new List<int>(segs * 18);
                void AddCQ(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
                {
                    int k = cv.Count;
                    cv.Add(a); cv.Add(b); cv.Add(c); cv.Add(d);
                    cu.Add(new Vector2(0, 0)); cu.Add(new Vector2(1, 0)); cu.Add(new Vector2(1, 1)); cu.Add(new Vector2(0, 1));
                    ct.Add(k); ct.Add(k + 1); ct.Add(k + 2);
                    ct.Add(k); ct.Add(k + 2); ct.Add(k + 3);
                }
                for (int i = 0; i < segs; i++)
                {
                    int j = (i + 1) % segs;
                    float a0 = (i / (float)segs) * Mathf.PI * 2f;
                    float a1 = (j / (float)segs) * Mathf.PI * 2f;
                    Vector2 in0 = new Vector2(Mathf.Cos(a0) * cIn, Mathf.Max(floorCutY - 0.01f, Mathf.Sin(a0) * cIn) + centerOffsetY);
                    Vector2 in1 = new Vector2(Mathf.Cos(a1) * cIn, Mathf.Max(floorCutY - 0.01f, Mathf.Sin(a1) * cIn) + centerOffsetY);
                    Vector2 out0 = new Vector2(Mathf.Cos(a0) * cOut, Mathf.Max(floorCutY - 0.04f, Mathf.Sin(a0) * cOut) + centerOffsetY);
                    Vector2 out1 = new Vector2(Mathf.Cos(a1) * cOut, Mathf.Max(floorCutY - 0.04f, Mathf.Sin(a1) * cOut) + centerOffsetY);

                    // Front face (+Z normal), outer rim (outward), inner rim (inward) of molded collar
                    AddCQ(new Vector3(in0.x, in0.y, cDepth), new Vector3(out0.x, out0.y, cDepth), new Vector3(out1.x, out1.y, cDepth), new Vector3(in1.x, in1.y, cDepth));
                    AddCQ(new Vector3(out0.x, out0.y, cDepth), new Vector3(out0.x, out0.y, 0f), new Vector3(out1.x, out1.y, 0f), new Vector3(out1.x, out1.y, cDepth));
                    AddCQ(new Vector3(in0.x, in0.y, 0f), new Vector3(in0.x, in0.y, cDepth), new Vector3(in1.x, in1.y, cDepth), new Vector3(in1.x, in1.y, 0f));
                }
                var cMesh = SaveMeshAsset($"{MeshDir}/Mesh_Collar_{name}.asset", $"Mesh_Collar_{name}", cv, cu, ct);
                float[] sides = collarSideSign < 0 ? new[] { -1f } : (collarSideSign > 0 ? new[] { 1f } : new[] { -1f, 1f });
                foreach (float sideSign in sides)
                {
                    var cg = new GameObject($"{name}_Collar_{(sideSign < 0f ? "S" : "N")}");
                    cg.transform.SetParent(root.transform, false);
                    cg.transform.localPosition = new Vector3(0f, 0f, sideSign * (hz + 0.004f));
                    cg.transform.localRotation = sideSign < 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                    cg.AddComponent<MeshFilter>().sharedMesh = cMesh;
                    var cmr = cg.AddComponent<MeshRenderer>();
                    cmr.sharedMaterial = collarMat;
                    cmr.shadowCastingMode = ShadowCastingMode.TwoSided;
                    cmr.receiveShadows = true;
                }
            }
            return root;
        }

        /// <summary>
        /// Floor 24: Sculpted irregular basalt limestone cavern arch tunnel (local +Z from 0..length, width W, arch height H).
        /// Uses deterministic faceted rock displacement so cave looks genuinely organic, NOT rectangular!
        /// </summary>
        public static GameObject CreateSculptedCavernTunnel(string name, Transform parent, Vector3 startPos, float yaw,
            float length, float halfW, float crownH, int zSlices, Material rockMat, int seed = 17)
        {
            const int arcSegs = 14;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float Hash(float a, float b) => Mathf.Sin(a * 12.9898f + b * 78.233f + seed * 37.7f) * 43758.5453f % 1f;

            for (int zi = 0; zi <= zSlices; zi++)
            {
                float fz = zi / (float)zSlices;
                float z = fz * length;
                float endPin = (zi == 0 || zi == zSlices) ? 0f : 1f; // clean flat ends so adjacent tunnels seal flush!
                for (int si = 0; si <= arcSegs; si++)
                {
                    float fs = si / (float)arcSegs;
                    float ang = Mathf.Lerp(Mathf.PI, 0f, fs); // left floor (-halfW) -> crown (+crownH) -> right floor (+halfW)
                    float n = (Mathf.Abs(Hash(zi, si)) - 0.5f) * 0.85f * endPin;
                    float x = Mathf.Cos(ang) * (halfW + n * 0.65f);
                    float y = Mathf.Sin(ang) * (crownH + n * 0.55f);
                    if (si == 0 || si == arcSegs) y = -0.35f; // anchor solidly into cave floor!
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(fs * 6f, z * 0.35f));
                }
            }
            int stride = arcSegs + 1;
            for (int zi = 0; zi < zSlices; zi++)
            {
                for (int si = 0; si < arcSegs; si++)
                {
                    int a = zi * stride + si;
                    int b = (zi + 1) * stride + si;
                    int c = (zi + 1) * stride + si + 1;
                    int d = zi * stride + si + 1;
                    // Inward-facing cavern vault (TwoSided casts airtight shadow!)
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
            }
            var mesh = SaveMeshAsset($"{MeshDir}/Mesh_Cave_{name}.asset", $"Mesh_Cave_{name}", verts, uvs, tris);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = startPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = rockMat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            mr.receiveShadows = true;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        /// <summary>
        /// Floor 25: Detailed dead mall escalator (ribbed steps, brushed steel skirt, clear glass balustrade, black rail).
        /// Can ascend directly into a solid ceiling for uncanny impossible-architecture effect!
        /// </summary>
        public static GameObject CreateDeadEscalator(string name, Transform parent, Vector3 startPos, float yaw,
            float width, float run, float rise, Material steelMat, Material darkStepMat, Material glassMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = startPos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            float diag = Mathf.Sqrt(run * run + rise * rise);
            float pitch = -Mathf.Atan2(rise, run) * Mathf.Rad2Deg;

            // Sloped solid underside chassis + walkable ramp collider
            var body = CreateBox("Chassis", root.transform, new Vector3(0f, rise * 0.5f - 0.25f, run * 0.5f),
                new Vector3(width + 0.36f, 0.52f, diag + 0.2f), steelMat, true, true);
            body.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            // Individual metallic escalator steps
            int steps = Mathf.Max(8, Mathf.RoundToInt(run * 2.2f));
            float stepRun = run / steps;
            for (int i = 0; i < steps; i++)
            {
                float t = (i + 0.5f) / steps;
                CreateBox($"Step_{i:00}", root.transform, new Vector3(0f, t * rise, t * run),
                    new Vector3(width - 0.12f, 0.18f, stepRun + 0.06f), darkStepMat, false, true);
            }

            // Glass balustrades (_Glass, castShadows=Off!) & black rubber moving-rail tracks
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * (width * 0.5f + 0.08f);
                var gl = CreateBox($"Balustrade_{(side < 0 ? "L" : "R")}_Glass", root.transform,
                    new Vector3(sx, rise * 0.5f + 0.55f, run * 0.5f), new Vector3(0.05f, 0.92f, diag), glassMat, true, false);
                gl.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                var rail = CreateBox($"Handrail_{(side < 0 ? "L" : "R")}", root.transform,
                    new Vector3(sx, rise * 0.5f + 1.04f, run * 0.5f), new Vector3(0.11f, 0.08f, diag + 0.35f), darkStepMat, false, true);
                rail.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
            return root;
        }

        /// <summary>
        /// Floor 26: Ornate backward-ticking wall clock with reversed Roman numerals & live UncannyBackwardClock component.
        /// Front faces local -Z!
        /// </summary>
        public static GameObject CreateBackwardClock(string name, Transform parent, Vector3 pos, float yaw, float diameter,
            Material brassMat, Material dialMat, Material handMat, float speed = 1.6f, float phase = 0f)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            float r = diameter * 0.5f;
            var bezel = CreateCylinder("Bezel", root.transform, Vector3.zero, r, 0.14f, brassMat, false, true);
            bezel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var face = new GameObject("DialFace");
            face.transform.SetParent(root.transform, false);
            face.transform.localPosition = new Vector3(0f, 0f, -0.075f);
            face.transform.localScale = new Vector3(diameter * 0.90f, diameter * 0.90f, 1f);
            face.AddComponent<MeshFilter>().sharedMesh = GetOrCreateDiskMesh("Mesh_ClockDialDisk", 0.5f, 32);
            var fmr = face.AddComponent<MeshRenderer>();
            fmr.sharedMaterial = dialMat;
            fmr.shadowCastingMode = ShadowCastingMode.Off;
            fmr.receiveShadows = false;

            Transform MakeHand(string hName, float len, float thick, float zOff)
            {
                var piv = new GameObject(hName).transform;
                piv.SetParent(root.transform, false);
                piv.localPosition = new Vector3(0f, 0f, zOff);
                CreateBox("Blade", piv, new Vector3(0f, len * 0.42f, 0f), new Vector3(thick, len, 0.02f), handMat, false, false);
                return piv;
            }
            var hHand = MakeHand("HourHand", r * 0.54f, diameter * 0.045f, -0.090f);
            var mHand = MakeHand("MinHand", r * 0.76f, diameter * 0.032f, -0.105f);
            var sHand = MakeHand("SecHand", r * 0.82f, diameter * 0.015f, -0.120f);

            var clk = root.AddComponent<UncannyBackwardClock>();
            clk.Configure(hHand, mHand, sHand, speed, phase);
            return root;
        }

        private static Mesh SaveMeshAsset(string path, string meshName, List<Vector3> verts, List<Vector2> uvs, List<int> tris)
        {
            var mesh = new Mesh { name = meshName };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        // =====================================================================
        // PROCEDURAL STORYTELLING TEXTURES (Chalk notes, crayon elevator eyes,
        // reversed Roman clock face, guard ID badge, stark Act 6 warning!)
        // =====================================================================
        public static Texture2D EnsureProceduralSignTexture(string filename, int w, int h, System.Action<Texture2D> drawFn, bool alphaTransparent = false)
        {
            Directory.CreateDirectory(TexDir);
            string path = $"{TexDir}/{filename}";
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            drawFn(tex);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (alphaTransparent)
            {
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null)
                {
                    imp.alphaSource = TextureImporterAlphaSource.FromInput;
                    imp.alphaIsTransparency = true;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static void FillRect(Texture2D t, int x0, int y0, int w, int h, Color c)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(t.height, y0 + h); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(t.width, x0 + w); x++)
                    t.SetPixel(x, y, c);
        }

        public static void DrawCircle(Texture2D t, int cx, int cy, int r, Color c, bool filled = true, int thick = 3)
        {
            for (int y = Mathf.Max(0, cy - r - thick); y <= Mathf.Min(t.height - 1, cy + r + thick); y++)
                for (int x = Mathf.Max(0, cx - r - thick); x <= Mathf.Min(t.width - 1, cx + r + thick); x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if ((filled && d <= r) || (!filled && Mathf.Abs(d - r) <= thick * 0.5f))
                        t.SetPixel(x, y, c);
                }
        }

        public static void DrawLine(Texture2D t, int x0, int y0, int x1, int y1, int thick, Color c)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), 1);
            for (int i = 0; i <= steps; i++)
            {
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, i / (float)steps));
                int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, i / (float)steps));
                FillRect(t, x - thick / 2, y - thick / 2, thick, thick, c);
            }
        }

        // Minimal crisp 5x7 pixel bitmap font for in-world chalk notes, badges & warning murals!
        private static readonly Dictionary<char, string[]> Glyph5x7 = new Dictionary<char, string[]>
        {
            ['A'] = new[] { "01110","10001","10001","11111","10001","10001","10001" },
            ['B'] = new[] { "11110","10001","10001","11110","10001","10001","11110" },
            ['C'] = new[] { "01110","10001","10000","10000","10000","10001","01110" },
            ['D'] = new[] { "11100","10010","10001","10001","10001","10010","11100" },
            ['E'] = new[] { "11111","10000","10000","11110","10000","10000","11111" },
            ['F'] = new[] { "11111","10000","10000","11110","10000","10000","10000" },
            ['G'] = new[] { "01110","10001","10000","10111","10001","10001","01110" },
            ['H'] = new[] { "10001","10001","10001","11111","10001","10001","10001" },
            ['I'] = new[] { "01110","00100","00100","00100","00100","00100","01110" },
            ['J'] = new[] { "00111","00010","00010","00010","10010","10010","01100" },
            ['K'] = new[] { "10001","10010","10100","11000","10100","10010","10001" },
            ['L'] = new[] { "10000","10000","10000","10000","10000","10000","11111" },
            ['M'] = new[] { "10001","11011","10101","10001","10001","10001","10001" },
            ['N'] = new[] { "10001","11001","10101","10011","10001","10001","10001" },
            ['O'] = new[] { "01110","10001","10001","10001","10001","10001","01110" },
            ['P'] = new[] { "11110","10001","10001","11110","10000","10000","10000" },
            ['R'] = new[] { "11110","10001","10001","11110","10100","10010","10001" },
            ['S'] = new[] { "01111","10000","10000","01110","00001","00001","11110" },
            ['T'] = new[] { "11111","00100","00100","00100","00100","00100","00100" },
            ['U'] = new[] { "10001","10001","10001","10001","10001","10001","01110" },
            ['V'] = new[] { "10001","10001","10001","10001","10001","01010","00100" },
            ['W'] = new[] { "10001","10001","10001","10001","10101","11011","10001" },
            ['X'] = new[] { "10001","10001","01010","00100","01010","10001","10001" },
            ['Y'] = new[] { "10001","10001","01010","00100","00100","00100","00100" },
            ['Z'] = new[] { "11111","00001","00010","00100","01000","10000","11111" },
            ['0'] = new[] { "01110","10011","10101","10101","11001","10001","01110" },
            ['1'] = new[] { "00100","01100","00100","00100","00100","00100","01110" },
            ['2'] = new[] { "01110","10001","00001","00110","01000","10000","11111" },
            ['3'] = new[] { "11110","00001","00001","01110","00001","00001","11110" },
            ['4'] = new[] { "00010","00110","01010","10010","11111","00010","00010" },
            ['5'] = new[] { "11111","10000","11110","00001","00001","10001","01110" },
            ['6'] = new[] { "01110","10000","11110","10001","10001","10001","01110" },
            ['7'] = new[] { "11111","00001","00010","00100","01000","01000","01000" },
            ['8'] = new[] { "01110","10001","10001","01110","10001","10001","01110" },
            ['9'] = new[] { "01110","10001","10001","01111","00001","00010","01100" },
            ['#'] = new[] { "01010","11111","01010","01010","11111","01010","00000" },
            ['-'] = new[] { "00000","00000","00000","11111","00000","00000","00000" },
            ['.'] = new[] { "00000","00000","00000","00000","00000","01100","01100" },
            ['!'] = new[] { "00100","00100","00100","00100","00100","00000","00100" },
            ['?'] = new[] { "01110","10001","00010","00100","00100","00000","00100" },
        };

        public static void DrawPixelText(Texture2D t, string text, int startX, int startY, int scale, Color col)
        {
            int cx = startX;
            foreach (char raw in text.ToUpperInvariant())
            {
                if (raw == ' ') { cx += 4 * scale; continue; }
                if (Glyph5x7.TryGetValue(raw, out var rows))
                {
                    for (int ry = 0; ry < 7; ry++)
                        for (int rx = 0; rx < 5; rx++)
                            if (rows[ry][rx] == '1')
                                FillRect(t, cx + rx * scale, startY + (6 - ry) * scale, scale, scale, col);
                }
                cx += 6 * scale;
            }
        }

        // =====================================================================
        // MATERIAL FACTORIES
        // =====================================================================
        public static Material MakeMat(string path, Shader sh, Color col, float smooth, float metal, string baseTexPath = null, string normTexPath = null, Vector2? tiling = null, float bump = 0.6f, string aoTexPath = null)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path) ?? new Material(sh);
            m.shader = sh;
            m.enableInstancing = true;
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            Vector2 til = tiling ?? Vector2.one;
            m.SetTextureScale("_BaseMap", til);
            m.SetTexture("_BaseMap", !string.IsNullOrEmpty(baseTexPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(baseTexPath) : null);
            if (!string.IsNullOrEmpty(normTexPath))
            {
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normTexPath));
                m.SetFloat("_BumpScale", bump);
                m.SetTextureScale("_BumpMap", til);
                m.EnableKeyword("_NORMALMAP");
            }
            else
            {
                m.SetTexture("_BumpMap", null);
                m.DisableKeyword("_NORMALMAP");
            }
            if (!string.IsNullOrEmpty(aoTexPath))
            {
                m.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(aoTexPath));
                m.SetFloat("_OcclusionStrength", 0.78f);
                m.EnableKeyword("_OCCLUSIONMAP");
            }
            else
            {
                m.SetTexture("_OcclusionMap", null);
                m.DisableKeyword("_OCCLUSIONMAP");
            }
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            if (!AssetDatabase.Contains(m)) AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material MakeTransparentDecalMat(string path, Shader sh, Color col, Texture2D tex, float smooth = 0.0f, float metal = 0f)
        {
            var m = MakeMat(path, sh, col, smooth, metal);
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            // Disable environment reflections & specular highlights on alpha-0 background pixels so decals NEVER show rectangular borders!
            m.SetFloat("_EnvironmentReflections", 0f);
            m.SetFloat("_SpecularHighlights", smooth > 0.5f ? 1f : 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            if (smooth <= 0.5f) m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            else m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.SetShaderPassEnabled("DepthOnly", false);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Mesh GetOrCreateOrganicPuddleMesh(string meshName, float radius = 0.5f, int segs = 28, int seed = 5)
        {
            string path = $"{MeshDir}/{meshName}.asset";
            var verts = new List<Vector3>(segs + 2) { Vector3.zero };
            var uvs = new List<Vector2>(segs + 2) { new Vector2(0.5f, 0.5f) };
            var tris = new List<int>(segs * 3);
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float r = radius * (0.80f + 0.16f * Mathf.Sin(a * 3f + seed) + 0.09f * Mathf.Cos(a * 5f - seed * 1.3f));
                float cx = Mathf.Cos(a) * r;
                float cz = Mathf.Sin(a) * r;
                verts.Add(new Vector3(cx, 0f, cz));
                uvs.Add(new Vector2(0.5f + cx, 0.5f + cz));
            }
            // Faces +Y upward cleanly!
            for (int i = 0; i < segs; i++)
            {
                tris.Add(0);
                tris.Add(i + 2);
                tris.Add(i + 1);
            }
            return SaveMeshAsset(path, meshName, verts, uvs, tris);
        }

        public static Material MakeMirrorMat(string path, Shader sh)
        {
            var m = MakeMat(path, sh, new Color(0.68f, 0.74f, 0.78f), 0.90f, 0.88f);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material MakeEmissiveMat(string path, Shader sh, Color col, Color emit, Texture2D tex = null)
        {
            var m = MakeMat(path, sh, col, 0.14f, 0f);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emit);
            if (tex != null) m.SetTexture("_EmissionMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material MakeUnlitMat(string path, Color col, Texture2D tex = null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path) ?? new Material(sh);
            m.shader = sh;
            m.SetColor("_BaseColor", col);
            m.SetTexture("_BaseMap", tex);
            if (!AssetDatabase.Contains(m)) AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material MakeGlassMat(string path, Shader sh, Color tint)
        {
            var m = MakeMat(path, sh, tint, 0.80f, 0f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.SetShaderPassEnabled("DepthOnly", false);
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Procedural curved architecture & sun-gobo cookie generator for Act 5 Floor 23 (Poolrooms).
    /// Creates smooth organic coping islands, curved amphitheater back walls, vaulted ceiling coves,
    /// and a seamless dappled-cloud/wave gobo Light Cookie (100% commercial-safe, 0 external downloads).
    /// </summary>
    public static class PoolroomsProceduralGeometry
    {
        public const string CookieAssetPath = "Assets/_Project/Materials/Act5/Poolrooms_SunGoboCookie.png";
        public const string DirCloudCookieAssetPath = "Assets/_Project/Materials/Act5/Poolrooms_CloudSunCookie.png";

        /// <summary>
        /// Seamless grayscale cloud-shadow cookie for Act 5 Floor 23 Directional Sunlight.
        /// Produces crisp sunlit patches with soft dappled cloud edges across columns & walls (Ref #1).
        /// Strictly Clamp01 on PerlinNoise -> zero NaN values.
        /// </summary>
        public static Texture2D EnsureCloudDirCookie()
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    // Soft sunlit sky-cloud cookie (Ref #1): broad open sunlit lower 65% so columns wrap continuously in light,
                    // with delicate organic cloud-break wisps across the upper/mid back wall (never pitch black!)
                    float n1 = Mathf.Clamp01(Mathf.PerlinNoise(u * 3.1f + 2.4f, v * 2.2f + 1.1f));
                    float n2 = Mathf.Clamp01(Mathf.PerlinNoise(u * 6.8f + 9.2f, v * 4.8f + 5.7f));
                    float n3 = Mathf.Clamp01(Mathf.PerlinNoise(u * 13.0f - 1.8f, v * 9.5f + 3.1f));
                    float fbm = Mathf.Clamp01(n1 * 0.55f + n2 * 0.30f + n3 * 0.15f);

                    // Continuous sunlit base (0.90..1.0) on lower 2/3, soft wispy cloud dappled shadows (0.38..1.0) higher up
                    float lowerOpen = Mathf.SmoothStep(0.76f, 0.28f, v);
                    float clouds = Mathf.Lerp(0.38f, 1.0f, Mathf.SmoothStep(0.32f, 0.62f, fbm));
                    float final = Mathf.Clamp01(Mathf.Lerp(clouds, Mathf.Max(clouds, 0.90f), lowerOpen * 0.80f));
                    px[y * size + x] = new Color(final, final, final, final);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(DirCloudCookieAssetPath));
            File.WriteAllBytes(DirCloudCookieAssetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(DirCloudCookieAssetPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(DirCloudCookieAssetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Cookie;
                imp.textureShape = TextureImporterShape.Texture2D;
                imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.mipmapEnabled = true;
                imp.maxTextureSize = 512;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(DirCloudCookieAssetPath);
        }

        public static Texture2D EnsureSunGoboCookie()
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    // Radial soft spotlight falloff (keeps cookie edges spotless)
                    float dx = (u - 0.5f) * 2f;
                    float dy = (v - 0.5f) * 2f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.SmoothStep(1.0f, 0.58f, r);

                    // Soft horizontal window band (lower-middle bright, upper softly shadowed like Ref #1!)
                    float band = Mathf.SmoothStep(0.08f, 0.28f, v) * Mathf.SmoothStep(0.84f, 0.56f, v);

                    // Cloud-like / dappled water-reflection gobo modulation (strictly Clamp01 Perlin -> zero NaN!)
                    float n1 = Mathf.Clamp01(Mathf.PerlinNoise(u * 4.2f + 1.3f, v * 3.6f + 2.7f));
                    float n2 = Mathf.Clamp01(Mathf.PerlinNoise(u * 9.5f - 3.1f, v * 7.8f + 0.9f));
                    float clouds = Mathf.Lerp(0.45f, 1.0f, Mathf.SmoothStep(0.28f, 0.78f, n1 * 0.72f + n2 * 0.28f));

                    // Subtle diagonal mullion / wave-caustic streaks near lower edge
                    float wave = Mathf.Clamp01(Mathf.PerlinNoise(u * 14f + v * 2.5f, v * 6f - u * 1.4f));
                    float causticRibbon = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(wave * 2f - 1f)), 2.2f);
                    float lowerBoost = Mathf.Lerp(0.0f, 0.35f, Mathf.SmoothStep(0.55f, 0.18f, v));

                    float val = Mathf.Clamp01(edge * band * (clouds * 0.85f + causticRibbon * lowerBoost));
                    px[y * size + x] = new Color(val, val, val, val);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(CookieAssetPath));
            File.WriteAllBytes(CookieAssetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(CookieAssetPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(CookieAssetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Cookie;
                imp.textureShape = TextureImporterShape.Texture2D;
                imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.mipmapEnabled = true;
                imp.maxTextureSize = 512;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(CookieAssetPath);
        }

        /// <summary>
        /// Builds a thick rounded-lip organic stadium/capsule island coping around a curved segment (smooth edge + flush dry deck).
        /// </summary>
        public static GameObject CreateOrganicCopingSegment(string name, Transform parent, Vector3 pA, Vector3 pB,
            float halfWidth, float topY, float thickness, Material mat, string assetSaveDir)
        {
            const int arcSegs = 16;
            Vector3 dir = (pB - pA); dir.y = 0f;
            float len = dir.magnitude;
            if (len < 0.01f) dir = Vector3.forward; else dir /= len;
            Vector3 right = new Vector3(dir.z, 0f, -dir.x);

            // Build clean stadium outline CCW in XZ (a = 0..PI on +dir end cap, PI..2PI on -dir end cap) -> NO bowtie!
            var pts = new Vector2[arcSegs * 2 + 2];
            int k = 0;
            // End cap around pB (+dir): +right (0) -> +dir (PI/2) -> -right (PI)
            for (int i = 0; i <= arcSegs; i++)
            {
                float a = Mathf.Lerp(0f, Mathf.PI, i / (float)arcSegs);
                Vector3 wp = pB + (right * Mathf.Cos(a) + dir * Mathf.Sin(a)) * halfWidth;
                pts[k++] = new Vector2(wp.x, wp.z);
            }
            // End cap around pA (-dir): -right (PI) -> -dir (3PI/2) -> +right (2PI)
            for (int i = 0; i <= arcSegs; i++)
            {
                float a = Mathf.Lerp(Mathf.PI, Mathf.PI * 2f, i / (float)arcSegs);
                Vector3 wp = pA + (right * Mathf.Cos(a) + dir * Mathf.Sin(a)) * halfWidth;
                pts[k++] = new Vector2(wp.x, wp.z);
            }

            Vector2 center = new Vector2((pA.x + pB.x) * 0.5f, (pA.z + pB.z) * 0.5f);
            float botY = topY - thickness;
            float lipBevel = 0.045f; // subtle rounded top coping lip!

            int n = pts.Length;
            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            // Top flat cap (inset slightly for bevel lip)
            int topCenter = verts.Count;
            verts.Add(new Vector3(center.x, topY, center.y));
            uvs.Add(center);
            int topRingStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 toC = (pts[i] - center).normalized;
                Vector2 inner = pts[i] - toC * lipBevel;
                verts.Add(new Vector3(inner.x, topY, inner.y));
                uvs.Add(inner);
            }
            // In Unity left-handed coords (+X right, +Z forward, +Y up), cross(i1-c, i-c) = +Y UP!
            for (int i = 0; i < n; i++)
            {
                int i1 = (i + 1) % n;
                tris.Add(topCenter); tris.Add(topRingStart + i1); tris.Add(topRingStart + i);
            }

            // Rounded beveled lip + vertical side skirt (outward facing normals!)
            int midRingStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(pts[i].x, topY - lipBevel, pts[i].y));
                uvs.Add(pts[i]);
            }
            int botRingStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(pts[i].x, botY, pts[i].y));
                uvs.Add(pts[i]);
            }
            for (int i = 0; i < n; i++)
            {
                int i1 = (i + 1) % n;
                // Bevel strip (outward facing)
                tris.Add(topRingStart + i); tris.Add(topRingStart + i1); tris.Add(midRingStart + i1);
                tris.Add(topRingStart + i); tris.Add(midRingStart + i1); tris.Add(midRingStart + i);
                // Side wall strip (outward facing)
                tris.Add(midRingStart + i); tris.Add(midRingStart + i1); tris.Add(botRingStart + i1);
                tris.Add(midRingStart + i); tris.Add(botRingStart + i1); tris.Add(botRingStart + i);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveMeshAsset(mesh, $"{assetSaveDir}/{name}.asset");

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{assetSaveDir}/{name}.asset");
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            mr.receiveShadows = true;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            return go;
        }

        /// <summary>
        /// Builds a smooth curved amphitheater wall arc sweeping behind Zone 2 (Ref #1 signature curved back wall!).
        /// </summary>
        public static GameObject CreateCurvedWallArc(string name, Transform parent, float centerX, float centerZ,
            float radius, float startDeg, float endDeg, float botY, float topY, int segments, Material mat, string assetSaveDir)
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            float arcLen = 0f;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float rad = Mathf.Lerp(startDeg, endDeg, t) * Mathf.Deg2Rad;
                float x = centerX + Mathf.Sin(rad) * radius;
                float z = centerZ + Mathf.Cos(rad) * radius;
                if (i > 0) arcLen += Mathf.Abs((endDeg - startDeg) * Mathf.Deg2Rad / segments * radius);
                verts.Add(new Vector3(x, botY, z)); uvs.Add(new Vector2(arcLen, botY));
                verts.Add(new Vector3(x, topY, z)); uvs.Add(new Vector2(arcLen, topY));
            }
            for (int i = 0; i < segments; i++)
            {
                int v0 = i * 2;
                // Inward facing toward pool center (TwoSided shadow caster so zero leaks!)
                tris.Add(v0); tris.Add(v0 + 2); tris.Add(v0 + 3);
                tris.Add(v0); tris.Add(v0 + 3); tris.Add(v0 + 1);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            SaveMeshAsset(mesh, $"{assetSaveDir}/{name}.asset");

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{assetSaveDir}/{name}.asset");
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.TwoSided;
            mr.receiveShadows = true;
            return go;
        }

        /// <summary>
        /// Builds a smooth vaulted ceiling cove along Z where wall meets ceiling (Ref #1 organic architectural softness!).
        /// </summary>
        public static GameObject CreateVaultedCoveZ(string name, Transform parent, float wallX, float ceilY,
            float zStart, float zEnd, float radius, bool onEastSide, Material mat, string assetSaveDir)
        {
            const int segs = 12;
            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            float sign = onEastSide ? -1f : 1f;
            float cx = wallX + sign * radius;
            float cy = ceilY - radius;
            for (int i = 0; i <= segs; i++)
            {
                float a = Mathf.Lerp(0f, Mathf.PI * 0.5f, i / (float)segs);
                float x = cx - sign * Mathf.Cos(a) * radius;
                float y = cy + Mathf.Sin(a) * radius;
                verts.Add(new Vector3(x, y, zStart)); uvs.Add(new Vector2(i / (float)segs, 0f));
                verts.Add(new Vector3(x, y, zEnd));   uvs.Add(new Vector2(i / (float)segs, zEnd - zStart));
            }
            for (int i = 0; i < segs; i++)
            {
                int v0 = i * 2;
                if (onEastSide)
                {
                    tris.Add(v0); tris.Add(v0 + 2); tris.Add(v0 + 3);
                    tris.Add(v0); tris.Add(v0 + 3); tris.Add(v0 + 1);
                }
                else
                {
                    tris.Add(v0); tris.Add(v0 + 3); tris.Add(v0 + 2);
                    tris.Add(v0); tris.Add(v0 + 1); tris.Add(v0 + 3);
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            SaveMeshAsset(mesh, $"{assetSaveDir}/{name}.asset");

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{assetSaveDir}/{name}.asset");
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off; // decorative interior cove inside sealed box
            mr.receiveShadows = true;
            return go;
        }

        private static void SaveMeshAsset(Mesh mesh, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
        }
    }
}

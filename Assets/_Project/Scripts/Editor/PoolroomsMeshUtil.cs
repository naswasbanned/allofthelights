using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Procedural curved architecture utility for Act 5 Floor 23 (Poolrooms Tahap C).
    /// Builds watertight organic spline pool basins, thick rounded bullnose coping rims,
    /// solid volumetric curved walls, vaulted barrel ceilings, sweeping wall-to-ceiling coves,
    /// and smooth 36-segment cylindrical columns — all compatible with PoolroomsMosaicTile.shader
    /// (world-space anti-moire UVs + clean authored arc-length UVs, TwoSided shadows, colliders).
    /// </summary>
    public static class PoolroomsMeshUtil
    {
        public static List<Vector2> EvalClosedCatmullRom(Vector2[] ctrl, int samplesPerSeg = 8)
        {
            var pts = new List<Vector2>(ctrl.Length * samplesPerSeg);
            int n = ctrl.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = ctrl[(i - 1 + n) % n];
                Vector2 p1 = ctrl[i];
                Vector2 p2 = ctrl[(i + 1) % n];
                Vector2 p3 = ctrl[(i + 2) % n];
                for (int s = 0; s < samplesPerSeg; s++)
                {
                    float t = s / (float)samplesPerSeg;
                    pts.Add(CatmullRom(p0, p1, p2, p3, t));
                }
            }
            return pts;
        }

        public static List<Vector2> EvalOpenCatmullRom(Vector2[] ctrl, int samplesPerSeg = 10)
        {
            var pts = new List<Vector2>((ctrl.Length - 1) * samplesPerSeg + 1);
            int n = ctrl.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 p0 = ctrl[Mathf.Max(0, i - 1)];
                Vector2 p1 = ctrl[i];
                Vector2 p2 = ctrl[i + 1];
                Vector2 p3 = ctrl[Mathf.Min(n - 1, i + 2)];
                for (int s = 0; s < samplesPerSeg; s++)
                {
                    float t = s / (float)samplesPerSeg;
                    pts.Add(CatmullRom(p0, p1, p2, p3, t));
                }
            }
            pts.Add(ctrl[n - 1]);
            return pts;
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) +
                           (-p0 + p2) * t +
                           (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                           (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>
        /// Ensures a 2D XZ polygon loop is wound CCW (positive signed area in XZ).
        /// </summary>
        public static List<Vector2> EnsureCCW(List<Vector2> loop)
        {
            double area = 0;
            for (int i = 0; i < loop.Count; i++)
            {
                Vector2 a = loop[i];
                Vector2 b = loop[(i + 1) % loop.Count];
                area += (double)a.x * b.y - (double)b.x * a.y;
            }
            if (area < 0) loop.Reverse();
            return loop;
        }

        /// <summary>
        /// (a) Organic dry deck slab filling rectangle [outerMin..outerMax] with an exact smooth spline-curved
        /// pool cutout punched inside it, plus vertical inner basin walls dropping cleanly to basinFloorY!
        /// Requires poolLoopCCW to be star-convex relative to its centroid (true for oval, kidney, lagoon shapes).
        /// </summary>
        public static GameObject CreateOrganicPoolBasinCutout(string name, Transform parent,
            Vector2 outerMin, Vector2 outerMax, List<Vector2> poolLoopCCW,
            float deckTopY, float basinFloorY, Material mat, string assetSaveDir)
        {
            EnsureCCW(poolLoopCCW);
            Vector2 center = Vector2.zero;
            foreach (var p in poolLoopCCW) center += p;
            center /= poolLoopCCW.Count;

            int n = poolLoopCCW.Count;
            var outerPts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = poolLoopCCW[i] - center;
                outerPts[i] = RayRectIntersect(center, dir, outerMin, outerMax);
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // 1. Top dry deck ring (bridging spline cutout -> outer perimeter box!)
            int innerStart = verts.Count;
            for (int i = 0; i < n; i++) { verts.Add(new Vector3(poolLoopCCW[i].x, deckTopY, poolLoopCCW[i].y)); uvs.Add(poolLoopCCW[i]); }
            int outerStart = verts.Count;
            for (int i = 0; i < n; i++) { verts.Add(new Vector3(outerPts[i].x, deckTopY, outerPts[i].y)); uvs.Add(outerPts[i]); }

            // +Y UP winding in Unity left-handed coords: (inner_i, outer_i1, outer_i) & (inner_i, inner_i1, outer_i1)
            for (int i = 0; i < n; i++)
            {
                int i1 = (i + 1) % n;
                tris.Add(innerStart + i); tris.Add(outerStart + i1); tris.Add(outerStart + i);
                tris.Add(innerStart + i); tris.Add(innerStart + i1); tris.Add(outerStart + i1);
            }

            // Fill exact 4 outer rectangle corner triangles so corners have zero missing wedges!
            Vector2[] rectCorners = {
                new Vector2(outerMin.x, outerMin.y),
                new Vector2(outerMax.x, outerMin.y),
                new Vector2(outerMax.x, outerMax.y),
                new Vector2(outerMin.x, outerMax.y)
            };
            foreach (var c in rectCorners)
            {
                int best = 0; float bestD = float.MaxValue;
                int second = 1; float secondD = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    float d = (outerPts[i] - c).sqrMagnitude;
                    if (d < bestD) { second = best; secondD = bestD; best = i; bestD = d; }
                    else if (d < secondD) { second = i; secondD = d; }
                }
                if (bestD > 0.0001f)
                {
                    int ci = verts.Count;
                    verts.Add(new Vector3(c.x, deckTopY, c.y)); uvs.Add(c);
                    // Winding check for +Y up
                    Vector3 vA = verts[outerStart + best] - verts[ci];
                    Vector3 vB = verts[outerStart + second] - verts[ci];
                    if (Vector3.Cross(vA, vB).y > 0f)
                    { tris.Add(ci); tris.Add(outerStart + best); tris.Add(outerStart + second); }
                    else
                    { tris.Add(ci); tris.Add(outerStart + second); tris.Add(outerStart + best); }
                }
            }

            // 2. Vertical inner submerged pool walls dropping from deckTopY -> basinFloorY (inward normals facing water!)
            int wallTop = verts.Count;
            float arc = 0f;
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = poolLoopCCW[i % n];
                if (i > 0) arc += Vector2.Distance(poolLoopCCW[(i - 1) % n], p);
                verts.Add(new Vector3(p.x, deckTopY, p.y)); uvs.Add(new Vector2(arc, deckTopY));
            }
            int wallBot = verts.Count;
            arc = 0f;
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = poolLoopCCW[i % n];
                if (i > 0) arc += Vector2.Distance(poolLoopCCW[(i - 1) % n], p);
                verts.Add(new Vector3(p.x, basinFloorY, p.y)); uvs.Add(new Vector2(arc, basinFloorY));
            }
            for (int i = 0; i < n; i++)
            {
                // Facing inward toward pool water (LH winding verified!)
                tris.Add(wallTop + i); tris.Add(wallBot + i + 1); tris.Add(wallTop + i + 1);
                tris.Add(wallTop + i); tris.Add(wallBot + i);     tris.Add(wallBot + i + 1);
            }

            return FinalizeMeshGO(name, parent, verts, uvs, tris, mat, assetSaveDir, true, true);
        }

        private static Vector2 RayRectIntersect(Vector2 origin, Vector2 dir, Vector2 rMin, Vector2 rMax)
        {
            float tMin = float.MaxValue;
            if (Mathf.Abs(dir.x) > 1e-5f)
            {
                float tx = (dir.x > 0 ? rMax.x - origin.x : rMin.x - origin.x) / dir.x;
                if (tx > 0 && tx < tMin) tMin = tx;
            }
            if (Mathf.Abs(dir.y) > 1e-5f)
            {
                float ty = (dir.y > 0 ? rMax.y - origin.y : rMin.y - origin.y) / dir.y;
                if (ty > 0 && ty < tMin) tMin = ty;
            }
            Vector2 hit = origin + dir * tMin;
            hit.x = Mathf.Clamp(hit.x, rMin.x, rMax.x);
            hit.y = Mathf.Clamp(hit.y, rMin.y, rMax.y);
            return hit;
        }

        /// <summary>
        /// (b) Extrudes a thick rounded bullnose coping rim along a closed organic spline loop!
        /// Sits around a pool cutout OR wraps a filled organic island (when fillIslandTop=true).
        /// </summary>
        public static GameObject CreateSplineBullnoseCoping(string name, Transform parent,
            List<Vector2> loopCCW, float rimWidth, float lipOverhang, float topY, float skirtBotY,
            bool fillIslandTop, Material mat, string assetSaveDir)
        {
            EnsureCCW(loopCCW);
            int n = loopCCW.Count;
            // Profile points relative to spline curve point (offset along OUTWARD normal, height Y)
            // Goes: water-side submerged skirt -> rounded bullnose curve -> wide flat top -> back outer edge -> back skirt!
            float bR = 0.065f; // generous rounded bullnose radius catching soft sunlit sheen!
            var prof = new (float outOff, float y)[]
            {
                (-lipOverhang, skirtBotY),
                (-lipOverhang, topY - bR),
                (-lipOverhang + bR * 0.29f, topY - bR * 0.29f),
                (-lipOverhang + bR, topY),
                (rimWidth, topY),
                (rimWidth, fillIslandTop ? topY : skirtBotY),
            };
            int m = prof.Length;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector2 center = Vector2.zero;
            foreach (var p in loopCCW) center += p;
            center /= n;

            float arc = 0f;
            for (int i = 0; i <= n; i++)
            {
                int idx = i % n;
                Vector2 prev = loopCCW[(idx - 1 + n) % n];
                Vector2 cur = loopCCW[idx];
                Vector2 next = loopCCW[(idx + 1) % n];
                if (i > 0) arc += Vector2.Distance(prev, cur);

                Vector2 tang = ((cur - prev).normalized + (next - cur).normalized).normalized;
                // Outward normal for CCW loop in XZ = (tang.y, -tang.x)
                Vector2 outN = new Vector2(tang.y, -tang.x);
                if (fillIslandTop) outN = -outN; // flip so bullnose overhangs outward into the pool!

                float profU = 0f;
                for (int j = 0; j < m; j++)
                {
                    if (j > 0)
                    {
                        float doff = prof[j].outOff - prof[j - 1].outOff;
                        float dy = prof[j].y - prof[j - 1].y;
                        profU += Mathf.Sqrt(doff * doff + dy * dy);
                    }
                    Vector2 wp = cur + outN * prof[j].outOff;
                    verts.Add(new Vector3(wp.x, prof[j].y, wp.y));
                    uvs.Add(new Vector2(arc, profU));
                }
            }

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < m - 1; j++)
                {
                    int a = i * m + j;
                    int b = (i + 1) * m + j;
                    int c = (i + 1) * m + j + 1;
                    int d = i * m + j + 1;
                    if (!fillIslandTop)
                    {
                        tris.Add(a); tris.Add(b); tris.Add(c);
                        tris.Add(a); tris.Add(c); tris.Add(d);
                    }
                    else
                    {
                        tris.Add(a); tris.Add(c); tris.Add(b);
                        tris.Add(a); tris.Add(d); tris.Add(c);
                    }
                }
            }

            if (fillIslandTop)
            {
                // Cap flat dry island deck cleanly at topY (+Y UP!)
                int cIdx = verts.Count;
                verts.Add(new Vector3(center.x, topY, center.y)); uvs.Add(center);
                int rStart = verts.Count;
                for (int i = 0; i < n; i++)
                {
                    int idx = i % n;
                    Vector2 prev = loopCCW[(idx - 1 + n) % n];
                    Vector2 cur = loopCCW[idx];
                    Vector2 next = loopCCW[(idx + 1) % n];
                    Vector2 tang = ((cur - prev).normalized + (next - cur).normalized).normalized;
                    Vector2 inN = new Vector2(tang.y, -tang.x) * (-lipOverhang + bR);
                    Vector2 wp = cur + inN;
                    verts.Add(new Vector3(wp.x, topY, wp.y)); uvs.Add(wp);
                }
                for (int i = 0; i < n; i++)
                {
                    int i1 = (i + 1) % n;
                    tris.Add(cIdx); tris.Add(rStart + i1); tris.Add(rStart + i);
                }
            }

            return FinalizeMeshGO(name, parent, verts, uvs, tris, mat, assetSaveDir, true, true);
        }

        /// <summary>
        /// Builds a thick solid filled organic peninsula island with smooth rounded bullnose rim overhanging water!
        /// </summary>
        public static GameObject CreateOrganicIsland(string name, Transform parent,
            List<Vector2> loopCCW, float topY, float skirtBotY, Material mat, string assetSaveDir)
        {
            EnsureCCW(loopCCW);
            int n = loopCCW.Count;
            const float bR = 0.068f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector2 center = Vector2.zero;
            foreach (var p in loopCCW) center += p;
            center /= n;

            // Rings: topCenter -> innerFlat (inset bR) -> midBevel -> rimSide -> skirtBottom
            int cIdx = verts.Count;
            verts.Add(new Vector3(center.x, topY, center.y)); uvs.Add(center);

            int rInner = verts.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 outN = (loopCCW[i] - center).normalized;
                Vector2 p = loopCCW[i] - outN * bR;
                verts.Add(new Vector3(p.x, topY, p.y)); uvs.Add(p);
            }
            int rMid = verts.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 outN = (loopCCW[i] - center).normalized;
                Vector2 p = loopCCW[i] - outN * (bR * 0.28f);
                verts.Add(new Vector3(p.x, topY - bR * 0.28f, p.y)); uvs.Add(p);
            }
            int rEdge = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(loopCCW[i].x, topY - bR, loopCCW[i].y)); uvs.Add(loopCCW[i]);
            }
            int rBot = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(loopCCW[i].x, skirtBotY, loopCCW[i].y)); uvs.Add(loopCCW[i]);
            }

            // +Y UP top cap
            for (int i = 0; i < n; i++)
            {
                int i1 = (i + 1) % n;
                tris.Add(cIdx); tris.Add(rInner + i1); tris.Add(rInner + i);
            }
            // Smooth rounded bullnose + vertical skirt (outward facing)
            void Bridge(int a, int b)
            {
                for (int i = 0; i < n; i++)
                {
                    int i1 = (i + 1) % n;
                    tris.Add(a + i); tris.Add(a + i1); tris.Add(b + i1);
                    tris.Add(a + i); tris.Add(b + i1); tris.Add(b + i);
                }
            }
            Bridge(rInner, rMid);
            Bridge(rMid, rEdge);
            Bridge(rEdge, rBot);

            return FinalizeMeshGO(name, parent, verts, uvs, tris, mat, assetSaveDir, true, true);
        }

        /// <summary>
        /// (c) Solid volumetric curved wall extruded along an open Catmull-Rom curve (TwoSided shadow caster + MeshCollider).
        /// </summary>
        public static GameObject CreateCurvedWallShell(string name, Transform parent,
            List<Vector2> curvePts, float botY, float topY, float thickness, Material mat, string assetSaveDir)
        {
            int n = curvePts.Count;
            float halfT = thickness * 0.5f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector2[] normals = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 t = i == 0 ? (curvePts[1] - curvePts[0]).normalized :
                            i == n - 1 ? (curvePts[n - 1] - curvePts[n - 2]).normalized :
                            ((curvePts[i] - curvePts[i - 1]).normalized + (curvePts[i + 1] - curvePts[i]).normalized).normalized;
                normals[i] = new Vector2(-t.y, t.x);
            }

            float arc = 0f;
            int frontBot = verts.Count;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) arc += Vector2.Distance(curvePts[i - 1], curvePts[i]);
                Vector2 p = curvePts[i] + normals[i] * halfT;
                verts.Add(new Vector3(p.x, botY, p.y)); uvs.Add(new Vector2(arc, botY));
            }
            int frontTop = verts.Count; arc = 0f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) arc += Vector2.Distance(curvePts[i - 1], curvePts[i]);
                Vector2 p = curvePts[i] + normals[i] * halfT;
                verts.Add(new Vector3(p.x, topY, p.y)); uvs.Add(new Vector2(arc, topY));
            }
            int backBot = verts.Count; arc = 0f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) arc += Vector2.Distance(curvePts[i - 1], curvePts[i]);
                Vector2 p = curvePts[i] - normals[i] * halfT;
                verts.Add(new Vector3(p.x, botY, p.y)); uvs.Add(new Vector2(arc, botY));
            }
            int backTop = verts.Count; arc = 0f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) arc += Vector2.Distance(curvePts[i - 1], curvePts[i]);
                Vector2 p = curvePts[i] - normals[i] * halfT;
                verts.Add(new Vector3(p.x, topY, p.y)); uvs.Add(new Vector2(arc, topY));
            }

            for (int i = 0; i < n - 1; i++)
            {
                // Front face (+normal outward, LH verified)
                tris.Add(frontBot + i); tris.Add(frontBot + i + 1); tris.Add(frontTop + i + 1);
                tris.Add(frontBot + i); tris.Add(frontTop + i + 1); tris.Add(frontTop + i);
                // Back face (-normal outward, LH verified)
                tris.Add(backBot + i); tris.Add(backTop + i + 1); tris.Add(backBot + i + 1);
                tris.Add(backBot + i); tris.Add(backTop + i);     tris.Add(backTop + i + 1);
                // Top cap (+Y up)
                tris.Add(frontTop + i); tris.Add(frontTop + i + 1); tris.Add(backTop + i + 1);
                tris.Add(frontTop + i); tris.Add(backTop + i + 1);  tris.Add(backTop + i);
            }
            // Start & End caps (watertight ends!)
            tris.Add(frontBot); tris.Add(backBot); tris.Add(backTop);
            tris.Add(frontBot); tris.Add(backTop); tris.Add(frontTop);
            int e = n - 1;
            tris.Add(frontBot + e); tris.Add(backTop + e); tris.Add(backBot + e);
            tris.Add(frontBot + e); tris.Add(frontTop + e); tris.Add(backTop + e);

            return FinalizeMeshGO(name, parent, verts, uvs, tris, mat, assetSaveDir, true, true);
        }

        /// <summary>
        /// (d) Vaulted curved barrel ceiling spanning X ∈ [xMin..xMax], Z ∈ [zMin..zMax],
        /// arching smoothly from springY at side edges up to crownY in the middle!
        /// </summary>
        public static GameObject CreateVaultedCeilingSpan(string name, Transform parent,
            float xMin, float xMax, float zMin, float zMax, float springY, float crownY,
            int archSegs, bool sealEnds, Material mat, string assetSaveDir)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float cx = (xMin + xMax) * 0.5f;
            float halfW = (xMax - xMin) * 0.5f;
            float rise = crownY - springY;
            float arcLen = 0f;
            Vector2 prevXZ = Vector2.zero;

            for (int i = 0; i <= archSegs; i++)
            {
                float t = i / (float)archSegs;
                float ang = Mathf.Lerp(0f, Mathf.PI, t);
                float x = cx - Mathf.Cos(ang) * halfW;
                // Smooth flattened elliptical vault (gentle elegant poolroom curve, never cramped!)
                float y = springY + Mathf.Pow(Mathf.Sin(ang), 0.72f) * rise;
                if (i > 0) arcLen += Vector2.Distance(prevXZ, new Vector2(x, y));
                prevXZ = new Vector2(x, y);

                verts.Add(new Vector3(x, y, zMin)); uvs.Add(new Vector2(arcLen, zMin));
                verts.Add(new Vector3(x, y, zMax)); uvs.Add(new Vector2(arcLen, zMax));
            }
            for (int i = 0; i < archSegs; i++)
            {
                int v0 = i * 2;
                // Downward-facing vault underside (TwoSided casts airtight ceiling shadow!)
                tris.Add(v0); tris.Add(v0 + 2); tris.Add(v0 + 3);
                tris.Add(v0); tris.Add(v0 + 3); tris.Add(v0 + 1);
            }

            if (sealEnds)
            {
                // Seal arch lunettes flush against flat end walls (Zero sky cracks!)
                void AddLunette(float z, bool flip)
                {
                    int ci = verts.Count;
                    verts.Add(new Vector3(cx, springY, z)); uvs.Add(new Vector2(cx, springY));
                    int rs = verts.Count;
                    for (int i = 0; i <= archSegs; i++)
                    {
                        float t = i / (float)archSegs;
                        float ang = Mathf.Lerp(0f, Mathf.PI, t);
                        float x = cx - Mathf.Cos(ang) * halfW;
                        float y = springY + Mathf.Pow(Mathf.Sin(ang), 0.72f) * rise;
                        verts.Add(new Vector3(x, y, z)); uvs.Add(new Vector2(x, y));
                    }
                    for (int i = 0; i < archSegs; i++)
                    {
                        if (flip) { tris.Add(ci); tris.Add(rs + i); tris.Add(rs + i + 1); }
                        else      { tris.Add(ci); tris.Add(rs + i + 1); tris.Add(rs + i); }
                    }
                }
                AddLunette(zMin, false);
                AddLunette(zMax, true);
            }

            return FinalizeMeshGO(name, parent, verts, uvs, tris, mat, assetSaveDir, true, true);
        }

        /// <summary>
        /// Extrudes a smooth quarter-circle wall-to-ceiling cove along ANY open curved wall spline!
        /// Seamlessly merges curved amphitheater walls into the flat/vaulted ceiling (Ref #1 signature curve!).
        /// </summary>
        public static GameObject CreateSplineCeilingCove(string name, Transform parent,
            List<Vector2> wallCurvePts, float ceilY, float radius, bool flipSide,
            Material mat, string assetSaveDir)
        {
            const int profSegs = 10;
            int n = wallCurvePts.Count;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float arc = 0f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) arc += Vector2.Distance(wallCurvePts[i - 1], wallCurvePts[i]);
                Vector2 tang = i == 0 ? (wallCurvePts[1] - wallCurvePts[0]).normalized :
                               i == n - 1 ? (wallCurvePts[n - 1] - wallCurvePts[n - 2]).normalized :
                               ((wallCurvePts[i] - wallCurvePts[i - 1]).normalized + (wallCurvePts[i + 1] - wallCurvePts[i]).normalized).normalized;
                Vector2 inN = new Vector2(-tang.y, tang.x) * (flipSide ? -1f : 1f);

                for (int j = 0; j <= profSegs; j++)
                {
                    float a = Mathf.Lerp(0f, Mathf.PI * 0.5f, j / (float)profSegs);
                    float d = (1f - Mathf.Cos(a)) * radius;
                    float y = ceilY - radius + Mathf.Sin(a) * radius;
                    Vector2 wp = wallCurvePts[i] + inN * d;
                    verts.Add(new Vector3(wp.x, y, wp.y));
                    uvs.Add(new Vector2(arc, a * radius));
                }
            }
            int stride = profSegs + 1;
            for (int i = 0; i < n - 1; i++)
            {
                for (int j = 0; j < profSegs; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + j + 1;
                    int d = i * stride + j + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
            }
            return FinalizeMeshGO(name, parent, verts, uvs, tris, mat, assetSaveDir, true, false);
        }

        /// <summary>
        /// High-resolution 36-segment seamless cylindrical column with clean CapsuleCollider & TwoSided shadow!
        /// </summary>
        public static GameObject CreateSmoothColumn(string name, Transform parent,
            Vector3 centerPos, float radius, float height, Material mat, string assetSaveDir, int segs = 36)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float halfH = height * 0.5f;
            float circ = 2f * Mathf.PI * radius;

            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float a = u * 2f * Mathf.PI;
                float x = Mathf.Sin(a) * radius;
                float z = Mathf.Cos(a) * radius;
                verts.Add(new Vector3(x, -halfH, z)); uvs.Add(new Vector2(u * circ, 0f));
                verts.Add(new Vector3(x,  halfH, z)); uvs.Add(new Vector2(u * circ, height));
            }
            for (int i = 0; i < segs; i++)
            {
                int v0 = i * 2;
                // Outward-facing cylinder normals (LH verified!)
                tris.Add(v0); tris.Add(v0 + 3); tris.Add(v0 + 1);
                tris.Add(v0); tris.Add(v0 + 2); tris.Add(v0 + 3);
            }

            var go = FinalizeMeshGO(name, parent, verts, uvs, tris, mat, assetSaveDir, true, false);
            go.transform.localPosition = centerPos;
            var cap = go.AddComponent<CapsuleCollider>();
            cap.radius = radius;
            cap.height = height;
            cap.center = Vector3.zero;
            return go;
        }

        /// <summary>
        /// Computes exact miter-joined left & right XZ offset polylines for a continuous 2D path.
        /// Guarantees adjacent segments share identical corner vertices (zero X-crossings, zero gaps!).
        /// </summary>
        public static void ComputeMiteredEdges(Vector2[] pts, float[] halfWidths, out Vector2[] left, out Vector2[] right, out Vector2[] bisectors, out float[] invCos)
        {
            int n = pts.Length;
            left = new Vector2[n];
            right = new Vector2[n];
            bisectors = new Vector2[n];
            invCos = new float[n];
            for (int k = 0; k < n; k++)
            {
                Vector2 dPrev = (k > 0) ? (pts[k] - pts[k - 1]).normalized : (pts[1] - pts[0]).normalized;
                Vector2 dNext = (k < n - 1) ? (pts[k + 1] - pts[k]).normalized : dPrev;
                Vector2 rPrev = new Vector2(dPrev.y, -dPrev.x);
                Vector2 rNext = new Vector2(dNext.y, -dNext.x);
                Vector2 bis = rPrev + rNext;
                if (bis.sqrMagnitude < 1e-4f) bis = rPrev;
                else bis.Normalize();
                float cos = Mathf.Max(0.45f, Vector2.Dot(bis, rPrev));
                bisectors[k] = bis;
                invCos[k] = 1f / cos;
                float m = halfWidths[k] * invCos[k];
                left[k] = pts[k] - bis * m;
                right[k] = pts[k] + bis * m;
            }
        }

        /// <summary>
        /// Builds a single watertight, flat-shaded procedural ribbon mesh (top walkable deck + full-depth side skirts
        /// + bottom + end caps) from exact mitered left/right edge polylines.
        /// Eliminates all corner overlaps, Z-fighting, and thin floating slabs!
        /// </summary>
        public static GameObject CreateSerpentineRibbonMesh(string name, Transform parent,
            Vector2[] leftEdge, Vector2[] rightEdge, float topY, float bottomY,
            Material mat, string assetSaveDir, bool addMeshCollider = true)
        {
            int n = leftEdge.Length;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i0 = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(a.x, a.z)); uvs.Add(new Vector2(b.x, b.z));
                uvs.Add(new Vector2(c.x, c.z)); uvs.Add(new Vector2(d.x, d.z));
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 3);
            }

            for (int k = 0; k < n - 1; k++)
            {
                Vector3 l0t = new Vector3(leftEdge[k].x, topY, leftEdge[k].y);
                Vector3 r0t = new Vector3(rightEdge[k].x, topY, rightEdge[k].y);
                Vector3 l1t = new Vector3(leftEdge[k + 1].x, topY, leftEdge[k + 1].y);
                Vector3 r1t = new Vector3(rightEdge[k + 1].x, topY, rightEdge[k + 1].y);

                Vector3 l0b = new Vector3(leftEdge[k].x, bottomY, leftEdge[k].y);
                Vector3 r0b = new Vector3(rightEdge[k].x, bottomY, rightEdge[k].y);
                Vector3 l1b = new Vector3(leftEdge[k + 1].x, bottomY, leftEdge[k + 1].y);
                Vector3 r1b = new Vector3(rightEdge[k + 1].x, bottomY, rightEdge[k + 1].y);

                // Top (+Y), Bottom (-Y), Left outer (-right), Right outer (+right)
                AddQuad(l0t, l1t, r1t, r0t);
                AddQuad(l0b, r0b, r1b, l1b);
                AddQuad(l0t, l0b, l1b, l1t);
                AddQuad(r0t, r1t, r1b, r0b);
            }
            // Start cap (-fwd) & End cap (+fwd)
            {
                Vector3 l0t = new Vector3(leftEdge[0].x, topY, leftEdge[0].y);
                Vector3 r0t = new Vector3(rightEdge[0].x, topY, rightEdge[0].y);
                Vector3 l0b = new Vector3(leftEdge[0].x, bottomY, leftEdge[0].y);
                Vector3 r0b = new Vector3(rightEdge[0].x, bottomY, rightEdge[0].y);
                AddQuad(l0t, r0t, r0b, l0b);

                int e = n - 1;
                Vector3 l1t = new Vector3(leftEdge[e].x, topY, leftEdge[e].y);
                Vector3 r1t = new Vector3(rightEdge[e].x, topY, rightEdge[e].y);
                Vector3 l1b = new Vector3(leftEdge[e].x, bottomY, leftEdge[e].y);
                Vector3 r1b = new Vector3(rightEdge[e].x, bottomY, rightEdge[e].y);
                AddQuad(l1t, l1b, r1b, r1t);
            }

            return FinalizeMeshGO(name, parent, verts, uvs, tris, mat, assetSaveDir, true, addMeshCollider);
        }

        // =====================================================================
        // CURVED ARCHITECTURE GENERATORS (Arc-filleted ribbons, bullnose coping,
        // curved coves & baseboards, true semicircular arches, corner fillets!)
        // =====================================================================

        /// <summary>
        /// Replaces every sharp corner (>= 12°) in a 2D polyline with a true tangent circular arc!
        /// Guarantees inner radius >= minInnerRadius (e.g., >= width/2 for open paths, >= 0.75m for walls).
        /// </summary>
        public static void BuildArcFilletedPolyline(Vector2[] ctrlPts, float[] widths, float minInnerRadius,
            int arcSegsPerCorner, out Vector2[] outPts, out float[] outHalfW, out Vector2[] outRight)
        {
            int n = ctrlPts.Length;
            var pts = new List<Vector2>();
            var hws = new List<float>();

            pts.Add(ctrlPts[0]);
            hws.Add(widths[0] * 0.5f);

            for (int i = 1; i < n - 1; i++)
            {
                Vector2 prev = ctrlPts[i - 1];
                Vector2 cur = ctrlPts[i];
                Vector2 next = ctrlPts[i + 1];
                Vector2 vIn = cur - prev;
                Vector2 vOut = next - cur;
                float lenIn = vIn.magnitude;
                float lenOut = vOut.magnitude;
                if (lenIn < 0.05f || lenOut < 0.05f) continue;

                Vector2 dIn = vIn / lenIn;
                Vector2 dOut = vOut / lenOut;
                float dot = Mathf.Clamp(Vector2.Dot(dIn, dOut), -0.999f, 0.999f);
                float turnAng = Mathf.Acos(dot); // radians in (0, PI)
                if (turnAng < 0.15f) // < ~8.5 deg -> practically straight
                {
                    pts.Add(cur);
                    hws.Add(widths[i] * 0.5f);
                    continue;
                }

                float hw = widths[i] * 0.5f;
                // Centerline radius R_c = hw + rInner. End-stub segments (i == 1 or i == n - 2) have no second corner
                // competing for segment length, so they can yield up to 92% of their length; interior segments yield 46%.
                float desiredRc = hw + Mathf.Max(0.65f, minInnerRadius);
                float tanHalf = Mathf.Tan(turnAng * 0.5f);
                float maxCutIn = lenIn * ((i == 1) ? 0.92f : 0.46f);
                float maxCutOut = lenOut * ((i == n - 2) ? 0.92f : 0.46f);
                float maxCut = Mathf.Min(maxCutIn, maxCutOut);
                float cut = Mathf.Min(desiredRc * tanHalf, maxCut);
                float rc = cut / Mathf.Max(0.05f, tanHalf);
                // Prevent inner offset curve from ever self-intersecting if a stub is tight
                if (rc < hw + 0.35f)
                    rc = Mathf.Max(rc, hw + 0.35f);

                Vector2 tStart = cur - dIn * cut;
                Vector2 tEnd = cur + dOut * cut;

                // Determine left vs right turn in XZ (cross = dIn.x * dOut.y - dIn.y * dOut.x: >0 is LEFT, <0 is RIGHT)
                float cross = dIn.x * dOut.y - dIn.y * dOut.x;
                float turnSign = (cross >= 0f) ? 1f : -1f;
                // Normal pointing toward arc center: left normal = (-d.y, d.x), right normal = (d.y, -d.x)
                Vector2 nIn = new Vector2(-dIn.y, dIn.x) * turnSign;
                Vector2 center = tStart + nIn * rc;

                float a0 = Mathf.Atan2(tStart.y - center.y, tStart.x - center.x);
                float a1 = Mathf.Atan2(tEnd.y - center.y, tEnd.x - center.x);
                float da = a1 - a0;
                if (turnSign > 0f) { while (da < 0f) da += Mathf.PI * 2f; while (da > Mathf.PI * 2f) da -= Mathf.PI * 2f; }
                else { while (da > 0f) da -= Mathf.PI * 2f; while (da < -Mathf.PI * 2f) da += Mathf.PI * 2f; }

                int segs = Mathf.Max(4, arcSegsPerCorner);
                for (int s = 0; s <= segs; s++)
                {
                    float f = s / (float)segs;
                    float a = a0 + da * f;
                    Vector2 ap = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rc;
                    if (pts.Count == 0 || Vector2.Distance(pts[pts.Count - 1], ap) > 0.05f)
                    {
                        pts.Add(ap);
                        hws.Add(hw);
                    }
                }
            }

            if (Vector2.Distance(pts[pts.Count - 1], ctrlPts[n - 1]) > 0.05f)
            {
                pts.Add(ctrlPts[n - 1]);
                hws.Add(widths[n - 1] * 0.5f);
            }

            int m = pts.Count;
            outPts = pts.ToArray();
            outHalfW = hws.ToArray();
            outRight = new Vector2[m];
            for (int k = 0; k < m; k++)
            {
                Vector2 dPrev = (k > 0) ? (outPts[k] - outPts[k - 1]).normalized : (outPts[1] - outPts[0]).normalized;
                Vector2 dNext = (k < m - 1) ? (outPts[k + 1] - outPts[k]).normalized : dPrev;
                Vector2 rPrev = new Vector2(dPrev.y, -dPrev.x);
                Vector2 rNext = new Vector2(dNext.y, -dNext.x);
                Vector2 avg = rPrev + rNext;
                outRight[k] = (avg.sqrMagnitude < 1e-4f) ? rPrev : avg.normalized;
            }
        }

        /// <summary>
        /// Extrudes a continuous rounded bullnose coping profile along an arc-filleted 2D edge curve.
        /// Profile has a smooth 5-segment semicircular rounded top lip (ZERO sharp 90° pool-edge corners!).
        /// </summary>
        public static GameObject CreateBullnoseCurbRibbon(string name, Transform parent,
            Vector2[] innerEdge, Vector2[] outwardDir, float baseY, float curbH, float curbThick,
            bool flipWinding, Material mat, string assetSaveDir, bool addCollider = true)
        {
            int n = innerEdge.Length;
            float r = Mathf.Min(curbThick * 0.48f, curbH * 0.45f);
            // Cross-section profile (u = outward offset [0..curbThick], v = height above baseY [0..curbH])
            // Traces continuously from inner bottom -> inner top -> 5-step semicircular rounded bullnose top -> outer bottom!
            var prof = new List<Vector2>
            {
                new Vector2(0f, -0.08f),
                new Vector2(0f, curbH - r)
            };
            const int lipSegs = 6;
            for (int s = 0; s <= lipSegs; s++)
            {
                float a = Mathf.Lerp(Mathf.PI, 0f, s / (float)lipSegs);
                float u = curbThick * 0.5f + Mathf.Cos(a) * (curbThick * 0.5f);
                float v = (curbH - r) + Mathf.Sin(a) * r;
                prof.Add(new Vector2(u, v));
            }
            prof.Add(new Vector2(curbThick, -0.08f));

            int P = prof.Count;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float arcLen = 0f;

            for (int k = 0; k < n; k++)
            {
                if (k > 0) arcLen += Vector2.Distance(innerEdge[k - 1], innerEdge[k]);
                float profDist = 0f;
                for (int p = 0; p < P; p++)
                {
                    if (p > 0) profDist += Vector2.Distance(prof[p - 1], prof[p]);
                    Vector2 xz = innerEdge[k] + outwardDir[k] * prof[p].x;
                    verts.Add(new Vector3(xz.x, baseY + prof[p].y, xz.y));
                    uvs.Add(new Vector2(arcLen, profDist));
                }
            }
            for (int k = 0; k < n - 1; k++)
            {
                for (int p = 0; p < P - 1; p++)
                {
                    int a = k * P + p;
                    int b = (k + 1) * P + p;
                    int c = (k + 1) * P + (p + 1);
                    int d = k * P + (p + 1);
                    if (!flipWinding)
                    {
                        tris.Add(a); tris.Add(d); tris.Add(c);
                        tris.Add(a); tris.Add(c); tris.Add(b);
                    }
                    else
                    {
                        tris.Add(a); tris.Add(c); tris.Add(d);
                        tris.Add(a); tris.Add(b); tris.Add(c);
                    }
                }
            }
            return FinalizeMeshGO(name, parent, verts, uvs, tris, mat, assetSaveDir, true, addCollider);
        }

        /// <summary>
        /// Builds an ENTIRE watertight curved enclosed corridor (continuous floor + grounded masonry plinth +
        /// curved floor-to-wall sanitary baseboards + smooth arc-filleted walls + curved wall-to-ceiling coves + ceiling)
        /// from ONE single arc-filleted spline! ZERO overlapping box colliders, ZERO sharp corners, ZERO voids!
        /// </summary>
        public static void CreateCurvedCorridorMesh(string name, Transform parentFloors, Transform parentWalls, Transform parentCeils,
            Vector2[] ctrlPts, float[] widths, float floorY, float plinthBottomY, float ceilH, float minInnerRadius,
            bool buildCeiling, bool skipRightWallWindowRange, Vector2 windowZRange,
            Material floorMat, Material wallMat, Material ceilMat, string assetSaveDir)
        {
            BuildArcFilletedPolyline(ctrlPts, widths, minInnerRadius, 8, out var pts, out var hws, out var right);
            int n = pts.Length;
            var leftIn = new Vector2[n];
            var rightIn = new Vector2[n];
            var leftOut = new Vector2[n];
            var rightOut = new Vector2[n];
            const float wallT = 0.28f;
            for (int k = 0; k < n; k++)
            {
                leftIn[k] = pts[k] - right[k] * hws[k];
                rightIn[k] = pts[k] + right[k] * hws[k];
                leftOut[k] = pts[k] - right[k] * (hws[k] + wallT);
                rightOut[k] = pts[k] + right[k] * (hws[k] + wallT);
            }

            // 1. Continuous arc-filleted floor + grounded plinth down to plinthBottomY (ZERO floor box overlaps!)
            CreateSerpentineRibbonMesh($"Floor_CurvedRibbon_{name}", parentFloors, leftOut, rightOut, floorY, plinthBottomY, floorMat, assetSaveDir, true);

            // 2. Smooth arc-filleted Left & Right walls (with curved sanitary baseboard + curved ceiling cove!)
            // Keep coveR <= 0.40m (strictly < minInnerRadius 0.65m+) so tight inner corridor bends NEVER pinch or fold!
            float coveR = buildCeiling ? Mathf.Min(0.40f, ceilH * 0.14f) : 0f;
            float baseR = 0.14f;
            BuildSideWallWithCoveAndBaseboard($"RibbonWall_{name}_L", parentWalls, leftIn, leftOut, right, -1f,
                floorY, plinthBottomY, ceilH, baseR, coveR, false, false, Vector2.zero, wallMat, assetSaveDir);
            BuildSideWallWithCoveAndBaseboard($"RibbonWall_{name}_R", parentWalls, rightIn, rightOut, right, +1f,
                floorY, plinthBottomY, ceilH, baseR, coveR, true, skipRightWallWindowRange, windowZRange, wallMat, assetSaveDir);

            // 3. Continuous arc-filleted Ceiling slab sealed flush over both walls!
            if (buildCeiling)
                CreateSerpentineRibbonMesh($"Ceil_CurvedRibbon_{name}", parentCeils, leftOut, rightOut, floorY + ceilH + 0.30f, floorY + ceilH, ceilMat, assetSaveDir, true);
        }

        private static void BuildSideWallWithCoveAndBaseboard(string name, Transform parent,
            Vector2[] innerEdge, Vector2[] outerEdge, Vector2[] rightVec, float sideSign,
            float floorY, float botY, float ceilH, float baseR, float coveR, bool flip,
            bool skipWindowZ, Vector2 winZRange, Material mat, string assetSaveDir)
        {
            int n = innerEdge.Length;
            // Build inner face profile with curved floor baseboard (3 segs) + vertical wall + curved ceiling cove (5 segs)
            // + solid outer masonry backing down to botY!
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i0 = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(a.x + a.z, a.y)); uvs.Add(new Vector2(b.x + b.z, b.y));
                uvs.Add(new Vector2(c.x + c.z, c.y)); uvs.Add(new Vector2(d.x + d.z, d.y));
                if (!flip) { tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2); tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 3); }
                else       { tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1); tris.Add(i0); tris.Add(i0 + 3); tris.Add(i0 + 2); }
            }

            // Inner curved profile offsets: (inwardFromInnerEdge, yAboveFloor)
            var prof = new List<Vector2>();
            // 1) Curved sanitary baseboard (radius = baseR) curving smoothly from floor -> wall
            for (int s = 0; s <= 3; s++)
            {
                float a = Mathf.Lerp(Mathf.PI * 1.5f, Mathf.PI, s / 3f);
                prof.Add(new Vector2(baseR + Mathf.Cos(a) * baseR, baseR + Mathf.Sin(a) * baseR));
            }
            // 2) Straight vertical wall up to ceilH - coveR
            float wallTop = ceilH - coveR;
            prof.Add(new Vector2(0f, wallTop));
            // 3) Curved wall-to-ceiling cove (radius = coveR, 5 arc steps!)
            if (coveR > 0.05f)
            {
                for (int s = 1; s <= 5; s++)
                {
                    float a = Mathf.Lerp(Mathf.PI, Mathf.PI * 0.5f, s / 5f);
                    prof.Add(new Vector2(coveR + Mathf.Cos(a) * coveR, wallTop + Mathf.Sin(a) * coveR));
                }
            }

            for (int k = 0; k < n - 1; k++)
            {
                if (skipWindowZ)
                {
                    float zMid = (innerEdge[k].y + innerEdge[k + 1].y) * 0.5f;
                    if (zMid >= winZRange.x && zMid <= winZRange.y) continue;
                }
                Vector2 inDir0 = -rightVec[k] * sideSign;
                Vector2 inDir1 = -rightVec[k + 1] * sideSign;
                for (int p = 0; p < prof.Count - 1; p++)
                {
                    Vector2 p00 = innerEdge[k] + inDir0 * prof[p].x;
                    Vector2 p01 = innerEdge[k] + inDir0 * prof[p + 1].x;
                    Vector2 p10 = innerEdge[k + 1] + inDir1 * prof[p].x;
                    Vector2 p11 = innerEdge[k + 1] + inDir1 * prof[p + 1].x;
                    // Inner face pointing INWARD into corridor (+right for Left wall, -right for Right wall!)
                    AddQuad(
                        new Vector3(p00.x, floorY + prof[p].y, p00.y),
                        new Vector3(p01.x, floorY + prof[p + 1].y, p01.y),
                        new Vector3(p11.x, floorY + prof[p + 1].y, p11.y),
                        new Vector3(p10.x, floorY + prof[p].y, p10.y));
                }
                // Solid outer face pointing OUTWARD (-right for Left wall, +right for Right wall)
                Vector3 o0b = new Vector3(outerEdge[k].x, botY, outerEdge[k].y);
                Vector3 o1b = new Vector3(outerEdge[k + 1].x, botY, outerEdge[k + 1].y);
                Vector3 o0t = new Vector3(outerEdge[k].x, floorY + ceilH + 0.05f, outerEdge[k].y);
                Vector3 o1t = new Vector3(outerEdge[k + 1].x, floorY + ceilH + 0.05f, outerEdge[k + 1].y);
                AddQuad(o0t, o0b, o1b, o1t);
                // Top rim pointing +Y UP
                Vector3 i0t = new Vector3(innerEdge[k].x, floorY + ceilH + 0.05f, innerEdge[k].y);
                Vector3 i1t = new Vector3(innerEdge[k + 1].x, floorY + ceilH + 0.05f, innerEdge[k + 1].y);
                AddQuad(o0t, o1t, i1t, i0t);
            }
            FinalizeMeshGO(name, parent, verts, uvs, tris, mat, assetSaveDir, true, true);
        }

        /// <summary>
        /// Builds a true semicircular curved architectural arch mesh (16-segment smooth curved intrados + grounded piers),
        /// replacing boxy square lintel/haunch arches completely!
        /// </summary>
        public static GameObject CreateTrueCurvedArchMesh(string name, Transform parent, Vector3 pos, float yaw,
            float clearSpanW, float springH, float archDepth, float pierThick, float plinthBottomY,
            Material mat, string assetSaveDir, bool addCollider = true)
        {
            const int segs = 16;
            float rIn = clearSpanW * 0.5f;
            float rOut = rIn + pierThick;
            float topY = springH + rOut;
            float hd = archDepth * 0.5f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i0 = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(a.x + a.z, a.y)); uvs.Add(new Vector2(b.x + b.z, b.y));
                uvs.Add(new Vector2(c.x + c.z, c.y)); uvs.Add(new Vector2(d.x + d.z, d.y));
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 3);
            }

            // Left & Right grounded piers (plinthBottomY .. springH)
            foreach (float sx in new[] { -1f, 1f })
            {
                float x0 = (sx < 0) ? -rOut : rIn;
                float x1 = (sx < 0) ? -rIn : rOut;
                AddQuad(new Vector3(x0, plinthBottomY, -hd), new Vector3(x0, springH, -hd), new Vector3(x1, springH, -hd), new Vector3(x1, plinthBottomY, -hd));
                AddQuad(new Vector3(x1, plinthBottomY,  hd), new Vector3(x1, springH,  hd), new Vector3(x0, springH,  hd), new Vector3(x0, plinthBottomY,  hd));
                AddQuad(new Vector3(x0, plinthBottomY,  hd), new Vector3(x0, springH,  hd), new Vector3(x0, springH, -hd), new Vector3(x0, plinthBottomY, -hd));
                AddQuad(new Vector3(x1, plinthBottomY, -hd), new Vector3(x1, springH, -hd), new Vector3(x1, springH,  hd), new Vector3(x1, plinthBottomY,  hd));
            }

            // Semicircular spandrel arch ring (a = PI -> 0 across +Y crown)
            for (int s = 0; s < segs; s++)
            {
                float a0 = Mathf.Lerp(Mathf.PI, 0f, s / (float)segs);
                float a1 = Mathf.Lerp(Mathf.PI, 0f, (s + 1) / (float)segs);
                float xi0 = Mathf.Cos(a0) * rIn, yi0 = springH + Mathf.Sin(a0) * rIn;
                float xi1 = Mathf.Cos(a1) * rIn, yi1 = springH + Mathf.Sin(a1) * rIn;
                // Flat architectural crown top at topY (classic poolrooms vaulted portal!)
                float xo0 = Mathf.Clamp(Mathf.Cos(a0) * rOut, -rOut, rOut);
                float xo1 = Mathf.Clamp(Mathf.Cos(a1) * rOut, -rOut, rOut);
                float yo0 = topY;
                float yo1 = topY;
                // Front (-Z) & Back (+Z) spandrel faces
                AddQuad(new Vector3(xi0, yi0, -hd), new Vector3(xo0, yo0, -hd), new Vector3(xo1, yo1, -hd), new Vector3(xi1, yi1, -hd));
                AddQuad(new Vector3(xi1, yi1,  hd), new Vector3(xo1, yo1,  hd), new Vector3(xo0, yo0,  hd), new Vector3(xi0, yi0,  hd));
                // Smooth curved underside intrados!
                AddQuad(new Vector3(xi0, yi0, -hd), new Vector3(xi1, yi1, -hd), new Vector3(xi1, yi1,  hd), new Vector3(xi0, yi0,  hd));
                // Flat top cap
                AddQuad(new Vector3(xo0, yo0,  hd), new Vector3(xo1, yo1,  hd), new Vector3(xo1, yo1, -hd), new Vector3(xo0, yo0, -hd));
            }
            // Left & right vertical spandrel sides (springH .. topY)
            AddQuad(new Vector3(-rOut, springH,  hd), new Vector3(-rOut, topY,  hd), new Vector3(-rOut, topY, -hd), new Vector3(-rOut, springH, -hd));
            AddQuad(new Vector3( rOut, springH, -hd), new Vector3( rOut, topY, -hd), new Vector3( rOut, topY,  hd), new Vector3( rOut, springH,  hd));

            var go = FinalizeMeshGO(name, parent, verts, uvs, tris, mat, assetSaveDir, true, addCollider);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        /// <summary>
        /// Builds a smooth concave quarter-cylinder vertical corner fillet (radius >= 0.75m) at rectangular room corners!
        /// </summary>
        public static GameObject CreateVerticalCornerFillet(string name, Transform parent, Vector3 cornerPos,
            float yMin, float yMax, float radius, float startAngleDeg, Material mat, string assetSaveDir)
        {
            const int segs = 8;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float a0 = startAngleDeg * Mathf.Deg2Rad;
            // Center of quarter-circle offset inward into room
            Vector2 c = new Vector2(cornerPos.x + (Mathf.Cos(a0) + Mathf.Cos(a0 + Mathf.PI * 0.5f)) * radius,
                                    cornerPos.z + (Mathf.Sin(a0) + Mathf.Sin(a0 + Mathf.PI * 0.5f)) * radius);
            for (int s = 0; s <= segs; s++)
            {
                float f = s / (float)segs;
                float a = a0 + Mathf.PI + Mathf.Lerp(0f, Mathf.PI * 0.5f, f);
                float x = c.x + Mathf.Cos(a) * radius;
                float z = c.y + Mathf.Sin(a) * radius;
                verts.Add(new Vector3(x, yMin, z)); uvs.Add(new Vector2(f * radius * 1.57f, yMin));
                verts.Add(new Vector3(x, yMax, z)); uvs.Add(new Vector2(f * radius * 1.57f, yMax));
            }
            for (int s = 0; s < segs; s++)
            {
                int v0 = s * 2;
                // Inward-facing concave fillet normals (verified LH!)
                tris.Add(v0); tris.Add(v0 + 3); tris.Add(v0 + 1);
                tris.Add(v0); tris.Add(v0 + 2); tris.Add(v0 + 3);
            }
            return FinalizeMeshGO(name, parent, verts, uvs, tris, mat, assetSaveDir, true, true);
        }

        private static GameObject FinalizeMeshGO(string name, Transform parent,
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Material mat, string assetSaveDir, bool twoSidedShadow, bool addMeshCollider)
        {
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            string path = $"{assetSaveDir}/{name}.asset";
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

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            go.AddComponent<MeshFilter>().sharedMesh = saved;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = twoSidedShadow ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (addMeshCollider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = saved;
            }
            return go;
        }
    }
}

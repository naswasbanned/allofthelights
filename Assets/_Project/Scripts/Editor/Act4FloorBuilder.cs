using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Bespoke floor builders for Act 4 ("The Reveal", Floors 14–19 — user-picked options from Google Sheet):
    /// - Floor 14 (Option A): THE GREAT REVEAL — massive overgrown roofless concrete atrium open to the sky (6 sw, light fog).
    /// - Floor 15 (Option C): Shattered Observatory — towering glass dome ring, moss, endless dark towers (7 sw).
    /// - Floor 16 (Option B): Vertigo Scaffolding — winding construction scaffolds outside the skyscraper (9 sw).
    /// - Floor 17 (Option A): The Turbine Hall — gigantic abandoned power-plant hall, huge overhead floodlights (10 sw).
    /// - Floor 18 (Option A): The Outer Lobby — giant sunlit false ground-floor exit that recedes every switch (8 sw).
    /// - Floor 19 (Option B): False Ground-Floor Ding — rooftop machine crown + 'G' freefall climax (8 sw).
    /// Strictly obeys AGENTS.md Patches #1–#5 (Zero light leaks, unscaled light parents, TwoSided structure, ArtPalette only).
    /// </summary>
    public static partial class GreyboxCoreLoopBuilder
    {
        // Act 4 Materials (Overgrown Megastructure & Open Sky)
        private static Material _matAct4Floor;
        private static Material _matAct4Concrete;
        private static Material _matAct4ConcreteDark;
        private static Material _matAct4Moss;
        private static Material _matAct4MossDark;
        private static Material _matAct4Steel;
        private static Material _matAct4Rust;
        private static Material _matAct4Dark;
        private static Material _matAct4SkylineNear;
        private static Material _matAct4SkylineFar;
        private static Material _matAct4Sky;
        private static Material _matAct4SkyDusk;
        private static Material _matAct4Sun;
        private static Material _matAct4Sunbeam;
        private static Material _matAct4DomeGlass;
        private static Material _matAct4ExitGlow;

        private static void UseAct4Theme(float wallHeight = 7f)
        {
            _activeWallMat = _matAct4Concrete;
            _activeDoorMat = _matAct4Steel;
            _activeAccentMat = _matAct4Moss;
            _activeWallH = wallHeight;
        }

        private static Material CreateOrUpdateUnlitMat(string path, Shader shader, Color color)
        {
            var mat = CreateOrUpdateCustomMat(path, shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_ZWrite", 1f);
            UnityEditor.EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateAct4Materials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (urpUnlit == null) urpUnlit = urpLit;

            _matAct4Floor = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Floor.mat", urpLit, ArtPalette.Act4ConcreteSunlit, 0.06f, 0f,
                baseMap: _tex.PbrAct2Floor.Albedo, normalMap: _tex.PbrAct2Floor.Normal, bumpScale: 0.40f, tiling: new Vector2(10f, 8f), matteDiffuse: true);

            _matAct4Concrete = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Concrete.mat", urpLit, ArtPalette.Act4ConcreteSunlit, 0.05f, 0f,
                baseMap: _tex.PbrAct2Wall.Albedo, normalMap: _tex.PbrAct2Wall.Normal, bumpScale: 0.48f, tiling: new Vector2(3.0f, 1.5f), matteDiffuse: true);

            _matAct4ConcreteDark = CreateOrUpdateMat($"{MatDir}/Mat_Act4_ConcreteDark.mat", urpLit, ArtPalette.Act4ConcreteShade, 0.06f, 0f,
                baseMap: _tex.PbrAct2Floor.Albedo, normalMap: _tex.PbrAct2Floor.Normal, bumpScale: 0.55f, tiling: new Vector2(2.5f, 2.0f), matteDiffuse: true);

            _matAct4Moss = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Moss.mat", urpLit, ArtPalette.Act4MossOvergrowth, 0.04f, 0f,
                baseMap: _tex.PbrAct2Wall.Albedo, normalMap: _tex.PbrAct2Wall.Normal, bumpScale: 0.70f, tiling: new Vector2(5f, 5f), matteDiffuse: true);

            _matAct4MossDark = CreateOrUpdateMat($"{MatDir}/Mat_Act4_MossDark.mat", urpLit, ArtPalette.Act4MossDeep, 0.04f, 0f,
                baseMap: _tex.PbrAct2Wall.Albedo, normalMap: _tex.PbrAct2Wall.Normal, bumpScale: 0.72f, tiling: new Vector2(5f, 5f), matteDiffuse: true);

            _matAct4Steel = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Steel.mat", urpLit, ArtPalette.MetalBrushed, 0.30f, 0.55f,
                baseMap: _tex.PbrAct1Steel.Albedo, normalMap: _tex.PbrAct1Steel.Normal, bumpScale: 0.30f, tiling: new Vector2(1.5f, 1.5f));

            _matAct4Rust = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Rust.mat", urpLit, ArtPalette.RustUncannyTint, 0.08f, 0.20f,
                baseMap: _tex.PbrAct2Rust.Albedo, normalMap: _tex.PbrAct2Rust.Normal, bumpScale: 0.62f, tiling: new Vector2(2.5f, 1.0f), matteDiffuse: true);

            _matAct4Dark = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Dark.mat", urpLit, new Color(0.035f, 0.045f, 0.055f, 1f), 0.04f, 0f, matteDiffuse: true);

            _matAct4SkylineNear = CreateOrUpdateUnlitMat($"{MatDir}/Mat_Act4_SkylineNear.mat", urpUnlit, ArtPalette.Act4SkylineNear);
            _matAct4SkylineFar = CreateOrUpdateUnlitMat($"{MatDir}/Mat_Act4_SkylineFar.mat", urpUnlit, ArtPalette.Act4SkylineFar);
            _matAct4Sky = CreateOrUpdateUnlitMat($"{MatDir}/Mat_Act4_Sky.mat", urpUnlit, ArtPalette.Act4SkyPale);
            _matAct4SkyDusk = CreateOrUpdateUnlitMat($"{MatDir}/Mat_Act4_SkyDusk.mat", urpUnlit, ArtPalette.Act4SkyDusk);
            _matAct4Sun = CreateOrUpdateUnlitMat($"{MatDir}/Mat_Act4_Sun.mat", urpUnlit, ArtPalette.Hex("#FFF6DC"));

            _matAct4DomeGlass = CreateOrUpdateMat($"{MatDir}/Mat_Act4_DomeGlass.mat", urpLit, ArtPalette.Hex("#B8D8E6", 0.16f), 0.70f, 0.05f,
                transparent: true, enableEmission: false, matteDiffuse: true);
            _matAct4DomeGlass.SetFloat("_Cull", 0f);
            _matAct4DomeGlass.DisableKeyword("_EMISSION");
            _matAct4DomeGlass.SetColor("_EmissionColor", Color.black);
            UnityEditor.EditorUtility.SetDirty(_matAct4DomeGlass);

            _matAct4Sunbeam = CreateOrUpdateMat($"{MatDir}/Mat_Act4_Sunbeam.mat", urpLit, ArtPalette.Hex("#FFE8B5", 0.05f), 0.0f, 0f,
                transparent: true, enableEmission: true, matteDiffuse: true);
            _matAct4Sunbeam.SetColor("_EmissionColor", ArtPalette.Act4SunbeamWarm * 0.16f);
            _matAct4Sunbeam.SetFloat("_Cull", 0f);
            UnityEditor.EditorUtility.SetDirty(_matAct4Sunbeam);

            _matAct4ExitGlow = CreateOrUpdateMat($"{MatDir}/Mat_Act4_ExitGlow.mat", urpLit, ArtPalette.Act4ExitGlow, 0.10f, 0f,
                enableEmission: true, matteDiffuse: true);
            _matAct4ExitGlow.SetColor("_EmissionColor", ArtPalette.Act4ExitGlow * 0.95f);
            UnityEditor.EditorUtility.SetDirty(_matAct4ExitGlow);
        }

        // =========================================================================
        // ACT 4 SHARED BUILD CONTEXT & GEOMETRY HELPERS
        // =========================================================================
        private sealed class FloorBuildCtx
        {
            public GameObject root;
            public Transform env, doors, zones, switches, vents, signs, props;
            public Transform spawn;
            public readonly List<DoorController> allDoors = new List<DoorController>();
            public readonly List<LightSwitch> allSwitches = new List<LightSwitch>();
            public readonly List<FogVent> allVents = new List<FogVent>();
            public readonly List<ExitSignController> allExitSigns = new List<ExitSignController>();
            public readonly List<Light> allMoonLights = new List<Light>();

            public GameObject Finish(string prefabPath)
            {
                var fir = root.AddComponent<FloorInstanceRoot>();
                fir.SetReferences(allSwitches, allDoors, allVents, allExitSigns, allMoonLights, spawn);
                return SaveAndDestroyPrefab(root, prefabPath);
            }
        }

        private static FloorBuildCtx CreateFloorCtx(string rootName)
        {
            var ctx = new FloorBuildCtx { root = new GameObject(rootName) };
            Transform Make(string n)
            {
                var g = new GameObject(n);
                g.transform.SetParent(ctx.root.transform, false);
                return g.transform;
            }
            ctx.env = Make("Environment");
            ctx.doors = Make("Doors");
            ctx.zones = Make("LightZones");
            ctx.switches = Make("LightSwitches");
            ctx.vents = Make("FogVents");
            ctx.signs = Make("ExitSigns");
            ctx.props = Make("Props");
            return ctx;
        }

        private static void AddAct4SkyAndCity(Transform env, bool dusk, bool withSunDisc)
        {
            // Giant inward-facing sky vault (materials have _Cull = Off) — always inside the 80m camera far clip!
            CreateBox("Deco_SkyVault", env, new Vector3(0f, 18f, 1f), new Vector3(68f, 56f, 62f),
                dusk ? _matAct4SkyDusk : _matAct4Sky, collider: false, castShadows: false);

            if (withSunDisc)
            {
                var sun = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sun.name = "Deco_SunDisc";
                sun.transform.SetParent(env, false);
                Vector3 sunPos = new Vector3(18f, 34f, 22f);
                sun.transform.position = sunPos;
                sun.transform.rotation = Quaternion.LookRotation(-sunPos.normalized);
                sun.transform.localScale = new Vector3(7.5f, 7.5f, 1f);
                sun.GetComponent<Renderer>().sharedMaterial = _matAct4Sun;
                sun.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Object.DestroyImmediate(sun.GetComponent<Collider>());
            }

            // Endless darkened spectral towers surrounding the megastructure (decorative silhouettes only).
            float[] tx = { 21f, 23f, 21f, 24f, 21f, 23f, 21f,  -24f, -14f, -3f, 8f, 17f,  -23f, -13f, -2f, 9f, 18f,  -22f, -23f };
            float[] tz = { -23f, -14f, -4f, 5f, 14f, 22f, 28f,  22f, 25f, 22f, 25f, 23f,  -20f, -22f, -19f, -22f, -21f,  6f, -8f };
            float[] tw = { 7f, 8.5f, 6.5f, 9f, 7f, 8.5f, 6.5f,  7.5f, 8.5f, 6.5f, 9f, 6.5f,  7.5f, 8.5f, 6.5f, 8.5f, 6.5f,  8f, 8.5f };
            float[] th = { 13f, 21f, 16f, 24f, 17f, 22f, 12f,  17f, 23f, 13f, 21f, 15f,  16f, 21f, 12f, 19f, 14f,  20f, 15f };
            for (int i = 0; i < tx.Length; i++)
            {
                Material m = (i % 2 == 0) ? _matAct4SkylineNear : _matAct4SkylineFar;
                CreateBox($"Deco_Skyline_{i:00}", env, new Vector3(tx[i], th[i] * 0.5f, tz[i]),
                    new Vector3(tw[i], th[i], tw[i] * 1.15f), m, collider: false, castShadows: false);
            }
        }

        private static void BuildAct4Sunbeam(Transform parent, string name, Vector3 top, Vector3 bottom, float width)
        {
            Vector3 dir = bottom - top;
            float len = dir.magnitude;
            if (len < 0.1f) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = (top + bottom) * 0.5f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.down, dir.normalized);
            go.transform.localScale = new Vector3(width, len, 1f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = _matAct4Sunbeam;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        private static void BuildAct4Beam(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material mat, bool collider = false, bool castShadows = true)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.05f) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = (a + b) * 0.5f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            go.transform.localScale = new Vector3(thickness, len, thickness);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        private static void BuildAct4Cylinder(string name, Transform parent, Vector3 pos, float radius, float height, Quaternion rot, Material mat, bool collider = true, bool castShadows = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        private static void BuildAct4MossPatch(Transform parent, string name, Vector3 center, float sx, float sz, Material mat = null)
        {
            CreateBox(name, parent, new Vector3(center.x, 0.008f, center.z), new Vector3(sx, 0.012f, sz),
                mat != null ? mat : _matAct4Moss, collider: false, castShadows: false);
        }

        private static void BuildAct4MegaColumn(Transform parent, string name, Vector3 basePos, float height, float width = 1.8f, bool mossy = true)
        {
            CreateBox(name, parent, basePos + new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, width), _matAct4Concrete);
            CreateBox(name + "_Plinth", parent, basePos + new Vector3(0f, 0.22f, 0f), new Vector3(width + 0.36f, 0.44f, width + 0.36f), _matAct4ConcreteDark);
            if (!mossy) return;

            CreateBox(name + "_MossCollar", parent, basePos + new Vector3(0f, 2.0f, 0f), new Vector3(width + 0.05f, 0.34f, width + 0.05f), _matAct4Moss, collider: false, castShadows: false);
            CreateBox(name + "_MossCap", parent, basePos + new Vector3(0f, height - 0.55f, 0f), new Vector3(width + 0.07f, 0.9f, width + 0.07f), _matAct4MossDark, collider: false, castShadows: false);
            float half = width * 0.5f + 0.01f;
            float[] vineLens = { 2.6f, 3.4f, 1.9f };
            for (int i = 0; i < vineLens.Length; i++)
            {
                float vx = basePos.x + ((i % 2 == 0) ? -half : half) + ((i == 2) ? 0.4f : 0f);
                CreateBox($"{name}_Vine_{i}", parent, new Vector3(vx, height - 0.6f - vineLens[i] * 0.5f, basePos.z - half),
                    new Vector3(0.12f, vineLens[i], 0.05f), _matAct4MossDark, collider: false, castShadows: false);
            }
        }

        private static void BuildAct4Parapet(Transform env, string structuralName, float start, float end, float fixedCoord, bool alongX, float height, Material mat)
        {
            float len = Mathf.Abs(end - start);
            if (len < 0.2f) return;
            float mid = (start + end) * 0.5f;
            Vector3 pos = alongX ? new Vector3(mid, height * 0.5f, fixedCoord) : new Vector3(fixedCoord, height * 0.5f, mid);
            Vector3 scale = alongX ? new Vector3(len, height, WallT) : new Vector3(WallT, height, len);
            CreateBox(structuralName, env, pos, scale, mat);

            // Non-structural steel handrail cap (must NOT start with Wall_/Header_ — auditor treats those as structural!)
            string railName = "Rail_" + structuralName.Replace("Wall_", "");
            Vector3 railPos = new Vector3(pos.x, height + 0.06f, pos.z);
            Vector3 railScale = alongX ? new Vector3(len + 0.04f, 0.10f, WallT + 0.10f) : new Vector3(WallT + 0.10f, 0.10f, len + 0.04f);
            CreateBox(railName, env, railPos, railScale, _matAct4Steel, collider: false, castShadows: false);
        }

        private static GameObject BuildAct4Ramp(Transform parent, string name, Vector3 start, Vector3 end, float width, Material mat)
        {
            Vector3 delta = end - start;
            Vector3 horiz = new Vector3(delta.x, 0f, delta.z);
            float run = Mathf.Max(0.01f, horiz.magnitude);
            float rise = delta.y;
            float len = delta.magnitude;
            float yaw = Mathf.Atan2(horiz.x, horiz.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(rise, run) * Mathf.Rad2Deg;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = (start + end) * 0.5f + Vector3.down * 0.08f;
            go.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            go.transform.localScale = new Vector3(width, 0.16f, len + 0.12f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.TwoSided;

            // Low side kick-plates (decorative, no collider)
            Vector3 side = Vector3.Cross(Vector3.up, horiz.normalized) * (width * 0.5f - 0.06f);
            BuildAct4Beam(name + "_KickL", parent, start + side, end + side, 0.78f, _matAct4Steel, collider: false, castShadows: false);
            BuildAct4Beam(name + "_KickR", parent, start - side, end - side, 0.78f, _matAct4Steel, collider: false, castShadows: false);
            return go;
        }

        private static void BuildAct4ScaffoldDeck(Transform parent, string name, Vector3 centerTop, float sx, float sz, float deckMatKind = 0)
        {
            Material deckMat = deckMatKind == 0 ? _matAct4Steel : _matAct4ConcreteDark;
            float y = centerTop.y;
            CreateBox(name + "_Deck", parent, new Vector3(centerTop.x, y - 0.08f, centerTop.z), new Vector3(sx, 0.16f, sz), deckMat);

            float legH = Mathf.Max(0.2f, y - 0.16f);
            float lx = sx * 0.5f - 0.28f;
            float lz = sz * 0.5f - 0.28f;
            Vector3[] cornerSigns = { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1) };
            for (int i = 0; i < cornerSigns.Length; i++)
            {
                Vector3 c = new Vector3(centerTop.x + cornerSigns[i].x * lx, legH * 0.5f, centerTop.z + cornerSigns[i].z * lz);
                CreateBox($"{name}_Leg_{i}", parent, c, new Vector3(0.14f, legH, 0.14f), _matAct4Steel, collider: false, castShadows: true);
                CreateBox($"{name}_Post_{i}", parent, new Vector3(c.x, y + 0.52f, c.z), new Vector3(0.10f, 1.04f, 0.10f), _matAct4Steel, collider: false, castShadows: false);
            }

            // Cross-braces on two opposite faces for construction-scaffold readability
            Vector3 pA = new Vector3(centerTop.x - lx, 0.25f, centerTop.z - lz);
            Vector3 pB = new Vector3(centerTop.x + lx, legH - 0.15f, centerTop.z - lz);
            BuildAct4Beam(name + "_BraceA", parent, pA, pB, 0.07f, _matAct4Steel, collider: false, castShadows: false);
            Vector3 pC = new Vector3(centerTop.x + lx, 0.25f, centerTop.z + lz);
            Vector3 pD = new Vector3(centerTop.x - lx, legH - 0.15f, centerTop.z + lz);
            BuildAct4Beam(name + "_BraceB", parent, pC, pD, 0.07f, _matAct4Steel, collider: false, castShadows: false);
        }

        private static void BuildAct4SwitchPost(Transform parent, string name, Vector3 basePos, float height = 2.0f)
        {
            CreateBox(name, parent, basePos + new Vector3(0f, height * 0.5f, 0f), new Vector3(0.24f, height, 0.56f), _matAct4Steel);
        }

        // =========================================================================
        // PREFAB 15: FLOOR 14 (Act 4 Opener, Option A) — THE GREAT REVEAL (6 sw)
        // Roofless overgrown concrete atrium open to the sky, Portal-2-style sunbeams.
        // =========================================================================
        private static GameObject BuildAndSaveFloor14Prefab()
        {
            UseAct4Theme(8.0f);
            var ctx = CreateFloorCtx("Floor_14_Layout");
            var env = ctx.env;

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matAct4Floor);
            // NO CeilingSlab — open sky!

            BuildWestElevatorAnchorWall(env, -10f, 12f, 8.0f, false);
            CreateWallSegment("Wall_East", env, -10f, 12f, 14f, false);
            CreateWallSegment("Wall_South", env, -14.125f, 14.125f, -10f, true);
            CreateWallSegment("Wall_North", env, -14.125f, 14.125f, 12f, true);

            AddAct4SkyAndCity(env, dusk: false, withSunDisc: true);

            // Overgrown megastructure columns surrounding a central mossy sunken court
            BuildAct4MegaColumn(env, "MegaColumn_SW", new Vector3(-4.8f, 0f, -3.2f), 8.0f, 2.0f);
            BuildAct4MegaColumn(env, "MegaColumn_NW", new Vector3(-4.8f, 0f, 4.4f), 8.0f, 2.0f);
            BuildAct4MegaColumn(env, "MegaColumn_SE", new Vector3(4.6f, 0f, -3.2f), 8.0f, 2.0f);
            BuildAct4MegaColumn(env, "MegaColumn_NE", new Vector3(4.6f, 0f, 4.4f), 8.0f, 2.0f);

            // Central raised planter (stone curb + lush moss bed)
            CreateBox("Court_PlanterCurb", env, new Vector3(0f, 0.25f, 0.6f), new Vector3(3.4f, 0.5f, 3.4f), _matAct4ConcreteDark);
            CreateBox("Court_PlanterMoss", env, new Vector3(0f, 0.508f, 0.6f), new Vector3(3.3f, 0.02f, 3.3f), _matAct4Moss, collider: false, castShadows: false);
            BuildAct4MegaColumn(env, "Court_DeadTree", new Vector3(0f, 0.5f, 0.6f), 4.6f, 0.55f, mossy: true);

            // Collapsed roof beams bridging the columns overhead (decorative, no colliders → fog ceiling untouched)
            CreateBox("Deco_BrokenBeam_W", env, new Vector3(-4.8f, 7.35f, 0.6f), new Vector3(0.5f, 0.42f, 7.8f), _matAct4ConcreteDark, collider: false, castShadows: true);
            CreateBox("Deco_BrokenBeam_E", env, new Vector3(4.6f, 7.35f, 0.6f), new Vector3(0.5f, 0.42f, 7.8f), _matAct4ConcreteDark, collider: false, castShadows: true);
            CreateBox("Deco_BrokenBeam_S", env, new Vector3(-0.1f, 7.35f, -3.2f), new Vector3(9.6f, 0.42f, 0.5f), _matAct4ConcreteDark, collider: false, castShadows: true);
            CreateBox("Deco_BrokenBeam_N", env, new Vector3(-0.1f, 7.35f, 4.4f), new Vector3(9.6f, 0.42f, 0.5f), _matAct4ConcreteDark, collider: false, castShadows: true);

            // Overgrowth moss & fallen rubble around the atrium
            BuildAct4MossPatch(ctx.props, "MossPatch_SW", new Vector3(-9.2f, 0f, -6.4f), 4.2f, 3.0f);
            BuildAct4MossPatch(ctx.props, "MossPatch_NE", new Vector3(8.6f, 0f, 7.6f), 5.0f, 3.4f, _matAct4MossDark);
            BuildAct4MossPatch(ctx.props, "MossPatch_East", new Vector3(11.0f, 0f, -0.5f), 2.8f, 5.4f);
            BuildAct4MossPatch(ctx.props, "MossPatch_North", new Vector3(-2.0f, 0f, 9.4f), 5.2f, 2.2f, _matAct4MossDark);
            CreateBox("Deco_MossWall_East", env, new Vector3(13.84f, 2.4f, 1.5f), new Vector3(0.06f, 3.6f, 5.0f), _matAct4Moss, collider: false, castShadows: false);
            CreateBox("Deco_MossWall_North", env, new Vector3(-3.0f, 1.9f, 11.84f), new Vector3(5.5f, 2.8f, 0.06f), _matAct4MossDark, collider: false, castShadows: false);
            CreateBox("Rubble_01", ctx.props, new Vector3(11.8f, 0.28f, -8.2f), new Vector3(1.5f, 0.56f, 1.1f), _matAct4ConcreteDark);
            CreateBox("Rubble_02", ctx.props, new Vector3(-11.6f, 0.22f, 9.6f), new Vector3(1.9f, 0.44f, 1.3f), _matAct4Concrete);
            CreateBox("Rubble_03", ctx.props, new Vector3(5.6f, 0.3f, -8.6f), new Vector3(1.2f, 0.6f, 1.6f), _matAct4ConcreteDark);

            // Dramatic diagonal sunbeams pouring into the roofless court
            BuildAct4Sunbeam(env, "Sunbeam_01", new Vector3(12.5f, 17f, 9f), new Vector3(1.2f, 0.1f, 0.6f), 2.4f);
            BuildAct4Sunbeam(env, "Sunbeam_02", new Vector3(15f, 17f, -1f), new Vector3(4.4f, 0.1f, -2.4f), 1.8f);
            BuildAct4Sunbeam(env, "Sunbeam_03", new Vector3(8f, 17f, 13f), new Vector3(-1.6f, 0.1f, 3.4f), 1.5f);

            // South-West stairwell entry portal (the player arrives on foot from Floor 13!)
            var entry = new GameObject("EntryPortal");
            entry.transform.SetParent(ctx.props, false);
            entry.transform.localPosition = new Vector3(-9.5f, 0f, -9.86f);
            CreateBox("EntryPortal_Dark", entry.transform, new Vector3(0f, 1.25f, -0.04f), new Vector3(1.55f, 2.5f, 0.08f), _matAct4Dark, collider: false, castShadows: false);
            CreateBox("EntryPortal_JambL", entry.transform, new Vector3(-0.84f, 1.25f, 0.04f), new Vector3(0.16f, 2.5f, 0.24f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("EntryPortal_JambR", entry.transform, new Vector3(0.84f, 1.25f, 0.04f), new Vector3(0.16f, 2.5f, 0.24f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("EntryPortal_Lintel", entry.transform, new Vector3(0f, 2.58f, 0.04f), new Vector3(1.84f, 0.18f, 0.26f), _matAct4Steel, collider: false, castShadows: true);

            var spawnGo = new GameObject("SpawnPoint_Floor14").transform;
            spawnGo.SetParent(ctx.root.transform, false);
            spawnGo.localPosition = new Vector3(-9.5f, 0.05f, -8.3f);
            spawnGo.localRotation = Quaternion.Euler(0f, 32f, 0f);
            ctx.spawn = spawnGo;

            // 6 Zoned Lights + Switches (light fog Act 4 opener)
            Color day = ArtPalette.Act4LightDaylight;
            ctx.allSwitches.Add(BuildZoneAndSwitch("Atrium West", ctx.zones, ctx.switches,
                new[] { new Vector3(-10.5f, 6.6f, -4.8f), new Vector3(-10.5f, 6.6f, 4.0f) },
                new Vector3(-13.82f, 1.45f, 6.5f), Quaternion.Euler(0f, 90f, 0f), day, 42f, false, 15.5f, hangWireToY: 13f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Atrium South", ctx.zones, ctx.switches,
                new[] { new Vector3(-6.2f, 6.6f, -7.2f), new Vector3(0.4f, 6.6f, -7.2f) },
                new Vector3(-6.0f, 1.45f, -9.82f), Quaternion.identity, day, 42f, false, 15.5f, hangWireToY: 13f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Atrium North", ctx.zones, ctx.switches,
                new[] { new Vector3(-6.2f, 6.6f, 9.0f), new Vector3(0.4f, 6.6f, 9.0f) },
                new Vector3(-6.0f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), day, 42f, false, 15.5f, hangWireToY: 13f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Atrium East", ctx.zones, ctx.switches,
                new[] { new Vector3(10.6f, 6.6f, -5.0f), new Vector3(10.6f, 6.6f, 3.0f) },
                new Vector3(13.82f, 1.45f, 5.0f), Quaternion.Euler(0f, -90f, 0f), day, 42f, false, 15.5f, hangWireToY: 13f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Cloister Court", ctx.zones, ctx.switches,
                new[] { new Vector3(-1.6f, 6.6f, 3.6f), new Vector3(2.2f, 6.6f, -2.4f) },
                new Vector3(-4.8f, 1.45f, -2.18f), Quaternion.identity, ArtPalette.Act4LightColdSky, 38f, false, 15f, hangWireToY: 13f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Cloister East", ctx.zones, ctx.switches,
                new[] { new Vector3(5.6f, 6.6f, 5.6f), new Vector3(5.6f, 6.6f, -1.2f) },
                new Vector3(3.58f, 1.45f, 4.4f), Quaternion.Euler(0f, -90f, 0f), ArtPalette.Act4LightColdSky, 38f, false, 15f, hangWireToY: 13f));

            ctx.allVents.Add(BuildFogVent("FogVent_F14_East", ctx.vents, new Vector3(13.84f, 2.25f, -2.0f), Quaternion.Euler(0f, -90f, 0f), wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F14_North", ctx.vents, new Vector3(4.0f, 2.25f, 11.84f), Quaternion.Euler(0f, 180f, 0f), wideWarningSignage: true));

            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F14_Elevator", ctx.signs, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F14_South", ctx.signs, new Vector3(-2.0f, 2.80f, -9.82f), Quaternion.identity));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F14_North", ctx.signs, new Vector3(2.0f, 2.80f, 11.82f), Quaternion.Euler(0f, 180f, 0f)));

            // Soft warm daylight shafts (shadowed Spot lights, unscaled parents)
            CreateAct4DayShaft(env, "DayShaft_01", new Vector3(11f, 13f, 8f), new Vector3(1f, 0f, 1f), 20f, 24f, 32f);
            CreateAct4DayShaft(env, "DayShaft_02", new Vector3(3f, 13f, -6f), new Vector3(-7f, 0f, -5f), 14f, 22f, 34f);

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_14.prefab");
        }

        private static void CreateAct4DayShaft(Transform parent, string name, Vector3 from, Vector3 to, float intensity, float range, float spotAngle)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = from;
            go.transform.rotation = Quaternion.LookRotation((to - from).normalized);
            var l = go.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                l, ArtPalette.Act4LightDaylight, intensity, range, spotAngle, spotAngle * 0.55f,
                LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);
        }

        // =========================================================================
        // PREFAB 16: FLOOR 15 (Act 4, Option C) — SHATTERED OBSERVATORY (7 sw)
        // Towering glass dome ring, mossy central pit, endless darkened towers outside.
        // =========================================================================
        private static GameObject BuildAndSaveFloor15Prefab()
        {
            UseAct4Theme(9.0f);
            var ctx = CreateFloorCtx("Floor_15_Layout");
            var env = ctx.env;

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matAct4Floor);

            // Solid concrete West anchor (Elevator + sealed exit stairs)
            BuildWestElevatorAnchorWall(env, -10f, 12f, 9.0f, false);

            // Low concrete plinth + towering glass observatory facades on North / East / South sides
            CreateBox("Wall_East_Base", env, new Vector3(14f, 0.5f, 1f), new Vector3(WallT, 1.0f, 22f), _matAct4Concrete);
            CreateBox("Wall_South_Base", env, new Vector3(0f, 0.5f, -10f), new Vector3(28f, 1.0f, WallT), _matAct4Concrete);
            CreateBox("Wall_North_Base", env, new Vector3(0f, 0.5f, 12f), new Vector3(28f, 1.0f, WallT), _matAct4Concrete);
            BuildObservatoryGlassWall(env, "East", new Vector3(14f, 1.0f, -10f), new Vector3(14f, 1.0f, 12f), 6, true);
            BuildObservatoryGlassWall(env, "South", new Vector3(-14f, 1.0f, -10f), new Vector3(14f, 1.0f, -10f), 6, false);
            BuildObservatoryGlassWall(env, "North", new Vector3(-14f, 1.0f, 12f), new Vector3(14f, 1.0f, 12f), 6, false);

            // Tall dome ribs converging to an open oculus ring high above the pit
            Vector3 oculus = new Vector3(0f, 15.5f, 1f);
            Vector3[] ribFeet =
            {
                new Vector3(14f, 9f, -10f), new Vector3(14f, 9f, 12f), new Vector3(-14f, 9f, 12f),
                new Vector3(-14f, 9f, -10f), new Vector3(14f, 9f, 1f), new Vector3(0f, 9f, 12f), new Vector3(0f, 9f, -10f)
            };
            for (int i = 0; i < ribFeet.Length; i++)
                BuildAct4Beam($"DomeRib_{i}", env, ribFeet[i], oculus, 0.22f, _matAct4Steel, collider: false, castShadows: true);
            for (int i = 0; i < 8; i++)
            {
                float a0 = i * Mathf.PI * 2f / 8f;
                float a1 = (i + 1) * Mathf.PI * 2f / 8f;
                Vector3 p0 = oculus + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * 1.6f;
                Vector3 p1 = oculus + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * 1.6f;
                BuildAct4Beam($"DomeOculusRing_{i}", env, p0, p1, 0.16f, _matAct4Steel, collider: false, castShadows: true);
            }

            // 5 heavy stone piers around the dome (switch & vent mounting anchors)
            BuildAct4MegaColumn(env, "DomePier_SW", new Vector3(-9.4f, 0f, -6.4f), 8.5f, 1.5f, mossy: true);
            BuildAct4MegaColumn(env, "DomePier_S", new Vector3(0.5f, 0f, -7.9f), 8.5f, 1.5f, mossy: true);
            BuildAct4MegaColumn(env, "DomePier_SE", new Vector3(10.0f, 0f, -6.6f), 8.5f, 1.5f, mossy: true);
            BuildAct4MegaColumn(env, "DomePier_NE", new Vector3(10.0f, 0f, 8.8f), 8.5f, 1.5f, mossy: true);
            BuildAct4MegaColumn(env, "DomePier_NW", new Vector3(-9.6f, 0f, 8.8f), 8.5f, 1.5f, mossy: true);

            // Central mossy PIT (low parapet with a south entrance gap, dark floor, sealed by a central spire)
            CreateBox("Pit_DarkFloor", env, new Vector3(0f, 0.012f, 1f), new Vector3(5.65f, 0.02f, 5.65f), _matAct4Dark, collider: false, castShadows: false);
            CreateBox("Pit_Parapet_N", env, new Vector3(0f, 0.45f, 3.8f), new Vector3(5.9f, 0.9f, 0.28f), _matAct4ConcreteDark);
            CreateBox("Pit_Parapet_E", env, new Vector3(2.8f, 0.45f, 1.0f), new Vector3(0.28f, 0.9f, 5.6f), _matAct4ConcreteDark);
            CreateBox("Pit_Parapet_W", env, new Vector3(-2.8f, 0.45f, 1.0f), new Vector3(0.28f, 0.9f, 5.6f), _matAct4ConcreteDark);
            CreateBox("Pit_Parapet_SW", env, new Vector3(-1.72f, 0.45f, -1.8f), new Vector3(2.16f, 0.9f, 0.28f), _matAct4ConcreteDark);
            CreateBox("Pit_Parapet_SE", env, new Vector3(1.72f, 0.45f, -1.8f), new Vector3(2.16f, 0.9f, 0.28f), _matAct4ConcreteDark);
            BuildAct4MegaColumn(env, "Pit_CentralSpire", new Vector3(0f, 0f, 1f), 2.35f, 0.78f, mossy: true);
            BuildAct4MossPatch(ctx.props, "Pit_Moss_01", new Vector3(-0.9f, 0f, 0.2f), 1.9f, 1.6f, _matAct4Moss);
            BuildAct4MossPatch(ctx.props, "Pit_Moss_02", new Vector3(0.9f, 0f, 1.9f), 1.7f, 1.8f, _matAct4MossDark);

            AddAct4SkyAndCity(env, dusk: false, withSunDisc: true);
            BuildAct4Sunbeam(env, "Sunbeam_Dome_01", new Vector3(13f, 15.5f, 2f), new Vector3(1.2f, 0.1f, 1.0f), 2.2f);
            BuildAct4Sunbeam(env, "Sunbeam_Dome_02", new Vector3(6f, 15.5f, -9f), new Vector3(0.2f, 0.1f, -0.6f), 1.6f);

            // Broken glass shards scattered on the floor (decorative, no colliders)
            BuildAct4GlassShard(ctx.props, "GlassShard_01", new Vector3(-5.2f, 0.06f, -3.8f), 28f, -22f, 1.4f);
            BuildAct4GlassShard(ctx.props, "GlassShard_02", new Vector3(5.8f, 0.06f, -4.6f), -35f, 18f, 1.8f);
            BuildAct4GlassShard(ctx.props, "GlassShard_03", new Vector3(6.4f, 0.06f, 6.2f), 12f, 41f, 1.25f);
            BuildAct4GlassShard(ctx.props, "GlassShard_04", new Vector3(-7.4f, 0.06f, 5.2f), -50f, -12f, 1.1f);

            Color day = ArtPalette.Act4LightDaylight;
            Color cold = ArtPalette.Act4LightColdSky;

            // 7 Zoned Lights + Switches ringing the observatory
            ctx.allSwitches.Add(BuildZoneAndSwitch("Dome West", ctx.zones, ctx.switches,
                new[] { new Vector3(-10.8f, 7.2f, -3.2f), new Vector3(-10.8f, 7.2f, 4.6f) },
                new Vector3(-13.82f, 1.45f, 6.6f), Quaternion.Euler(0f, 90f, 0f), day, 44f, false, 16f, hangWireToY: 15f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Dome South-West", ctx.zones, ctx.switches,
                new[] { new Vector3(-7.4f, 7.2f, -5.0f), new Vector3(-3.0f, 7.2f, -6.8f) },
                new Vector3(-9.4f, 1.45f, -5.63f), Quaternion.identity, day, 44f, false, 16f, hangWireToY: 15f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Dome South", ctx.zones, ctx.switches,
                new[] { new Vector3(1.4f, 7.2f, -5.6f), new Vector3(5.8f, 7.2f, -4.2f) },
                new Vector3(0.5f, 1.45f, -7.13f), Quaternion.identity, cold, 40f, false, 15f, hangWireToY: 15f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Dome South-East", ctx.zones, ctx.switches,
                new[] { new Vector3(7.8f, 7.2f, -4.6f), new Vector3(11.2f, 7.2f, -0.6f) },
                new Vector3(10.0f, 1.45f, -5.83f), Quaternion.identity, day, 44f, false, 16f, hangWireToY: 15f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Dome North-East", ctx.zones, ctx.switches,
                new[] { new Vector3(11.2f, 7.2f, 2.8f), new Vector3(11.2f, 7.2f, 7.4f) },
                new Vector3(10.0f, 1.45f, 8.03f), Quaternion.Euler(0f, 180f, 0f), cold, 40f, false, 15f, hangWireToY: 15f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Dome North-West", ctx.zones, ctx.switches,
                new[] { new Vector3(-3.6f, 7.2f, 8.6f), new Vector3(2.4f, 7.2f, 8.6f) },
                new Vector3(-8.83f, 1.45f, 8.8f), Quaternion.Euler(0f, 90f, 0f), day, 44f, false, 16f, hangWireToY: 15f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Dome Pit Core", ctx.zones, ctx.switches,
                new[] { new Vector3(0f, 8.4f, 1.0f), new Vector3(0f, 7.4f, -3.4f) },
                new Vector3(0f, 1.45f, 0.60f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.Act4LightDaylight, 34f, false, 13f, hangWireToY: 15f));

            ctx.allVents.Add(BuildFogVent("FogVent_F15_Pit", ctx.vents, new Vector3(0f, 1.45f, 1.40f), Quaternion.identity, wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F15_NE", ctx.vents, new Vector3(10.0f, 2.25f, 8.03f), Quaternion.Euler(0f, 180f, 0f), wideWarningSignage: true));

            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F15_Elevator", ctx.signs, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F15_North", ctx.signs, new Vector3(-2.0f, 2.80f, 11.82f), Quaternion.Euler(0f, 180f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F15_South", ctx.signs, new Vector3(5.2f, 2.80f, -9.82f), Quaternion.identity));

            CreateAct4DayShaft(env, "DayShaft_F15_01", new Vector3(9f, 14f, -4f), new Vector3(0.5f, 0f, 1f), 18f, 22f, 30f);

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_15.prefab");
        }

        private static void BuildObservatoryGlassWall(Transform env, string side, Vector3 from, Vector3 to, int panes, bool alongZ, float topY = 9.0f, Material glassMat = null)
        {
            float bottomY = from.y;
            Material gm = glassMat != null ? glassMat : _matAct4DomeGlass;
            float len = Vector3.Distance(from, to);
            float paneLen = len / panes;
            Vector3 dir = (to - from).normalized;

            for (int i = 0; i < panes; i++)
            {
                Vector3 c = from + dir * ((i + 0.5f) * paneLen);
                Vector3 paneScale = alongZ
                    ? new Vector3(0.07f, topY - bottomY, paneLen - 0.16f)
                    : new Vector3(paneLen - 0.16f, topY - bottomY, 0.07f);
                CreateBox($"Dome_Glass_{side}_{i}", env, new Vector3(c.x, (bottomY + topY) * 0.5f, c.z), paneScale, gm, collider: true, castShadows: false);

                Vector3 mPos = new Vector3(c.x - dir.x * paneLen * 0.5f, (bottomY + topY) * 0.5f, c.z - dir.z * paneLen * 0.5f);
                CreateBox($"DomeRib_{side}_{i}", env, mPos, new Vector3(0.16f, topY - bottomY, 0.16f), _matAct4Steel, collider: false, castShadows: true);
            }

            Vector3 endPos = new Vector3(to.x - dir.x * 0.08f, (bottomY + topY) * 0.5f, to.z - dir.z * 0.08f);
            CreateBox($"DomeRib_{side}_End", env, endPos, new Vector3(0.16f, topY - bottomY, 0.16f), _matAct4Steel, collider: false, castShadows: true);
            for (int t = 0; t < 2; t++)
            {
                float ty = t == 0 ? 3.4f : 6.4f;
                Vector3 mid = new Vector3((from.x + to.x) * 0.5f, ty, (from.z + to.z) * 0.5f);
                Vector3 scale = alongZ ? new Vector3(0.12f, 0.12f, len) : new Vector3(len, 0.12f, 0.12f);
                CreateBox($"DomeTransom_{side}_{t}", env, mid, scale, _matAct4Steel, collider: false, castShadows: true);
            }
        }

        private static void BuildAct4GlassShard(Transform parent, string name, Vector3 pos, float yaw, float roll, float size)
        {
            var go = CreateBox(name, parent, pos, new Vector3(size, 0.04f, size * 0.7f), _matAct4DomeGlass, collider: false, castShadows: false);
            go.transform.localRotation = Quaternion.Euler(roll, yaw, roll * 0.5f);
        }

        // =========================================================================
        // PREFAB 17: FLOOR 16 (Act 4, Option B — Idea #1) — VERTIGO SCAFFOLDING (9 sw)
        // Winding multi-level construction scaffolds outside the skyscraper (no jump needed!).
        // =========================================================================
        private static GameObject BuildAndSaveFloor16Prefab()
        {
            UseAct4Theme(6.0f);
            var ctx = CreateFloorCtx("Floor_16_Layout");
            var env = ctx.env;

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matAct4Floor);
            BuildWestElevatorAnchorWall(env, -10f, 12f, 6.0f, false);

            // Open-air construction deck perimeter parapets (2.2m concrete + steel rail)
            BuildAct4Parapet(env, "Wall_East_Parapet", -10f, 12f, 14f, false, 2.2f, _matAct4ConcreteDark);
            BuildAct4Parapet(env, "Wall_South_Parapet", -14.125f, 14.125f, -10f, true, 2.2f, _matAct4ConcreteDark);
            BuildAct4Parapet(env, "Wall_North_Parapet", -14.125f, 14.125f, 12f, true, 2.2f, _matAct4ConcreteDark);

            AddAct4SkyAndCity(env, dusk: false, withSunDisc: true);
            BuildAct4Sunbeam(env, "Sunbeam_Scaf_01", new Vector3(11f, 13f, 7f), new Vector3(7.5f, 2.2f, 3.0f), 1.8f);
            BuildAct4Sunbeam(env, "Sunbeam_Scaf_02", new Vector3(2f, 13f, -8f), new Vector3(7.8f, 2.2f, -4.6f), 1.6f);

            // Elevated scaffold decks linked by walkable ramps (<45°; CharacterController friendly, no jump!)
            // Deck A (SE, y=2.2): x 5..11, z -6.6..-2.6
            BuildAct4ScaffoldDeck(ctx.props, "Scaffold_A", new Vector3(8.0f, 2.2f, -4.6f), 6.0f, 4.0f, deckMatKind: 0);
            BuildAct4Ramp(ctx.props, "Ramp_A", new Vector3(8.0f, 0f, -9.7f), new Vector3(8.0f, 2.2f, -6.6f), 1.6f, _matAct4Steel);
            // Deck B (NE upper, y=4.4): x 5..11, z 1.2..5.2
            BuildAct4ScaffoldDeck(ctx.props, "Scaffold_B", new Vector3(8.0f, 4.4f, 3.2f), 6.0f, 4.0f, deckMatKind: 0);
            BuildAct4Ramp(ctx.props, "Ramp_B", new Vector3(8.0f, 2.2f, -2.6f), new Vector3(8.0f, 4.4f, 1.2f), 1.6f, _matAct4Steel);
            // Deck C (NW, y=2.2): x -9.25..-3.75, z 4..8
            BuildAct4ScaffoldDeck(ctx.props, "Scaffold_C", new Vector3(-6.5f, 2.2f, 6.0f), 5.5f, 4.0f, deckMatKind: 1);
            BuildAct4Ramp(ctx.props, "Ramp_C", new Vector3(-6.5f, 0f, 0.6f), new Vector3(-6.5f, 2.2f, 4.0f), 1.6f, _matAct4ConcreteDark);

            // Switch posts on the elevated decks
            BuildAct4SwitchPost(ctx.props, "SwitchPost_A", new Vector3(10.6f, 2.2f, -4.6f), 2.0f);
            BuildAct4SwitchPost(ctx.props, "SwitchPost_B_North", new Vector3(8.0f, 4.4f, 4.9f), 2.0f);
            BuildAct4SwitchPost(ctx.props, "SwitchPost_B_East", new Vector3(10.6f, 4.4f, 3.2f), 2.0f);
            BuildAct4SwitchPost(ctx.props, "SwitchPost_C", new Vector3(-4.1f, 2.2f, 6.0f), 2.0f);

            // Central concrete core pier (ground switch mount + construction anchor)
            BuildAct4MegaColumn(env, "CorePier", new Vector3(0f, 0f, 1.5f), 6.5f, 1.4f, mossy: false);
            BuildAct4MossPatch(ctx.props, "MossScaf_01", new Vector3(-10.0f, 0f, -6.4f), 3.4f, 2.4f);
            BuildAct4MossPatch(ctx.props, "MossScaf_02", new Vector3(1.4f, 0f, 8.4f), 4.0f, 2.0f, _matAct4MossDark);

            // Construction dressing: concrete barriers, steel I-beams & tarps (no primitive furniture)
            CreateBox("Deco_IBeam_01", ctx.props, new Vector3(-3.2f, 0.28f, -6.8f), new Vector3(5.0f, 0.36f, 0.42f), _matAct4Steel);
            CreateBox("Deco_IBeam_02", ctx.props, new Vector3(2.8f, 0.32f, -6.8f), new Vector3(3.4f, 0.36f, 0.42f), _matAct4Rust);
            CreateBox("Deco_ConcreteBarrier_01", ctx.props, new Vector3(-11.2f, 0.45f, 2.4f), new Vector3(1.4f, 0.9f, 0.55f), _matAct4ConcreteDark);
            CreateBox("Deco_ConcreteBarrier_02", ctx.props, new Vector3(1.4f, 0.45f, 6.4f), new Vector3(2.6f, 0.9f, 0.5f), _matAct4ConcreteDark);
            CreateBox("Deco_Tarp_01", ctx.props, new Vector3(4.2f, 3.6f, 3.2f), new Vector3(0.06f, 2.6f, 2.4f), _matAct4Rust, collider: false, castShadows: true);
            SpawnMannequin("F16_Mannequin_Top", ctx.props, new Vector3(5.8f, 4.4f, 2.0f), 160f, 0);

            Color day = ArtPalette.Act4LightDaylight;
            Color cold = ArtPalette.Act4LightColdSky;

            // 9 Zoned Lights + Switches across ground + all three scaffold decks
            ctx.allSwitches.Add(BuildZoneAndSwitch("Scaffold West Entry", ctx.zones, ctx.switches,
                new[] { new Vector3(-10.5f, 4.6f, -3.6f), new Vector3(-10.5f, 4.6f, 4.6f) },
                new Vector3(-13.82f, 1.45f, 6.0f), Quaternion.Euler(0f, 90f, 0f), day, 26f, false, 12.5f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Scaffold South Ground", ctx.zones, ctx.switches,
                new[] { new Vector3(-5.5f, 4.6f, -7.0f), new Vector3(0.5f, 4.6f, -7.0f) },
                new Vector3(-8.0f, 1.45f, -9.82f), Quaternion.identity, day, 26f, false, 12.5f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Scaffold Deck A", ctx.zones, ctx.switches,
                new[] { new Vector3(8.0f, 4.5f, -4.6f), new Vector3(6.2f, 4.5f, -3.2f) },
                new Vector3(10.47f, 3.65f, -4.6f), Quaternion.Euler(0f, -90f, 0f), cold, 22f, false, 11f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Scaffold Deck B North", ctx.zones, ctx.switches,
                new[] { new Vector3(8.0f, 6.6f, 3.2f), new Vector3(6.2f, 6.6f, 2.2f) },
                new Vector3(8.0f, 5.85f, 4.77f), Quaternion.Euler(0f, 180f, 0f), day, 24f, false, 11f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Scaffold Deck C", ctx.zones, ctx.switches,
                new[] { new Vector3(-6.5f, 4.5f, 6.0f), new Vector3(-8.2f, 4.5f, 7.2f) },
                new Vector3(-4.23f, 3.65f, 6.0f), Quaternion.Euler(0f, -90f, 0f), cold, 22f, false, 11f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Scaffold North Ground", ctx.zones, ctx.switches,
                new[] { new Vector3(-2.0f, 4.6f, 9.0f), new Vector3(4.0f, 4.6f, 9.0f) },
                new Vector3(2.0f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), day, 26f, false, 12.5f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Scaffold East Ground", ctx.zones, ctx.switches,
                new[] { new Vector3(11.5f, 4.6f, -7.0f), new Vector3(11.5f, 4.6f, 1.5f) },
                new Vector3(13.82f, 1.45f, -1.5f), Quaternion.Euler(0f, -90f, 0f), day, 26f, false, 12.5f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Scaffold Center Core", ctx.zones, ctx.switches,
                new[] { new Vector3(-1.0f, 4.6f, -0.5f), new Vector3(2.0f, 4.6f, 4.0f) },
                new Vector3(0f, 1.45f, 0.78f), Quaternion.Euler(0f, 180f, 0f), cold, 24f, false, 12f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Scaffold Deck B East", ctx.zones, ctx.switches,
                new[] { new Vector3(10.2f, 6.6f, 1.6f), new Vector3(9.0f, 6.6f, 4.6f) },
                new Vector3(10.47f, 5.85f, 3.2f), Quaternion.Euler(0f, -90f, 0f), day, 24f, false, 11f, hangWireToY: 12f));

            ctx.allVents.Add(BuildFogVent("FogVent_F16_South", ctx.vents, new Vector3(5.8f, 1.55f, -9.84f), Quaternion.identity, wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F16_North", ctx.vents, new Vector3(-6.0f, 1.55f, 11.84f), Quaternion.Euler(0f, 180f, 0f), wideWarningSignage: true));

            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F16_Elevator", ctx.signs, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F16_South", ctx.signs, new Vector3(-2.0f, 1.68f, -9.82f), Quaternion.identity));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F16_East", ctx.signs, new Vector3(13.82f, 1.68f, 5.6f), Quaternion.Euler(0f, -90f, 0f)));

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_16.prefab");
        }

        // =========================================================================
        // PREFAB 18: FLOOR 17 (Act 4, Option A) — THE TURBINE HALL (10 sw)
        // Gigantic abandoned power-plant interior, huge overhead floodlights, multi-vent fog.
        // =========================================================================
        private static GameObject BuildAndSaveFloor17Prefab()
        {
            UseAct4Theme(12.0f);
            var ctx = CreateFloorCtx("Floor_17_Layout");
            var env = ctx.env;

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matAct4ConcreteDark);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, 12.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matAct4ConcreteDark);

            BuildWestElevatorAnchorWall(env, -10f, 12f, 12.0f, false, _matAct4ConcreteDark);
            CreateWallSegment("Wall_East", env, -10f, 12f, 14f, false, wallOverride: _matAct4ConcreteDark);
            CreateWallSegment("Wall_South", env, -14.125f, 14.125f, -10f, true, wallOverride: _matAct4ConcreteDark);
            CreateWallSegment("Wall_North", env, -14.125f, 14.125f, 12f, true, wallOverride: _matAct4ConcreteDark);

            // Huge industrial roof trusses
            float[] trussZ = { -7.2f, -1.6f, 4.0f, 9.6f };
            for (int i = 0; i < trussZ.Length; i++)
                CreateBox($"Truss_Cross_{i}", env, new Vector3(0f, 11.2f, trussZ[i]), new Vector3(27.6f, 0.42f, 0.34f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Truss_Long_A", env, new Vector3(-6.6f, 11.45f, 1f), new Vector3(0.32f, 0.30f, 21.6f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Truss_Long_B", env, new Vector3(6.8f, 11.45f, 1f), new Vector3(0.32f, 0.30f, 21.6f), _matAct4Steel, collider: false, castShadows: true);

            // Twin colossal turbine generator blocks (West block & East block, central service canyon between)
            BuildTurbineBlock(env, "TurbineBlock_West", new Vector3(-4.5f, 0f, -0.5f), 3.6f, 1.2f, 3.4f, 10.0f, 8.6f);
            BuildTurbineBlock(env, "TurbineBlock_East", new Vector3(5.5f, 0f, 0.0f), 3.6f, 1.2f, 3.4f, 10.0f, 8.6f);
            BuildAct4Cylinder("Turbine_Rotor_W1", env, new Vector3(-4.5f, 5.4f, -2.8f), 1.15f, 3.4f, Quaternion.Euler(90f, 0f, 0f), _matAct4Rust);
            BuildAct4Cylinder("Turbine_Rotor_W2", env, new Vector3(-4.5f, 5.4f, 1.8f), 1.15f, 3.4f, Quaternion.Euler(90f, 0f, 0f), _matAct4Rust);
            BuildAct4Cylinder("Turbine_Rotor_E1", env, new Vector3(5.5f, 5.4f, -2.0f), 1.15f, 3.4f, Quaternion.Euler(90f, 0f, 0f), _matAct4Steel);
            BuildAct4Cylinder("Turbine_Rotor_E2", env, new Vector3(5.5f, 5.4f, 2.6f), 1.15f, 3.4f, Quaternion.Euler(90f, 0f, 0f), _matAct4Steel);
            BuildAct4Cylinder("Turbine_Pipe_W", env, new Vector3(-4.5f, 8.6f, -0.5f), 0.42f, 9.0f, Quaternion.Euler(0f, 0f, 90f), _matAct4Steel, collider: false, castShadows: true);
            BuildAct4Cylinder("Turbine_Pipe_E", env, new Vector3(5.5f, 8.6f, 0.0f), 0.42f, 9.0f, Quaternion.Euler(0f, 0f, 90f), _matAct4Steel, collider: false, castShadows: true);

            // Small control workstation + eerie mannequin in the North cross gallery
            SpawnWorkstation("F17_ControlDesk", ctx.props, new Vector3(-3.2f, 0f, 8.2f), 180f, withChair: true, includeTower: true);
            SpawnMannequin("F17_Mannequin_1", ctx.props, new Vector3(10.6f, 0f, 7.6f), -140f, 1);
            SpawnMannequin("F17_Mannequin_2", ctx.props, new Vector3(-10.8f, 0f, -8.0f), 45f, 2);

            Color hall = Color.Lerp(ArtPalette.Act4LightDaylight, ArtPalette.Act4LightColdSky, 0.35f);

            // 10 Zoned Massive Overhead Floodlights + Switches
            ctx.allSwitches.Add(BuildZoneAndSwitch("Turbine West Entry", ctx.zones, ctx.switches,
                new[] { new Vector3(-10.4f, 10.6f, -3.0f), new Vector3(-10.4f, 10.6f, 5.0f) },
                new Vector3(-13.82f, 1.45f, 6.5f), Quaternion.Euler(0f, 90f, 0f), hall, 105f, false, 22f, hangWireToY: 11.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Turbine West South Aisle", ctx.zones, ctx.switches,
                new[] { new Vector3(-10.4f, 10.6f, -7.6f), new Vector3(-6.2f, 10.6f, -7.6f) },
                new Vector3(-8.0f, 1.45f, -9.82f), Quaternion.identity, hall, 100f, false, 22f, hangWireToY: 11.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Turbine West North Aisle", ctx.zones, ctx.switches,
                new[] { new Vector3(-10.4f, 10.6f, 9.4f), new Vector3(-6.2f, 10.6f, 9.4f) },
                new Vector3(-8.0f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), hall, 100f, false, 22f, hangWireToY: 11.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Turbine Bay West", ctx.zones, ctx.switches,
                new[] { new Vector3(-4.5f, 10.6f, -1.0f), new Vector3(-4.5f, 10.6f, 2.6f) },
                new Vector3(-2.78f, 1.45f, -1.0f), Quaternion.Euler(0f, 90f, 0f), hall, 105f, false, 22f, hangWireToY: 11.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Turbine Bay East", ctx.zones, ctx.switches,
                new[] { new Vector3(5.5f, 10.6f, -2.2f), new Vector3(5.5f, 10.6f, 3.4f) },
                new Vector3(3.78f, 1.45f, 3.0f), Quaternion.Euler(0f, -90f, 0f), hall, 105f, false, 22f, hangWireToY: 11.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Turbine Central Canyon", ctx.zones, ctx.switches,
                new[] { new Vector3(0.6f, 10.6f, -6.8f), new Vector3(0.8f, 10.6f, 0.4f), new Vector3(0.8f, 10.6f, 7.0f) },
                new Vector3(1.0f, 1.45f, -9.82f), Quaternion.identity, ArtPalette.Act4LightColdSky, 90f, false, 21f, hangWireToY: 11.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Turbine East South Aisle", ctx.zones, ctx.switches,
                new[] { new Vector3(10.6f, 10.6f, -7.6f), new Vector3(10.6f, 10.6f, -1.6f) },
                new Vector3(13.82f, 1.45f, -5.0f), Quaternion.Euler(0f, -90f, 0f), hall, 100f, false, 22f, hangWireToY: 11.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Turbine East North Aisle", ctx.zones, ctx.switches,
                new[] { new Vector3(10.6f, 10.6f, 2.8f), new Vector3(10.6f, 10.6f, 9.4f) },
                new Vector3(13.82f, 1.45f, 8.5f), Quaternion.Euler(0f, -90f, 0f), hall, 100f, false, 22f, hangWireToY: 11.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Turbine North Gallery", ctx.zones, ctx.switches,
                new[] { new Vector3(0.4f, 10.6f, 10.6f), new Vector3(-3.6f, 10.6f, 10.6f) },
                new Vector3(4.0f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), ArtPalette.Act4LightColdSky, 90f, false, 21f, hangWireToY: 11.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Turbine Core End", ctx.zones, ctx.switches,
                new[] { new Vector3(0.6f, 10.6f, 4.2f), new Vector3(0.6f, 10.6f, -4.2f) },
                new Vector3(-4.5f, 1.45f, 4.32f), Quaternion.identity, hall, 95f, false, 21f, hangWireToY: 11.9f));

            ctx.allVents.Add(BuildFogVent("FogVent_F17_West", ctx.vents, new Vector3(-13.84f, 2.25f, 8.6f), Quaternion.Euler(0f, 90f, 0f), wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F17_East", ctx.vents, new Vector3(13.84f, 2.25f, 1.0f), Quaternion.Euler(0f, -90f, 0f), wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F17_North", ctx.vents, new Vector3(-11.4f, 2.25f, 11.84f), Quaternion.Euler(0f, 180f, 0f), wideWarningSignage: true));

            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F17_Elevator", ctx.signs, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F17_South", ctx.signs, new Vector3(6.0f, 2.80f, -9.82f), Quaternion.identity));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F17_Mid", ctx.signs, new Vector3(0.6f, 2.80f, 6.0f), Quaternion.identity));

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_17.prefab");
        }

        private static void BuildTurbineBlock(Transform env, string name, Vector3 center, float baseW, float baseH, float housingW, float baseD, float housingD)
        {
            CreateBox(name + "_Base", env, new Vector3(center.x, baseH * 0.5f, center.z), new Vector3(baseW, baseH, baseD), _matAct4ConcreteDark);
            CreateBox(name + "_Housing", env, new Vector3(center.x, baseH + (5.0f - baseH) * 0.5f, center.z), new Vector3(housingW, 5.0f - baseH, housingD), _matAct4Steel);
            CreateBox(name + "_TopCap", env, new Vector3(center.x, 5.08f, center.z), new Vector3(housingW + 0.2f, 0.24f, housingD + 0.2f), _matAct4ConcreteDark);
            CreateBox(name + "_Rib_01", env, new Vector3(center.x, baseH + 0.16f, center.z - baseD * 0.28f), new Vector3(baseW + 0.06f, 0.18f, 0.30f), _matAct4Rust, collider: false, castShadows: true);
            CreateBox(name + "_Rib_02", env, new Vector3(center.x, baseH + 0.16f, center.z + baseD * 0.28f), new Vector3(baseW + 0.06f, 0.18f, 0.30f), _matAct4Rust, collider: false, castShadows: true);
        }

        // =========================================================================
        // PREFAB 19: FLOOR 18 (Act 4, Option A) — THE OUTER LOBBY (8 sw)
        // Giant sunlit ground-floor FALSE EXIT across a huge hall that recedes every switch!
        // =========================================================================
        private static GameObject BuildAndSaveFloor18Prefab()
        {
            UseAct4Theme(7.0f);
            var ctx = CreateFloorCtx("Floor_18_Layout");
            var env = ctx.env;

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matAct4Floor);
            CreateBox("CeilingSlab", env, new Vector3(0.06f, 7.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matAct4ConcreteDark);

            BuildWestElevatorAnchorWall(env, -10f, 12f, 7.0f, false);
            CreateWallSegment("Wall_South", env, -14.125f, 14.125f, -10f, true);
            CreateWallSegment("Wall_North", env, -14.125f, 14.125f, 12f, true);

            // Giant East glass facade showing the bright dawn outside (false hope of escape)
            CreateBox("Wall_East_Base", env, new Vector3(14f, 0.45f, 1f), new Vector3(WallT, 0.9f, 22f), _matAct4Concrete);
            BuildObservatoryGlassWall(env, "LobbyEast", new Vector3(14f, 0.9f, -10f), new Vector3(14f, 0.9f, 12f), 6, true, topY: 7.0f, glassMat: _matGlass);

            // 4 grand lobby columns
            BuildAct4MegaColumn(env, "LobbyColumn_SW", new Vector3(-4.5f, 0f, -4.5f), 7.0f, 1.1f, mossy: false);
            BuildAct4MegaColumn(env, "LobbyColumn_NW", new Vector3(-4.5f, 0f, 6.0f), 7.0f, 1.1f, mossy: false);
            BuildAct4MegaColumn(env, "LobbyColumn_SE", new Vector3(5.0f, 0f, -4.5f), 7.0f, 1.1f, mossy: false);
            BuildAct4MegaColumn(env, "LobbyColumn_NE", new Vector3(5.0f, 0f, 6.0f), 7.0f, 1.1f, mossy: false);

            // Warm dawn sunbeams streaming through the east glass facade
            BuildAct4Sunbeam(env, "Sunbeam_Lobby_01", new Vector3(13.2f, 6.4f, -4.0f), new Vector3(3.6f, 0.1f, -5.2f), 2.2f);
            BuildAct4Sunbeam(env, "Sunbeam_Lobby_02", new Vector3(13.2f, 6.4f, 3.0f), new Vector3(3.6f, 0.1f, 1.8f), 2.4f);
            BuildAct4Sunbeam(env, "Sunbeam_Lobby_03", new Vector3(13.2f, 6.4f, 9.2f), new Vector3(4.6f, 0.1f, 8.4f), 1.8f);

            // THE FALSE EXIT PORTAL — moves further east on every switch flip, then seals solid!
            var portal = new GameObject("FalseExitPortal");
            portal.transform.SetParent(ctx.props, false);
            portal.transform.localPosition = new Vector3(6.5f, 0f, 1.0f);

            CreateBox("Portal_Blocker", portal.transform, new Vector3(0.06f, 1.55f, 0f), new Vector3(0.22f, 3.1f, 2.7f), _matAct4ConcreteDark);
            var glowRoot = new GameObject("Portal_GlowRoot");
            glowRoot.transform.SetParent(portal.transform, false);
            CreateBox("Portal_Glow", glowRoot.transform, new Vector3(-0.09f, 1.55f, 0f), new Vector3(0.06f, 3.0f, 2.6f), _matAct4ExitGlow, collider: false, castShadows: false);
            CreateBox("Portal_JambS", portal.transform, new Vector3(0f, 1.72f, -1.44f), new Vector3(0.44f, 3.44f, 0.24f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Portal_JambN", portal.transform, new Vector3(0f, 1.72f, 1.44f), new Vector3(0.44f, 3.44f, 0.24f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Portal_Lintel", portal.transform, new Vector3(0f, 3.54f, 0f), new Vector3(0.46f, 0.30f, 3.12f), _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Portal_Threshold", portal.transform, new Vector3(-0.02f, 0.04f, 0f), new Vector3(0.56f, 0.08f, 2.9f), _matAct4Steel, collider: false, castShadows: false);
            CreateBox("Portal_SignBar", glowRoot.transform, new Vector3(-0.26f, 4.02f, 0f), new Vector3(0.08f, 0.34f, 2.5f), _matAct4ExitGlow, collider: false, castShadows: false);

            var sealedPanel = CreateBox("Portal_SealedPanel", portal.transform, new Vector3(-0.14f, 1.55f, 0f), new Vector3(0.16f, 3.1f, 2.74f), _matBrickWall, collider: false, castShadows: true);
            sealedPanel.SetActive(false);

            var beaconGo = new GameObject("Portal_Beacon");
            beaconGo.transform.SetParent(portal.transform, false);
            beaconGo.transform.localPosition = new Vector3(-0.5f, 2.7f, 0f);
            beaconGo.transform.localRotation = Quaternion.Euler(20f, -90f, 0f);
            var beacon = beaconGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(
                beacon, ArtPalette.Act4ExitGlow, 18f, 13f, 96f, 52f,
                LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);

            portal.AddComponent<LockedDoorInteractable>().Configure("The Exit — Out of Reach");

            var falseExit = ctx.props.gameObject.AddComponent<Floor18FalseExit>();
            falseExit.Configure(
                portal.transform,
                new[]
                {
                    new Vector3(6.5f, 0f, 1.0f),
                    new Vector3(8.2f, 0f, 1.0f),
                    new Vector3(9.8f, 0f, 1.0f),
                    new Vector3(11.2f, 0f, 1.0f),
                    new Vector3(12.2f, 0f, 1.0f),
                    new Vector3(12.9f, 0f, 1.0f),
                    new Vector3(13.4f, 0f, 1.0f)
                },
                glowRoot,
                sealedPanel,
                beacon);

            BuildAct4MossPatch(ctx.props, "MossLobby_01", new Vector3(-10.2f, 0f, 8.6f), 3.6f, 2.0f, _matAct4MossDark);
            BuildAct4MossPatch(ctx.props, "MossLobby_02", new Vector3(1.2f, 0f, -7.8f), 4.2f, 2.0f, _matAct4Moss);

            Color warm = ArtPalette.Act4LightDaylight;
            Color cold = ArtPalette.Act4LightColdSky;

            // 8 Zoned Lights + Switches across the grand false-exit hall
            ctx.allSwitches.Add(BuildZoneAndSwitch("Outer Lobby West", ctx.zones, ctx.switches,
                new[] { new Vector3(-10.5f, 5.8f, -5.0f), new Vector3(-10.5f, 5.8f, 4.5f) },
                new Vector3(-13.82f, 1.45f, 6.5f), Quaternion.Euler(0f, 90f, 0f), warm, 40f, false, 14f, hangWireToY: 6.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Outer Lobby South", ctx.zones, ctx.switches,
                new[] { new Vector3(-6.5f, 5.8f, -7.4f), new Vector3(0.5f, 5.8f, -7.4f) },
                new Vector3(-6.5f, 1.45f, -9.82f), Quaternion.identity, warm, 40f, false, 14f, hangWireToY: 6.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Outer Lobby South-East", ctx.zones, ctx.switches,
                new[] { new Vector3(5.4f, 5.8f, -6.6f), new Vector3(10.6f, 5.8f, -6.6f) },
                new Vector3(11.0f, 1.45f, -9.82f), Quaternion.identity, warm, 40f, false, 14f, hangWireToY: 6.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Outer Lobby North", ctx.zones, ctx.switches,
                new[] { new Vector3(-6.5f, 5.8f, 9.0f), new Vector3(0.5f, 5.8f, 9.0f) },
                new Vector3(-6.5f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), warm, 40f, false, 14f, hangWireToY: 6.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Outer Lobby North-East", ctx.zones, ctx.switches,
                new[] { new Vector3(5.4f, 5.8f, 8.6f), new Vector3(10.6f, 5.8f, 8.6f) },
                new Vector3(11.0f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), warm, 40f, false, 14f, hangWireToY: 6.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Outer Lobby East", ctx.zones, ctx.switches,
                new[] { new Vector3(10.5f, 5.8f, -2.0f), new Vector3(10.5f, 5.8f, 4.0f) },
                new Vector3(13.82f, 1.45f, -4.5f), Quaternion.Euler(0f, -90f, 0f), warm, 40f, false, 14f, hangWireToY: 6.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Outer Lobby Promenade", ctx.zones, ctx.switches,
                new[] { new Vector3(0.0f, 5.8f, 0.6f), new Vector3(0.0f, 5.8f, 5.6f) },
                new Vector3(-3.93f, 1.45f, -4.5f), Quaternion.Euler(0f, 90f, 0f), cold, 36f, false, 13f, hangWireToY: 6.9f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Outer Lobby Exit Approach", ctx.zones, ctx.switches,
                new[] { new Vector3(8.0f, 5.8f, 1.0f), new Vector3(11.6f, 5.8f, 3.8f) },
                new Vector3(5.0f, 1.45f, 5.43f), Quaternion.Euler(0f, 180f, 0f), cold, 36f, false, 13f, hangWireToY: 6.9f));

            ctx.allVents.Add(BuildFogVent("FogVent_F18_South", ctx.vents, new Vector3(5.0f, 2.25f, -9.84f), Quaternion.identity, wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F18_North", ctx.vents, new Vector3(-10.0f, 2.25f, 11.84f), Quaternion.Euler(0f, 180f, 0f), wideWarningSignage: true));

            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F18_Elevator", ctx.signs, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F18_WestA", ctx.signs, new Vector3(-13.6f, 2.80f, 4.0f), Quaternion.Euler(0f, 90f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F18_South", ctx.signs, new Vector3(-2.0f, 2.80f, -9.82f), Quaternion.identity));

            // Soft dawn shafts angled through the East glass
            CreateAct4DayShaft(env, "DawnShaft_F18_01", new Vector3(12f, 6.4f, -3f), new Vector3(2f, 0f, -4f), 16f, 20f, 40f);
            CreateAct4DayShaft(env, "DawnShaft_F18_02", new Vector3(12f, 6.4f, 6f), new Vector3(2f, 0f, 5f), 16f, 20f, 40f);

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_18.prefab");
        }

        // =========================================================================
        // PREFAB 20: FLOOR 19 (Act 4 Climax, Option B — Idea #7) — ROOFTOP MACHINE CROWN (8 sw)
        // False Ground-Floor 'G' Ding -> doors crack to blackness -> cables snap -> Freefall!
        // =========================================================================
        private static GameObject BuildAndSaveFloor19Prefab()
        {
            UseAct4Theme(5.5f);
            var ctx = CreateFloorCtx("Floor_19_Layout");
            var env = ctx.env;

            CreateBox("FloorSlab", env, new Vector3(0.06f, -0.1f, 1f), new Vector3(28.36f, 0.2f, 22.5f), _matAct4ConcreteDark);
            BuildWestElevatorAnchorWall(env, -10f, 12f, 5.5f, false);

            // Dusk rooftop parapets (open stormy sky)
            BuildAct4Parapet(env, "Wall_East_Parapet", -10f, 12f, 14f, false, 2.4f, _matAct4ConcreteDark);
            BuildAct4Parapet(env, "Wall_South_Parapet", -14.125f, 14.125f, -10f, true, 2.4f, _matAct4ConcreteDark);
            BuildAct4Parapet(env, "Wall_North_Parapet", -14.125f, 14.125f, 12f, true, 2.4f, _matAct4ConcreteDark);

            AddAct4SkyAndCity(env, dusk: true, withSunDisc: false);

            // Central Elevator Winch & Machine Core
            CreateBox("WinchCore_Base", env, new Vector3(1.5f, 0.4f, 1.0f), new Vector3(4.4f, 0.8f, 4.4f), _matAct4ConcreteDark);
            CreateBox("WinchCore_Housing", env, new Vector3(1.5f, 2.4f, 1.0f), new Vector3(4.0f, 3.2f, 4.0f), _matAct4Steel);
            CreateBox("WinchCore_TopCap", env, new Vector3(1.5f, 4.12f, 1.0f), new Vector3(4.2f, 0.24f, 4.2f), _matAct4ConcreteDark);
            BuildAct4Cylinder("WinchDrum_A", env, new Vector3(0.4f, 4.7f, 1.0f), 0.78f, 0.55f, Quaternion.Euler(0f, 0f, 90f), _matAct4Rust);
            BuildAct4Cylinder("WinchDrum_B", env, new Vector3(2.6f, 4.7f, 1.0f), 0.78f, 0.55f, Quaternion.Euler(0f, 0f, 90f), _matAct4Rust);
            BuildAct4Cylinder("WinchDrum_C", env, new Vector3(1.5f, 4.7f, 0.2f), 0.52f, 0.45f, Quaternion.Euler(90f, 0f, 0f), _matAct4Steel);

            // Snapped elevator hoist cables rising into the dusk sky
            BuildAct4Beam("HoistCable_01", env, new Vector3(0.4f, 4.7f, 1.0f), new Vector3(0.4f, 26f, 1.0f), 0.05f, _matAct4Steel, collider: false, castShadows: false);
            BuildAct4Beam("HoistCable_02", env, new Vector3(2.6f, 4.7f, 1.0f), new Vector3(2.6f, 26f, 1.0f), 0.05f, _matAct4Steel, collider: false, castShadows: false);
            BuildAct4Beam("HoistCable_03", env, new Vector3(1.5f, 4.7f, 0.2f), new Vector3(1.5f, 26f, 0.2f), 0.05f, _matAct4Rust, collider: false, castShadows: false);

            // Rooftop vent stacks & machinery dressing
            BuildAct4MegaColumn(env, "VentStack_South", new Vector3(7.0f, 0f, -8.2f), 3.2f, 1.5f, mossy: false);
            BuildAct4MegaColumn(env, "VentStack_North", new Vector3(-6.5f, 0f, 8.6f), 3.2f, 1.5f, mossy: false);
            BuildAct4Cylinder("StackPipe_South", env, new Vector3(7.0f, 3.6f, -8.2f), 0.34f, 1.2f, Quaternion.identity, _matAct4Steel, collider: false, castShadows: true);
            BuildAct4Cylinder("StackPipe_North", env, new Vector3(-6.5f, 3.6f, 8.6f), 0.34f, 1.2f, Quaternion.identity, _matAct4Steel, collider: false, castShadows: true);
            CreateBox("Deco_ACUnit_01", ctx.props, new Vector3(11.2f, 0.75f, 5.4f), new Vector3(2.2f, 1.5f, 2.8f), _matAct4Steel);
            CreateBox("Deco_ACUnit_02", ctx.props, new Vector3(-11.4f, 0.65f, 5.2f), new Vector3(1.9f, 1.3f, 2.4f), _matAct4Rust);
            BuildAct4MossPatch(ctx.props, "MossRoof_01", new Vector3(-10.4f, 0f, -7.6f), 3.2f, 2.2f, _matAct4MossDark);
            BuildAct4MossPatch(ctx.props, "MossRoof_02", new Vector3(10.6f, 0f, -7.4f), 2.8f, 2.2f, _matAct4Moss);
            SpawnMannequin("F19_Mannequin_Watch", ctx.props, new Vector3(12.2f, 0f, -2.6f), -95f, 1);

            Color cold = ArtPalette.Act4LightColdSky;
            Color warm = ArtPalette.Act4LightDaylight;

            // 8 Zoned Lights + Switches around the roof crown
            ctx.allSwitches.Add(BuildZoneAndSwitch("Roof West Entry", ctx.zones, ctx.switches,
                new[] { new Vector3(-10.5f, 4.6f, -4.8f), new Vector3(-10.5f, 4.6f, 4.4f) },
                new Vector3(-13.82f, 1.45f, 6.5f), Quaternion.Euler(0f, 90f, 0f), cold, 28f, false, 12.5f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Roof South", ctx.zones, ctx.switches,
                new[] { new Vector3(-6.0f, 4.6f, -7.2f), new Vector3(0.5f, 4.6f, -7.2f) },
                new Vector3(-8.0f, 1.45f, -9.82f), Quaternion.identity, cold, 28f, false, 12.5f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Roof South-East", ctx.zones, ctx.switches,
                new[] { new Vector3(5.5f, 4.6f, -6.4f), new Vector3(10.5f, 4.6f, -6.4f) },
                new Vector3(10.5f, 1.45f, -9.82f), Quaternion.identity, cold, 28f, false, 12.5f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Roof North", ctx.zones, ctx.switches,
                new[] { new Vector3(-6.0f, 4.6f, 9.0f), new Vector3(0.5f, 4.6f, 9.0f) },
                new Vector3(-8.0f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), cold, 28f, false, 12.5f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Roof North-East", ctx.zones, ctx.switches,
                new[] { new Vector3(5.5f, 4.6f, 8.6f), new Vector3(10.5f, 4.6f, 8.6f) },
                new Vector3(10.5f, 1.45f, 11.82f), Quaternion.Euler(0f, 180f, 0f), cold, 28f, false, 12.5f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Roof East Edge", ctx.zones, ctx.switches,
                new[] { new Vector3(10.6f, 4.6f, 1.0f), new Vector3(8.0f, 4.6f, 3.4f) },
                new Vector3(13.82f, 1.45f, 1.0f), Quaternion.Euler(0f, -90f, 0f), warm, 26f, false, 12f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Winch Core South", ctx.zones, ctx.switches,
                new[] { new Vector3(1.5f, 4.6f, -3.2f), new Vector3(-1.6f, 4.6f, 1.0f) },
                new Vector3(1.5f, 1.45f, -0.98f), Quaternion.Euler(0f, 180f, 0f), warm, 24f, false, 11f, hangWireToY: 12f));
            ctx.allSwitches.Add(BuildZoneAndSwitch("Winch Core North", ctx.zones, ctx.switches,
                new[] { new Vector3(1.5f, 4.6f, 5.4f), new Vector3(4.4f, 4.6f, 1.0f) },
                new Vector3(1.5f, 1.45f, 3.02f), Quaternion.identity, warm, 24f, false, 11f, hangWireToY: 12f));

            ctx.allVents.Add(BuildFogVent("FogVent_F19_West", ctx.vents, new Vector3(-13.84f, 2.25f, 3.0f), Quaternion.Euler(0f, 90f, 0f), wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F19_SouthStack", ctx.vents, new Vector3(7.0f, 2.25f, -7.43f), Quaternion.identity, wideWarningSignage: true));
            ctx.allVents.Add(BuildFogVent("FogVent_F19_NorthStack", ctx.vents, new Vector3(-6.5f, 2.25f, 7.83f), Quaternion.Euler(0f, 180f, 0f), wideWarningSignage: true));

            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F19_Elevator", ctx.signs, new Vector3(-13.6f, 2.70f, -6.0f), Quaternion.Euler(0f, 90f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F19_East", ctx.signs, new Vector3(13.82f, 1.82f, 5.6f), Quaternion.Euler(0f, -90f, 0f)));
            ctx.allExitSigns.Add(BuildExitSign("ExitSign_F19_North", ctx.signs, new Vector3(-2.0f, 1.82f, 11.82f), Quaternion.Euler(0f, 180f, 0f)));

            UseAct1Theme();
            return ctx.Finish($"{PrefabDir}/Floor_19.prefab");
        }
    }
}

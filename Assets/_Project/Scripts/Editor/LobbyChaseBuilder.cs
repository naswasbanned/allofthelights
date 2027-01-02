using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights.Editor
{
    public static partial class GreyboxCoreLoopBuilder
    {
        // =========================================================================
        // THE CHASE AT THE END OF ACT 2 (LobbyChase)
        // Hidden until the power fails, then it takes the place of the west wall of the Lobby?.
        //   A  z = -6,  x -14 .. -42   the lobby again and again: desk, sofa, clock, painting, a little more wrong each time. It seems to go straight on, until bricks close it.
        //   B  x = -42.4, z -6 .. 14   round the corner: hotel doors that are shaken from inside, a ceiling lamp comes down
        //   C  z = 14,  x -42 .. -76   no light but the lift, mannequins on both sides
        // Materials are taken from the finished hall or loaded from disk, so it also works on a prefab that already exists (menu below).
        // =========================================================================
        private const string ChasePromptFont = "Assets/_Project/Resources/Fonts/IBMPlexSans-SemiBold.ttf";
        private const string ChaseProps = "Assets/_Project/Models/Props_Tier3/", ChaseFurniture = "Assets/_Project/Models/Furniture_V2/", ChaseDetails = "Assets/_Project/Models/Act5_Details/";

        internal static void AddLobbyChase(GameObject root)
        {
            const float X0 = -14f, Za = -6f, Xb = -42.4f, Zc = 14f, X1 = -76f, XBait = -64f, Ha = 2.6f, Hb = 2.2f, Hc = 2.6f, XBricks = -45.0f;
            const float T = WallT, T2 = WallT * 0.5f;
            var env = root.transform.Find("Environment"); var horror = root.transform.Find("HorrorReveals");
            Material Of(string path) { var t = root.transform.Find(path); return t != null ? t.GetComponent<Renderer>().sharedMaterial : null; }
            Material Mat(string file) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/{file}.mat");
            Material wall = Of("Environment/Wall_South_W"), trim = Of("Environment/Wall_South_W_Baseboard"), accent = Of("Environment/Wall_South_W_AeroStripe"),
                     floor = Of("Environment/FloorSlab"), ceiling = Of("Environment/CeilingSlab"), rug = Of("Props/LobbyRug_Center"),
                     panel = Of("LobbyLights/LobbyFix_1"), housing = Of("LobbyLights/LobbyFixHousing_1"), bricks = Of("Environment/SouthWindow_BrickSeal/Wall_BrickSeal_South"),
                     door = Mat("Mat_Door"), frame = Mat("Mat_DoorFrame"), exitFace = Mat("Mat_ExitSignFace"), brass = Mat("Mat_ElevatorBrassTrim");

            var old = root.transform.Find("ChaseCorridor");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var corridor = new GameObject("ChaseCorridor");
            corridor.transform.SetParent(root.transform, false);
            Transform Group(string name) { var g = new GameObject(name).transform; g.SetParent(corridor.transform, false); return g; }
            Transform shell = Group("Shell"), dressing = Group("Dressing"), light = Group("Lights"), events = Group("Events");

            // the hall's own west wall gives way
            var hidden = new List<GameObject>();
            foreach (Transform t in env)
                if (t.name.StartsWith("Wall_West_") || t.name.StartsWith("Header_Elevator") || t.name.StartsWith("Header_Stairs") || t.name == "LockedExitStairs") hidden.Add(t.gameObject);

            void Segment(string name, float a, float b, float at, bool alongX)
            {
                float mid = (a + b) * 0.5f, len = Mathf.Abs(b - a), t = alongX ? T : T - 0.004f, th = alongX ? 0f : -0.004f;
                void Strip(string part, float y, float h, float extra, Material m)
                    => CreateBox($"{name}_{part}", shell, alongX ? new Vector3(mid, y, at) : new Vector3(at, y, mid), alongX ? new Vector3(len - 0.004f, h, t + extra) : new Vector3(t + extra, h, len - 0.004f), m, collider: false);
                CreateBox(name, shell, alongX ? new Vector3(mid, WallH * 0.5f, at) : new Vector3(at, WallH * 0.5f, mid), alongX ? new Vector3(len, WallH, t) : new Vector3(t, WallH, len), wall);
                Strip("Baseboard", (0.122f + th) * 0.5f, 0.122f + th, 0.032f, trim);
                Strip("Crown", WallH - (0.082f + th) * 0.5f, 0.082f + th, 0.032f, trim);
                Strip("AeroStripe", 1.12f, 0.056f + th, 0.024f, accent);
            }
            void Slabs(string name, float xa, float xb, float za, float zb)
            {
                Vector3 mid = new Vector3((xa + xb) * 0.5f, 0f, (za + zb) * 0.5f), size = new Vector3(Mathf.Abs(xb - xa), 0.2f, Mathf.Abs(zb - za));
                CreateBox($"{name}_Floor", shell, mid + Vector3.down * 0.1f, size, floor);
                CreateBox($"{name}_Ceiling", shell, mid + Vector3.up * (WallH + 0.1f), size, ceiling);
            }

            // ---- A: throat and hall, with the false continuation behind the bricks
            Segment("ChaseThroat_Wall_S", -13f, Za - Ha, X0, false);
            Segment("ChaseThroat_Wall_N", Za + Ha, 1f, X0, false);
            float[] cutS = { X0 - 0.12f, -26f, -38f, -50f, XBait };
            for (int i = 0; i < 4; i++) Segment($"ChaseA_S_{i + 1}", cutS[i + 1], cutS[i], Za - Ha - T2, true);
            Segment("ChaseA_N_1", -27f, X0 - 0.12f, Za + Ha + T2, true);
            Segment("ChaseA_N_2", Xb + Hb, -27f, Za + Ha + T2, true);
            Segment("ChaseA_N_Bait", XBait, Xb - Hb, Za + Ha + T2, true);
            Segment("ChaseA_End", Za - Ha - T, Za + Ha + T, XBait - T2, false);
            for (int i = 0; i < 4; i++) Slabs($"ChaseA_{i + 1}", cutS[i], i == 3 ? XBait - T : cutS[i + 1], Za - Ha - T, Za + Ha + T);
            // ---- B
            float zb0 = Za + Ha + T, zb1 = Zc - Hc - T;
            Segment("ChaseB_E_1", zb0, 5f, Xb + Hb + T2, false); Segment("ChaseB_E_2", 5f, Zc + Hc + T, Xb + Hb + T2, false);
            Segment("ChaseB_W", zb0, Zc - Hc, Xb - Hb - T2, false);
            Slabs("ChaseB", Xb - Hb - T, Xb + Hb + T, zb0, zb1);
            // ---- C, with the same opening for the lift as on every floor
            Segment("ChaseC_S_1", -60f, Xb - Hb - T, Zc - Hc - T2, true); Segment("ChaseC_S_2", X1 - T2, -60f, Zc - Hc - T2, true);
            Segment("ChaseC_N_1", -58f, Xb + Hb, Zc + Hc + T2, true); Segment("ChaseC_N_2", X1 - T2, -58f, Zc + Hc + T2, true);
            Slabs("ChaseC_1", Xb + Hb + T, -58f, zb1, Zc + Hc + T); Slabs("ChaseC_2", -58f, X1 - T2, zb1, Zc + Hc + T);
            Segment("ChaseEnd_Wall_S", Zc - Hc - T, Zc - 1.0f, X1, false);
            Segment("ChaseEnd_Wall_N", Zc + 1.0f, Zc + Hc + T, X1, false);
            CreateBox("ChaseEnd_Header_Elevator", shell, new Vector3(X1, 2.8f, Zc), new Vector3(T - 0.008f, 0.8f, 2.04f), wall);
            CreateBox("ChaseEnd_Header_Elevator_Crown", shell, new Vector3(X1, WallH - 0.037f, Zc), new Vector3(T + 0.020f, 0.074f, 2.04f), trim, collider: false);

            void Rug(string name, float xa, float xb, float za, float zb) => CreateBox(name, dressing, new Vector3((xa + xb) * 0.5f, 0.008f, (za + zb) * 0.5f), new Vector3(Mathf.Abs(xb - xa), 0.016f, Mathf.Abs(zb - za)), rug, collider: false);
            Rug("ChaseRug_A", X0 - 0.6f, Xb + 1.05f, Za - 1.05f, Za + 1.05f); Rug("ChaseRug_Bait", Xb - 1.05f, XBait + 0.6f, Za - 1.05f, Za + 1.05f);
            Rug("ChaseRug_B", Xb - 1.05f, Xb + 1.05f, Za - 1.05f, Zc + 1.05f); Rug("ChaseRug_C", Xb - 1.05f, X1 + 0.6f, Zc - 1.05f, Zc + 1.05f);
            void Pillar(float x, float z, bool alongX) => CreateBox($"ChasePilaster_{x:F0}_{z:F0}", dressing, new Vector3(x, (WallH - 0.01f) * 0.5f, z), alongX ? new Vector3(0.46f, WallH - 0.01f, 0.14f) : new Vector3(0.14f, WallH - 0.01f, 0.46f), wall, collider: false, castShadows: false);
            foreach (float x in new[] { -15.2f, -25.2f, -34.2f, -49.2f, -56.2f }) { Pillar(x, Za - Ha + 0.05f, true); Pillar(x, Za + Ha - 0.05f, true); }
            foreach (float x in new[] { -47f, -52f, -57f, -62f, -67f, -72f }) { Pillar(x, Zc - Hc + 0.05f, true); Pillar(x, Zc + Hc - 0.05f, true); }

            // ---- lamps
            var lamps = new List<Light>(); var fixtures = new List<Renderer>(); var lampAt = new List<float>();
            Transform falling = null; int fallingIndex = -1;
            Vector3[] way = { new Vector3(5.15f, 0f, Za), new Vector3(Xb, 0f, Za), new Vector3(Xb, 0f, Zc), new Vector3(X1 - 1.5f, 0f, Zc) };
            float l1 = way[0].x - way[1].x, l2 = l1 + (Zc - Za);
            void Lamp(float x, float z, float at, bool alongX, bool real, bool falls = false)
            {
                int n = fixtures.Count + 1;
                var body = new GameObject($"ChaseLamp_{n}").transform; body.SetParent(light, false); body.localPosition = new Vector3(x, 3.08f, z);
                Vector3 S(float a, float h, float b) => alongX ? new Vector3(a, h, b) : new Vector3(b, h, a);
                CreateBox("Housing", body, new Vector3(0f, 0.05f, 0f), S(1.55f, 0.08f, 0.62f), housing, collider: false);
                fixtures.Add(CreateBox("Panel", body, Vector3.zero, S(1.40f, 0.06f, 0.48f), panel, collider: false).GetComponent<Renderer>());
                lampAt.Add(at); lamps.Add(null);
                if (falls) { falling = body; fallingIndex = n - 1; }
                if (!real) return;
                var go = new GameObject($"ChaseLight_{n}");
                go.transform.SetParent(light, false);
                go.transform.localPosition = new Vector3(x, 2.98f, z);
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var l = go.AddComponent<Light>();
                LightingStandards.ApplyZeroLeakSpot(l, Color.Lerp(ArtPalette.LightOffice, ArtPalette.LightElevatorCabin, 0.55f), 28f, 10.5f, LightingStandards.LobbySpotAngle, LightingStandards.LobbyInnerSpotAngle,
                    LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
                lamps[n - 1] = l;
            }
            foreach (float x in new[] { -17.4f, -23.6f, -29.9f, -36.1f, Xb }) Lamp(x, Za, way[0].x - x, true, true);
            Lamp(-50.5f, Za, -1f, true, true); Lamp(-58f, Za, -1f, true, true);
            Lamp(Xb, 1f, l1 + 7f, false, true); Lamp(Xb, 7f, l1 + 13f, false, true, falls: true); Lamp(Xb, Zc, l2, false, true);
            foreach (float x in new[] { -50f, -57f, -64f, -71f }) Lamp(x, Zc, l2 + (Xb - x), true, false);

            // ---- one light for the figure
            var glowGo = new GameObject("ChaseFigureLight");
            glowGo.transform.SetParent(light, false);
            glowGo.transform.localPosition = new Vector3(X0 - 1f, 2.9f, Za);
            glowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var glow = glowGo.AddComponent<Light>();
            LightingStandards.ApplyZeroLeakSpot(glow, new Color(0.80f, 0.84f, 0.80f), 16f, 5.5f, 62f, 24f, LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);

            // ---- things
            EnsurePropsLoaded();
            GameObject Fbx(string path, string name, float x, float y, float z, Vector3 euler, bool solid = false, float scale = 1f)
            {
                var g = Act5RealmGeometryUtil.SpawnFbxProp(dressing, path + ".fbx", name, new Vector3(x, y, z), 0f, scale, null, solid, euler);
                if (g == null) Debug.LogWarning($"[LobbyChaseBuilder] {path} missing");
                return g;
            }
            void Chair(string name, float x, float y, float z, Vector3 euler) => SpawnReusableProp(_props.chair, name, dressing, new Vector3(x, y, z), Quaternion.Euler(euler), keepColliders: false);
            void Desk(string name, float x, float z, float yaw, bool toppled) => SpawnReusableProp(_props.desk, name, dressing, new Vector3(x, toppled ? 0.40f : 0f, z), toppled ? Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(90f, 0f, 0f) : Quaternion.Euler(0f, yaw, 0f));
            var watchers = new List<Transform>();
            void Watcher(float x, float z, float yaw, int kind)
            {
                var m = SpawnMannequin($"ChaseWatcher_{watchers.Count + 1}", events, new Vector3(x, 0f, z), yaw, kind);
                if (m == null) return;
                foreach (var c in m.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                var body = m.AddComponent<CapsuleCollider>(); body.center = new Vector3(0f, 0.8f, 0f); body.radius = 0.2f; body.height = 1.6f;
                watchers.Add(m.transform);
            }
            void BrickWindow(string name, float x, float width, float bottom, float top, bool south)
            {
                float z = south ? Za - Ha : Za + Ha, s = south ? 1f : -1f, h = top - bottom, y = (top + bottom) * 0.5f;
                CreateBox(name, dressing, new Vector3(x, y, z + s * 0.015f), new Vector3(width, h, 0.05f), bricks, collider: false);
                CreateBox(name + "_Top", dressing, new Vector3(x, top + 0.04f, z + s * 0.03f), new Vector3(width + 0.18f, 0.09f, 0.10f), trim, collider: false);
                CreateBox(name + "_Sill", dressing, new Vector3(x, bottom - 0.04f, z + s * 0.05f), new Vector3(width + 0.22f, 0.07f, 0.16f), trim, collider: false, castShadows: true);
                for (int k = -1; k <= 1; k += 2) CreateBox($"{name}_Side{k}", dressing, new Vector3(x + k * (width * 0.5f + 0.045f), y, z + s * 0.03f), new Vector3(0.09f, h, 0.10f), trim, collider: false);
            }
            const float S0 = Za - Ha, N0 = Za + Ha;       // inner faces of the two long walls
            string reception = ChaseFurniture + "Furn_ReceptionDesk_Compact_V2", sofa = ChaseFurniture + "Furn_LoungeSofa_V2", clock = ChaseProps + "Prop_WallClock_V2", plant = ChaseProps + "Prop_PottedPlant_V2", painting = ChaseDetails + "Prop_F26_TiltedPainting";

            // first time: as if nothing had happened. The receptionist has its back to you
            Fbx(reception, "ChaseDesk_1", -20.4f, 0f, S0 + 1.15f, Vector3.zero, true);
            Watcher(-20.4f, S0 + 0.34f, 180f, 1);
            Fbx(clock, "ChaseClock_1", -20.4f, 1.95f, S0, Vector3.zero, false, 1.25f);
            Fbx(sofa, "ChaseSofa_1", -20.4f, 0f, N0 - 0.50f, new Vector3(0f, 180f, 0f), true, 0.78f);
            Fbx(painting, "ChasePainting_1", -20.4f, 1.85f, N0, new Vector3(0f, 180f, 0f), false, 0.8f);
            Fbx(plant, "ChasePlant_1a", -17.6f, 0f, N0 - 0.45f, Vector3.zero, true); Fbx(plant, "ChasePlant_1b", -22.7f, 0f, S0 + 0.5f, new Vector3(0f, 70f, 0f), true);
            BrickWindow("ChaseWindow_1", -25.2f - 1.9f, 1.5f, 1.0f, 2.3f, true);

            // second time: everything a little off, and it faces you
            Fbx(reception, "ChaseDesk_2", -29.6f, 0f, S0 + 1.25f, new Vector3(0f, 11f, 0f), true);
            Watcher(-29.8f, S0 + 0.34f, 180f, 1);
            Fbx(clock, "ChaseClock_2", -29.6f, 2.42f, S0, new Vector3(0f, 0f, 180f), false, 1.25f);
            Fbx(sofa, "ChaseSofa_2", -29.8f, 0f, N0 - 0.52f, new Vector3(0f, 3f, 0f), true, 0.78f);
            Fbx(painting, "ChasePainting_2", -29.8f, 1.85f, N0, new Vector3(0f, 180f, 17f), false, 0.8f);
            Fbx(plant, "ChasePlant_2", -32.0f, 0.30f, N0 - 0.75f, new Vector3(0f, 40f, 86f));
            Chair("ChaseChair_2", -27.6f, 0f, N0 - 0.55f, new Vector3(0f, 0f, 0f));
            Watcher(-26.3f, S0 + 0.42f, 180f, 0);
            BrickWindow("ChaseWindow_2", -33.2f, 1.9f, 0.8f, 2.5f, false);

            // third time: wrecked, the clocks have multiplied, and the receptionist stands in the way
            Fbx(reception, "ChaseDesk_3", -37.2f, 0.57f, S0 + 0.95f, new Vector3(90f, 12f, 0f), true);
            Chair("ChaseChair_3a", -36.0f, 0.30f, S0 + 1.9f, new Vector3(0f, 70f, 90f)); Chair("ChaseChair_3b", -38.9f, 0.30f, S0 + 1.1f, new Vector3(0f, -25f, -90f));
            Watcher(-38.2f, Za - 0.25f, -90f, 1);
            Fbx(sofa, "ChaseSofa_3", -36.3f, 0.48f, N0 - 0.42f, new Vector3(-90f, 180f, 0f), true, 0.78f);
            Vector3[] clocks = { new(-35.9f, 2.05f, 20f), new(-36.5f, 2.42f, -35f), new(-37.0f, 1.85f, 95f), new(-37.6f, 2.35f, 170f), new(-38.1f, 1.95f, -110f), new(-38.6f, 2.50f, 60f) };
            for (int i = 0; i < clocks.Length; i++) Fbx(clock, $"ChaseClock_3_{i + 1}", clocks[i].x, clocks[i].y, S0, new Vector3(0f, 0f, clocks[i].z), false, 1.0f + 0.16f * (i % 3));
            Fbx(ChaseProps + "Prop_PaperStack_V2", "ChasePapers_3", -38.9f, 0.02f, Za + 1.7f, new Vector3(0f, 33f, 0f));
            BrickWindow("ChaseWindow_3", -40.9f, 2.9f, 0.5f, 2.8f, true);
            // behind the bricks: a way out that never was
            void ExitSign(string name, Vector3 at, float yaw)
            {
                var g = new GameObject(name).transform; g.SetParent(dressing, false); g.localPosition = at; g.localRotation = Quaternion.Euler(0f, yaw, 0f);
                CreateBox("SignHousing", g, Vector3.zero, new Vector3(0.92f, 0.28f, 0.12f), trim, collider: false);
                CreateBox("MountRod_L", g, new Vector3(-0.34f, 0.28f, 0f), new Vector3(0.03f, 0.32f, 0.03f), frame, collider: false); CreateBox("MountRod_R", g, new Vector3(0.34f, 0.28f, 0f), new Vector3(0.03f, 0.32f, 0.03f), frame, collider: false);
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "SignFace"; q.transform.SetParent(g, false); q.transform.localPosition = new Vector3(0f, 0f, -0.068f); q.transform.localScale = new Vector3(0.84f, 0.22f, 1f);
                q.GetComponent<Renderer>().sharedMaterial = exitFace; q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; Object.DestroyImmediate(q.GetComponent<Collider>());
            }
            Transform DoorPanel(string name, Vector3 at, float yaw, bool moves)
            {
                var g = new GameObject(name).transform; g.SetParent(moves ? events : dressing, false); g.localPosition = at; g.localRotation = Quaternion.Euler(0f, yaw, 0f);      // +z points into the corridor
                CreateBox("Frame_L", g, new Vector3(-0.56f, 1.09f, 0.02f), new Vector3(0.11f, 2.18f, 0.10f), frame, collider: false, castShadows: true); CreateBox("Frame_R", g, new Vector3(0.56f, 1.09f, 0.02f), new Vector3(0.11f, 2.18f, 0.10f), frame, collider: false, castShadows: true);
                CreateBox("Frame_Top", g, new Vector3(0f, 2.22f, 0.02f), new Vector3(1.23f, 0.11f, 0.10f), frame, collider: false, castShadows: true);
                CreateBox("Dark", g, new Vector3(0f, 1.085f, 0.004f), new Vector3(1.01f, 2.17f, 0.012f), frame, collider: false);
                var hinge = new GameObject("Hinge").transform; hinge.SetParent(g, false); hinge.localPosition = new Vector3(-0.50f, 0f, 0.035f);
                CreateBox("Leaf", hinge, new Vector3(0.50f, 1.08f, 0f), new Vector3(1.0f, 2.13f, 0.045f), door, collider: false);
                CreateBox("Plate", hinge, new Vector3(0.50f, 1.62f, 0.026f), new Vector3(0.15f, 0.075f, 0.01f), brass, collider: false);
                CreateBox("Handle", hinge, new Vector3(0.90f, 1.02f, 0.05f), new Vector3(0.13f, 0.028f, 0.03f), brass, collider: false); CreateBox("HandlePlate", hinge, new Vector3(0.93f, 1.02f, 0.027f), new Vector3(0.055f, 0.20f, 0.01f), brass, collider: false);
                return hinge;
            }
            DoorPanel("ChaseBaitDoor", new Vector3(XBait, 0f, Za), 90f, false); ExitSign("ChaseBaitExit", new Vector3(XBait + 0.5f, 2.72f, Za), -90f);
            Fbx(plant, "ChasePlant_Bait", -52.5f, 0f, S0 + 0.5f, Vector3.zero); Fbx(sofa, "ChaseSofa_Bait", -54f, 0f, N0 - 0.50f, new Vector3(0f, 180f, 0f), false, 0.78f);

            // ---- B: hotel doors. Three of them are shaken from inside
            float e0 = Xb + Hb, w0 = Xb - Hb;
            var shaken = new List<Transform>();
            DoorPanel("ChaseDoor_E1", new Vector3(e0, 0f, -1.2f), -90f, false); shaken.Add(DoorPanel("ChaseDoor_W1", new Vector3(w0, 0f, 0.6f), 90f, true));
            shaken.Add(DoorPanel("ChaseDoor_E2", new Vector3(e0, 0f, 3.4f), -90f, true)); DoorPanel("ChaseDoor_W2", new Vector3(w0, 0f, 5.2f), 90f, false);
            DoorPanel("ChaseDoor_E3", new Vector3(e0, 0f, 8.0f), -90f, false); shaken.Add(DoorPanel("ChaseDoor_W3", new Vector3(w0, 0f, 9.6f), 90f, true));
            Fbx(painting, "ChasePainting_B1", w0, 1.75f, -1.6f, new Vector3(0f, 90f, -9f), false, 0.7f); Fbx(painting, "ChasePainting_B2", e0, 1.75f, 5.9f, new Vector3(0f, -90f, 24f), false, 0.7f);
            Fbx(ChaseProps + "Prop_WaterCooler_V2", "ChaseCooler_B", e0 - 0.3f, 0f, 1.2f, new Vector3(0f, -90f, 0f), true);
            Fbx(ChaseDetails + "Prop_Act2_ArchiveBoxStack", "ChaseBoxes_B", w0 + 0.5f, 0f, 7.6f, new Vector3(0f, 78f, 0f), true);
            Fbx(ChaseProps + "Prop_WetFloorSign_V2", "ChaseWetFloor_B", Xb - 0.9f, 0f, -2.3f, new Vector3(0f, 15f, 0f));
            Chair("ChaseChair_B", e0 - 0.75f, 0.30f, 5.2f, new Vector3(0f, 140f, 90f));
            Fbx(plant, "ChasePlant_B", e0 - 0.5f, 0f, Zc + Hc - 0.5f, Vector3.zero);

            // ---- furniture that gets in the way. One side always stays free
            var hazards = new List<ChaseHazard>();
            AudioClip Sfx(string clip) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/SFX/{clip}.wav");
            void Hazard(string name, GameObject thing, Vector3 foot, ChaseHazard.Move move, float ahead, float warning, float seconds, Vector3 travel, Vector3 axis, float degrees)
            {
                if (thing == null) return;
                var g = new GameObject(name); g.transform.SetParent(events, false); g.transform.localPosition = foot;
                thing.transform.SetParent(g.transform, true);
                var h = g.AddComponent<ChaseHazard>();
                var hs = new SerializedObject(h);
                hs.FindProperty("move").enumValueIndex = (int)move; hs.FindProperty("ahead").floatValue = ahead; hs.FindProperty("warning").floatValue = warning; hs.FindProperty("seconds").floatValue = seconds;
                hs.FindProperty("travel").vector3Value = travel; hs.FindProperty("axis").vector3Value = axis; hs.FindProperty("degrees").floatValue = degrees;
                hs.FindProperty("scrape").objectReferenceValue = Sfx("SFX_FurnitureScrape"); hs.FindProperty("rattle").objectReferenceValue = Sfx("SFX_FurnitureRattle"); hs.FindProperty("groan").objectReferenceValue = Sfx("SFX_FurnitureGroan"); hs.FindProperty("crash").objectReferenceValue = Sfx("SFX_FurnitureCrash");
                hs.FindProperty("body").objectReferenceValue = thing.GetComponentInChildren<Collider>(true);
                hs.ApplyModifiedPropertiesWithoutUndo();
                hazards.Add(h);
            }
            // A: a sofa sweeps from right to left, then a shelf comes down from the left wall
            Hazard("ChaseHazard_Sofa", Fbx(sofa, "Sofa", -25.0f, 0f, N0 - 0.50f, new Vector3(0f, 180f, 0f), true, 0.78f), new Vector3(-25.0f, 0f, N0 - 0.50f), ChaseHazard.Move.Slide, 9.8f, 0.30f, 1.0f, new Vector3(0f, 0f, -3.25f), Vector3.up, 0f);
            Hazard("ChaseHazard_Shelf", Fbx(ChaseFurniture + "Furn_ArchiveShelf_V2", "Shelf", -33.2f, 0f, S0 + 0.36f, Vector3.zero, true), new Vector3(-33.2f, 0f, S0 + 0.69f), ChaseHazard.Move.Topple, 9.5f, 0.35f, 0.62f, Vector3.zero, Vector3.right, 89f);
            // B: a desk that will not stand still, then a locker comes down from the right
            var swaying = SpawnReusableProp(_props.desk, "Desk", dressing, new Vector3(Xb, 0f, 2.4f), Quaternion.identity, keepColliders: false);
            if (swaying != null) { var box = swaying.AddComponent<BoxCollider>(); box.center = new Vector3(0f, 0.38f, 0f); box.size = new Vector3(1.6f, 0.76f, 0.8f); }
            Hazard("ChaseHazard_Desk", swaying, new Vector3(Xb, 0f, 2.4f), ChaseHazard.Move.Sway, 30f, 0f, 3.6f, new Vector3(1.05f, 0f, 0f), Vector3.up, 0f);
            Hazard("ChaseHazard_Locker", Fbx(ChaseFurniture + "Furn_TallLocker_V2", "Locker", e0 - 0.30f, 0f, 10.0f, Vector3.zero, true, 0.70f), new Vector3(e0 - 0.58f, 0f, 10.0f), ChaseHazard.Move.Topple, 9.0f, 0.35f, 0.62f, Vector3.zero, Vector3.forward, 89f);
            // C: a table that closes the free side and opens the other, and one last sofa from left to right
            Hazard("ChaseHazard_Table", Fbx(ChaseFurniture + "Furn_ConferenceTable_V2", "Table", -57.0f, 0f, Zc + Hc - 1.72f, new Vector3(0f, 90f, 0f), true, 0.90f), new Vector3(-57.0f, 0f, Zc + Hc - 1.72f), ChaseHazard.Move.Slide, 10.0f, 0.35f, 0.75f, new Vector3(0f, 0f, -1.76f), Vector3.up, 0f);
            Hazard("ChaseHazard_Sofa_2", Fbx(sofa, "Sofa", -67.0f, 0f, Zc - Hc + 0.50f, Vector3.zero, true, 0.78f), new Vector3(-67.0f, 0f, Zc - Hc + 0.50f), ChaseHazard.Move.Slide, 9.8f, 0.30f, 1.0f, new Vector3(0f, 0f, 3.1f), Vector3.up, 0f);

            // ---- C: a guard of honour in the dark
            float[] rows = { -49.5f, -54.5f, -59.5f, -64.5f, -69.5f };
            var twin = AssetDatabase.LoadAssetAtPath<GameObject>(WeepingAngelSetupBuilder.WeepingAngelPrefabPath)?.transform.Find("Visual_Lunge");
            for (int i = 0; i < rows.Length; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = rows[i] - (s > 0 ? 0.4f : 0f), z = Zc + s * 2.0f;
                    if (i < 3 || twin == null) { Watcher(x, z, s < 0 ? 0f : 180f, i + (s > 0 ? 1 : 0)); continue; }
                    // the last ones look like the thing that is running behind you, and stand with their backs to you
                    var copy = Object.Instantiate(twin.gameObject, events, false);
                    copy.name = $"ChaseWatcher_{watchers.Count + 1}"; copy.SetActive(true);
                    copy.transform.localPosition = new Vector3(x, 0f, z); copy.transform.localRotation = Quaternion.Euler(0f, -90f, 0f); copy.transform.localScale = Vector3.one * 1.08f;
                    copy.GetComponentInChildren<MeshFilter>(true).sharedMesh = StillMannequinMesh(twin.GetComponentInChildren<MeshFilter>(true).sharedMesh);
                    foreach (var c in copy.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                    var body = copy.AddComponent<CapsuleCollider>(); body.center = new Vector3(0f, 0.8f, 0f); body.radius = 0.2f; body.height = 1.6f;
                    watchers.Add(copy.transform);
                }
            // emergency lights, one over the lift and one half way: everything in the last stretch is a silhouette against them
            var reds = new List<Light>(); var redLenses = new List<Renderer>();
            void Red(string name, float x, float y, float power, bool hanging)
            {
                if (hanging) { CreateBox(name + "_Rod", light, new Vector3(x, WallH - 0.06f, Zc), new Vector3(0.04f, 0.12f, 0.04f), frame, collider: false); CreateBox(name + "_Mount", light, new Vector3(x, WallH - 0.17f, Zc), new Vector3(0.12f, 0.15f, 0.44f), frame, collider: false); redLenses.Add(CreateBox(name + "_Lens", light, new Vector3(x + 0.07f, WallH - 0.17f, Zc), new Vector3(0.05f, 0.10f, 0.36f), panel, collider: false).GetComponent<Renderer>()); }
                else { CreateBox(name + "_Mount", light, new Vector3(X1 + T2 + 0.05f, 3.02f, Zc), new Vector3(0.10f, 0.15f, 0.44f), frame, collider: false); redLenses.Add(CreateBox(name + "_Lens", light, new Vector3(X1 + T2 + 0.12f, 3.02f, Zc), new Vector3(0.05f, 0.10f, 0.36f), panel, collider: false).GetComponent<Renderer>()); }
                var go = new GameObject(name);
                go.transform.SetParent(light, false);
                go.transform.localPosition = new Vector3(x + (hanging ? 0.22f : 0f), y, Zc);
                go.transform.localRotation = Quaternion.LookRotation(new Vector3(1f, -0.16f, 0f));
                var l = go.AddComponent<Light>();
                LightingStandards.ApplyZeroLeakSpot(l, new Color(1f, 0.16f, 0.10f), power, 24f, 84f, 40f, LightShadows.Soft, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
                reds.Add(l);
            }
            Red("ChaseEmergency_Lift", X1 + 0.55f, 2.86f, 150f, false); Red("ChaseEmergency_Mid", -60.5f, 2.90f, 130f, true);
            // claw marks around the lift
            var scratches = ChaseScratchMaterial();
            void Scratch(string name, Vector3 at, Quaternion turn, float w, float h)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = name; q.transform.SetParent(dressing, false); q.transform.localPosition = at; q.transform.localRotation = turn; q.transform.localScale = new Vector3(w, h, 1f);
                var r = q.GetComponent<Renderer>(); r.sharedMaterial = scratches; r.shadowCastingMode = ShadowCastingMode.Off; Object.DestroyImmediate(q.GetComponent<Collider>());
            }
            Scratch("ChaseScratch_N", new Vector3(X1 + T2 + 0.006f, 1.55f, Zc + 1.85f), Quaternion.Euler(0f, -90f, 0f), 1.3f, 1.5f); Scratch("ChaseScratch_S", new Vector3(X1 + T2 + 0.006f, 1.35f, Zc - 1.80f), Quaternion.Euler(0f, -90f, 12f), -1.2f, 1.6f);
            Scratch("ChaseScratch_B1", new Vector3(w0 + 0.006f, 1.4f, 7.4f), Quaternion.Euler(0f, -90f, 74f), 1.3f, 1.9f); Scratch("ChaseScratch_A3", new Vector3(-34.9f, 1.5f, S0 + 0.006f), Quaternion.Euler(0f, 180f, 8f), 1.1f, 1.5f);

            // ---- the bricks: rows in their closed position
            var rowsOfBricks = new List<Transform>();
            const int Rows = 8;
            for (int i = 0; i < Rows; i++)
                rowsOfBricks.Add(CreateBox($"ChaseBrickRow_{i + 1}", events, new Vector3(XBricks - 0.006f * (i % 2), WallH * (i + 0.5f) / Rows, Za), new Vector3(0.34f, WallH / Rows, Ha * 2f), bricks, collider: false, castShadows: true).transform);
            var brickBlocker = new GameObject("ChaseBrickBlocker");
            brickBlocker.transform.SetParent(events, false); brickBlocker.transform.localPosition = new Vector3(XBricks, WallH * 0.5f, Za);
            brickBlocker.AddComponent<BoxCollider>().size = new Vector3(0.34f, WallH, Ha * 2f);
            brickBlocker.SetActive(false);

            // keeps the player in the cabin while the doors close
            var blocker = new GameObject("ChaseDoorBlocker");
            blocker.transform.SetParent(events, false);
            blocker.transform.localPosition = new Vector3(X1 - 1.5f + 1.72f, 1.3f, Zc);
            blocker.AddComponent<BoxCollider>().size = new Vector3(0.2f, 2.6f, 2.3f);
            blocker.SetActive(false);

            // the wall of the shaft: comes down in the doorway when the lift leaves its floor (Torn)
            CreateBox("ChaseShaftWall", events, new Vector3(X1 - 1.5f + 1.80f, 3.62f, Zc), new Vector3(0.06f, 2.2f, 2.04f), frame, collider: false, castShadows: true);

            // the other poses of the figure
            var figure = horror != null ? horror.Find("LobbyQ_ScareFigure") : null;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(WeepingAngelSetupBuilder.WeepingAngelPrefabPath);
            foreach (string pose in new[] { "Visual_Weeping", "Visual_Still" })
            {
                var from = source != null ? source.transform.Find(pose == "Visual_Still" ? "Visual_Lunge" : pose) : null;
                if (figure == null || from == null) continue;
                var was = figure.Find(pose);
                if (was != null) Object.DestroyImmediate(was.gameObject);
                var visual = Object.Instantiate(from.gameObject, figure, false);
                visual.name = pose;
                if (pose == "Visual_Still") visual.GetComponentInChildren<MeshFilter>(true).sharedMesh = StillMannequinMesh(from.GetComponentInChildren<MeshFilter>(true).sharedMesh);
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
                visual.SetActive(false);
            }
            ChaseHand hand = BuildChaseHand(events, "ChaseHand", source), doorHand = BuildChaseHand(events, "ChaseDoorHand", source);
            ChaseGrabber grabber = BuildChaseGrabber(events, source);
            BuildLiftArm(source, grabber);
            corridor.SetActive(false);

            var chase = root.GetComponent<LobbyChase>();
            if (chase != null) Object.DestroyImmediate(chase);               // so that the tuning in the script is what counts
            chase = root.AddComponent<LobbyChase>();
            var so = new SerializedObject(chase);
            void List<U>(string field, List<U> items) where U : Object { var l = so.FindProperty(field); l.arraySize = items.Count; for (int i = 0; i < items.Count; i++) l.GetArrayElementAtIndex(i).objectReferenceValue = items[i]; }
            void Ref(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
            Ref("corridor", corridor); Ref("doorBlocker", blocker); Ref("figureLight", glow); Ref("brickBlocker", brickBlocker); Ref("fallingLamp", falling); List("emergencyLights", reds); List("emergencyLenses", redLenses);
            so.FindProperty("fallingLampIndex").intValue = fallingIndex;
            so.FindProperty("liftSpot").vector3Value = new Vector3(X1 - 1.5f, 0f, Zc);
            List("hiddenByCorridor", hidden); List("lamps", lamps); List("fixtures", fixtures); List("brickRows", rowsOfBricks); List("watchers", watchers); List("shakenDoors", shaken); List("hazards", hazards);
            Ref("grabber", grabber); Ref("hand", hand); Ref("doorHand", doorHand); Ref("promptFont", AssetDatabase.LoadAssetAtPath<Font>(ChasePromptFont));
            var at_ = so.FindProperty("lampAt"); at_.arraySize = lampAt.Count; for (int i = 0; i < lampAt.Count; i++) at_.GetArrayElementAtIndex(i).floatValue = lampAt[i];
            var way_ = so.FindProperty("way"); way_.arraySize = way.Length; for (int i = 0; i < way.Length; i++) way_.GetArrayElementAtIndex(i).vector3Value = way[i];
            foreach (var (field, clip) in new[] { ("chaseLoop", "SFX_LobbyChase_Loop"), ("lampPop", "SFX_LampPop"), ("doorShut", "SFX_LiftDoorShut"), ("brickSlam", "SFX_BrickSlam"), ("lampCrash", "SFX_LampCrash"), ("doorBang", "SFX_LiftDoorBang"), ("tugLoop", "SFX_LiftTug_Loop"), ("bump", "SFX_FurnitureCrash"), ("doorStall", "SFX_LiftDoorStall"), ("armSnap", "SFX_ArmSnap") })
                Ref(field, AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/SFX/{clip}.wav"));
            Ref("doorSlide", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_ElevatorDoorSlide_843022.mp3"));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Mannequin fingers in the style of the figure: tapered limbs and ball joints, hinged like a real finger so that they can close on the door
        private static ChaseHand BuildChaseHand(Transform parent, string name, GameObject figure)
        {
            Material white = null, dark = null;
            if (figure != null)
                foreach (var r in figure.transform.Find("Visual_Lunge").GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials) { if (m.name.Contains("Plaster")) white = m; else if (m.name.Contains("JointDark")) dark = m; }
            white = ChaseBoneMaterial(white);
            Mesh limb = ChaseLimbMesh("Mannequin_Limb", false), claw = ChaseLimbMesh("Mannequin_FingerTip", true);
            var ball = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var root = new GameObject(name); root.transform.SetParent(parent, false);
            GameObject Part(string part, Transform p, Mesh mesh, Material m, Vector3 at, Quaternion turn, Vector3 size)
            {
                var g = new GameObject(part); g.transform.SetParent(p, false); g.transform.localPosition = at; g.transform.localRotation = turn; g.transform.localScale = size;
                g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.On; return g;
            }
            Quaternion inward = Quaternion.LookRotation(Vector3.left);
            void Limb(Transform p, float radius, float length, Mesh shape = null) { Part("Limb", p, shape != null ? shape : limb, white, Vector3.zero, inward, new Vector3(radius * 1.25f, radius * 1.25f, length)); Part("Joint", p, ball, dark, Vector3.zero, Quaternion.identity, Vector3.one * (radius * 1.75f)); }
            var fingers = new List<Transform>(); var knuckles = new List<Transform>(); var tips = new List<Transform>();
            float[] middle = { 0.112f, 0.132f, 0.124f, 0.096f }, end = { 0.104f, 0.122f, 0.114f, 0.088f }, thick = { 0.0160f, 0.0165f, 0.0158f, 0.0138f }, height = { 0.082f, 0.030f, -0.022f, -0.070f };
            for (int i = 0; i < 4; i++)
            {
                // first joint outside, along the edge of the door; the second one just inside, and it turns onto the steel
                var f = new GameObject($"Finger_{i + 1}").transform; f.SetParent(root.transform, false); f.localPosition = new Vector3(0.135f, height[i], -thick[i] - 0.004f); f.localRotation = Quaternion.Euler(0f, 0f, (1.5f - i) * 1.5f);
                float through = 0.135f + thick[i] + 0.006f;
                Limb(f, thick[i] * 1.08f, through);
                var k = new GameObject("Knuckle").transform; k.SetParent(f, false); k.localPosition = new Vector3(-through, 0f, 0f);
                Limb(k, thick[i], middle[i]);
                var t = new GameObject("Tip").transform; t.SetParent(k, false); t.localPosition = new Vector3(-middle[i], 0f, 0f);
                Limb(t, thick[i] * 0.84f, end[i], claw);
                fingers.Add(f); knuckles.Add(k); tips.Add(t);
            }
            // the back of the hand: one bone to each finger, a thin plate under them, and a thumb
            Vector3 wristAt = new Vector3(0.250f, 0.004f, 0.030f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 to = new Vector3(0.128f, height[i], -thick[i] - 0.002f), from = wristAt + new Vector3(0f, height[i] * 0.30f, -0.006f);
                Part("Back", root.transform, limb, white, from, Quaternion.LookRotation(to - from), new Vector3(thick[i] * 1.20f, thick[i] * 1.20f, (to - from).magnitude));
            }
            Part("Plate", root.transform, limb, white, wristAt + new Vector3(0.006f, 0f, 0.012f), Quaternion.LookRotation(Vector3.left, Vector3.up), new Vector3(0.017f, 0.066f, 0.125f));
            Part("Wrist", root.transform, ball, dark, wristAt, Quaternion.identity, Vector3.one * 0.062f);
            var thumb = new GameObject("Thumb").transform; thumb.SetParent(root.transform, false); thumb.localPosition = new Vector3(0.205f, 0.050f, 0.012f);
            Limb(thumb, 0.0170f, 0.092f);
            var thumbTip = new GameObject("Tip").transform; thumbTip.SetParent(thumb, false); thumbTip.localPosition = new Vector3(-0.092f, 0f, 0f); thumbTip.localRotation = Quaternion.Euler(0f, 18f, 0f);
            Limb(thumbTip, 0.0150f, 0.098f, claw);
            var hand = root.AddComponent<ChaseHand>();
            var so = new SerializedObject(hand);
            void Fill(string field, List<Transform> items) { var l = so.FindProperty(field); l.arraySize = items.Count; for (int i = 0; i < items.Count; i++) l.GetArrayElementAtIndex(i).objectReferenceValue = items[i]; }
            so.FindProperty("wrist").vector3Value = wristAt + new Vector3(0.012f, 0f, 0f); so.FindProperty("thumb").objectReferenceValue = thumb; Fill("fingers", fingers); Fill("knuckles", knuckles); Fill("tips", tips);
            so.FindProperty("tap").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_FingerTap.wav");
            so.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);
            return hand;
        }

        /// <summary>
        /// The lunging mannequin taken apart: legs, torso, head, upper arms and forearms become separate pieces on joints. Its own stiff hands are cut off at the wrist; BuildChaseHand makes the ones that can close.
        /// </summary>
        private static ChaseGrabber BuildChaseGrabber(Transform parent, GameObject figure)
        {
            var lunge = figure != null ? figure.transform.Find("Visual_Lunge") : null;
            if (lunge == null) return null;
            var source = lunge.GetComponentInChildren<MeshFilter>(true); var materials = source.GetComponent<Renderer>().sharedMaterials;
            Mesh all = source.sharedMesh;
            Vector3[] v = all.vertices, n = all.normals; Vector4[] tan = all.tangents; Vector2[] uv = all.uv;
            int[] part = MannequinShells(all, out var box);

            Vector3 hip = new Vector3(0f, 0.92f, 0f), neck = new Vector3(0f, 1.43f, 0f);
            Vector3[] shoulder = { new(-0.15f, 1.35f, 0f), new(0.15f, 1.35f, 0f) }, elbow = { new(-0.26f, 1.245f, 0.145f), new(0.27f, 1.195f, 0.105f) }, wrist = { new(-0.185f, 1.37f, 0.355f), new(0.205f, 1.27f, 0.30f) };
            // 0 legs, 1 torso, 2 head, 3/4 upper arms, 5/6 forearms, -1 gone
            int Piece(int shell, Vector3 at)
            {
                Vector3 c = box[shell].center;
                for (int s = 0; s < 2; s++)
                {
                    if (c.x * (s * 2 - 1) < 0.13f || c.y < 1.13f || c.z < 0.02f) continue;
                    if (c.z <= 0.10f) return 3 + s;
                    Vector3 bone = (wrist[s] - elbow[s]).normalized;
                    if (Vector3.Dot(c - elbow[s], bone) < 0.03f && box[shell].size.magnitude < 0.12f) return -1;            // the ball at the elbow: would be pulled out of shape with the arm
                    return Vector3.Dot(at - wrist[s], bone) > 0.005f ? -1 : 5 + s;
                }
                return c.y < 0.86f ? 0 : c.y > 1.46f ? 2 : 1;
            }

            var root = new GameObject("ChaseGrabber").transform; root.SetParent(parent, false); root.localScale = Vector3.one * 1.34f;
            Transform Bone(string name, Transform p, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(p, false); t.localPosition = at; return t; }
            Transform torso = Bone("Torso", root, hip), head = Bone("Head", torso, neck - hip);
            Transform[] bones = { root, torso, head, Bone("UpperArm_L", root, shoulder[0]), Bone("UpperArm_R", root, shoulder[1]), Bone("ForeArm_L", root, elbow[0]), Bone("ForeArm_R", root, elbow[1]) };
            Vector3[] joint = { Vector3.zero, hip, neck, shoulder[0], shoulder[1], elbow[0], elbow[1] };
            Quaternion[] turn = { Quaternion.identity, Quaternion.identity, Quaternion.identity, Quaternion.LookRotation(elbow[0] - shoulder[0]), Quaternion.LookRotation(elbow[1] - shoulder[1]), Quaternion.LookRotation(wrist[0] - elbow[0]), Quaternion.LookRotation(wrist[1] - elbow[1]) };
            string[] file = { "Legs", "Torso", "Head", "UpperArm_L", "UpperArm_R", "ForeArm_L", "ForeArm_R" };
            for (int b = 0; b < bones.Length; b++)
            {
                var map = new Dictionary<int, int>(); var vv = new List<Vector3>(); var nn = new List<Vector3>(); var tt = new List<Vector4>(); var uu = new List<Vector2>();
                var subs = new List<List<int>>(); var mats = new List<Material>();
                Quaternion back = Quaternion.Inverse(turn[b]);
                for (int s = 0; s < all.subMeshCount; s++)
                {
                    int[] tris = all.GetTriangles(s); var keep = new List<int>();
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        if (Piece(part[tris[i]], (v[tris[i]] + v[tris[i + 1]] + v[tris[i + 2]]) / 3f) != b) continue;
                        for (int k = 0; k < 3; k++)
                        {
                            int o = tris[i + k];
                            if (!map.TryGetValue(o, out int at)) { at = vv.Count; map[o] = at; vv.Add(back * (v[o] - joint[b])); nn.Add(back * n[o]); if (tan.Length > 0) { Vector3 q = back * (Vector3)tan[o]; tt.Add(new Vector4(q.x, q.y, q.z, tan[o].w)); } if (uv.Length > 0) uu.Add(uv[o]); }
                            keep.Add(at);
                        }
                    }
                    if (keep.Count > 0) { subs.Add(keep); mats.Add(materials[Mathf.Min(s, materials.Length - 1)]); }
                }
                var mesh = new Mesh { name = $"ChaseGrabber_{file[b]}" };
                mesh.SetVertices(vv); mesh.SetNormals(nn); if (tt.Count > 0) mesh.SetTangents(tt); if (uu.Count > 0) mesh.SetUVs(0, uu);
                mesh.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s);
                mesh.RecalculateBounds();
                var g = new GameObject("Mesh"); g.transform.SetParent(bones[b], false);
                g.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh, $"Assets/_Project/Models/Entities/ChaseGrabber/{mesh.name}.asset");
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = mats.ToArray(); r.shadowCastingMode = ShadowCastingMode.On;
            }
            Material dark = null; foreach (var m in materials) if (m.name.Contains("JointDark")) dark = m;
            var elbows = new Transform[2];
            for (int s = 0; s < 2; s++) { elbows[s] = Bone(s == 0 ? "Elbow_L" : "Elbow_R", root, elbow[s]); elbows[s].localScale = Vector3.one * 0.056f; elbows[s].gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx"); elbows[s].gameObject.AddComponent<MeshRenderer>().sharedMaterial = dark; }

            var grabber = root.gameObject.AddComponent<ChaseGrabber>();
            var so = new SerializedObject(grabber);
            so.FindProperty("torso").objectReferenceValue = torso; so.FindProperty("head").objectReferenceValue = head;
            void Two(string field, Object a, Object b2) { var l = so.FindProperty(field); l.arraySize = 2; l.GetArrayElementAtIndex(0).objectReferenceValue = a; l.GetArrayElementAtIndex(1).objectReferenceValue = b2; }
            Two("upper", bones[3], bones[4]); Two("fore", bones[5], bones[6]); Two("elbows", elbows[0], elbows[1]);
            var sh = so.FindProperty("shoulders"); var ul = so.FindProperty("upperLength"); var fl = so.FindProperty("foreLength"); sh.arraySize = ul.arraySize = fl.arraySize = 2;
            for (int s = 0; s < 2; s++) { sh.GetArrayElementAtIndex(s).vector3Value = shoulder[s] - hip; ul.GetArrayElementAtIndex(s).floatValue = Vector3.Distance(shoulder[s], elbow[s]); fl.GetArrayElementAtIndex(s).floatValue = Vector3.Distance(elbow[s], wrist[s]); }
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return grabber;
        }

        /// <summary>The forearm that stays in the lift (LiftArm): the same hand and forearm, splinters, and the scratches it leaves. A prefab in Resources, because it has to outlive the floor.</summary>
        private static void BuildLiftArm(GameObject figure, ChaseGrabber grabber)
        {
            const string path = "Assets/_Project/Resources/Act2/LiftArm.prefab";
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            var root = new GameObject("LiftArm");
            var hand = BuildChaseHand(root.transform, "Hand", figure);
            hand.gameObject.SetActive(true);
            var lunge = figure.transform.Find("Visual_Lunge").GetComponentInChildren<Renderer>(true);
            Material dark = null; foreach (var m in lunge.sharedMaterials) if (m.name.Contains("JointDark")) dark = m;
            Material white = ChaseBoneMaterial(null);
            GameObject Piece(string name, Transform parent, Mesh mesh, Material[] m, Vector3 at, Quaternion turn, Vector3 size)
            {
                var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localRotation = turn; g.transform.localScale = size;
                g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = m; r.shadowCastingMode = ShadowCastingMode.On; return g;
            }
            // from the wrist away from the fingers, as long as it looked when it was stretched through the gap
            var fore = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Models/Entities/ChaseGrabber/ChaseGrabber_ForeArm_R.asset");
            var ball = Resources.GetBuiltinResource<Mesh>("Sphere.fbx"); var limb = ChaseLimbMesh("Mannequin_Limb", false);
            float length = fore.bounds.max.z * 1.34f * 1.15f; Vector3 wrist = new Vector3(0.262f, 0.004f, 0.030f);
            var foreMaterials = grabber.transform.Find("ForeArm_R/Mesh").GetComponent<Renderer>().sharedMaterials;
            Piece("ForeArm", hand.transform, fore, foreMaterials, wrist + Vector3.right * length, Quaternion.LookRotation(Vector3.left, Vector3.up), new Vector3(1.34f, 1.34f, 1.34f * 1.15f));
            Piece("Elbow", hand.transform, ball, new[] { dark }, wrist + Vector3.right * length, Quaternion.identity, Vector3.one * 0.060f);
            // what the joint was torn out of
            for (int i = 0; i < 5; i++) { float a = i * 72f + 11f; Piece("Shard", hand.transform, limb, new[] { white }, wrist + Vector3.right * (length + 0.012f) + Quaternion.Euler(a, 0f, 0f) * Vector3.up * 0.020f, Quaternion.Euler(a, 0f, 0f) * Quaternion.LookRotation(new Vector3(1f, 0.28f - 0.1f * (i % 2), 0f)), new Vector3(0.0075f, 0.0045f, 0.050f + 0.017f * (i * 3 % 4))); }

            var splinters = new GameObject("Splinters"); splinters.transform.SetParent(root.transform, false);
            for (int i = 0; i < 11; i++)
            {
                float a = i * 137.5f, r = 0.16f + 0.050f * (i * 5 % 11);
                float s = 0.006f + 0.0024f * (i * 7 % 5);
                Piece("Splinter", splinters.transform, limb, new[] { white }, new Vector3(0.84f + Mathf.Cos(a * Mathf.Deg2Rad) * r * 0.55f, s * 0.6f, 0.10f + Mathf.Sin(a * Mathf.Deg2Rad) * r), Quaternion.Euler(0f, a * 2.3f, i * 40f), new Vector3(s * 1.3f, s * 0.7f, s * (2.6f + i % 3)));
            }
            var scratches = new GameObject("Scratches"); scratches.transform.SetParent(root.transform, false);
            // four fingers dragged from below the buttons to the gap between the doors: plaster rubbed off on the floor
            for (int f = 0; f < 4; f++)
                for (int k = 0; k < 7; k++)
                {
                    if ((f * 5 + k * 3) % 11 == 0) continue;                 // it lifted now and then
                    Vector3 On(float u) { u = Mathf.Clamp01(u); return new Vector3(Mathf.Lerp(0.78f, 1.37f, u), 0.0105f, Mathf.Lerp(-0.92f, -0.02f, u)) + new Vector3(-0.836f, 0f, 0.548f) * ((f - 1.5f) * Mathf.Lerp(0.046f, 0.030f, u) + 0.016f * Mathf.Sin(u * 8f + f * 0.35f)); }
                    Vector3 a = On((k + 0.05f * f) / 7f), b = On((k + 0.92f - 0.04f * f) / 7f);
                    Piece("Scratch", scratches.transform, limb, new[] { white }, a, Quaternion.LookRotation(b - a), new Vector3(0.0046f - 0.0006f * (k % 3), 0.0022f, (b - a).magnitude)).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            scratches.SetActive(false);

            var arm = root.AddComponent<LiftArm>();
            var so = new SerializedObject(arm);
            so.FindProperty("hand").objectReferenceValue = hand; so.FindProperty("splinters").objectReferenceValue = splinters; so.FindProperty("scratches").objectReferenceValue = scratches;
            so.FindProperty("fall").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/SFX_ArmFall.wav");
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        // the plaster of the figure without its texture: these parts have no room for a picture of cracks
        private static Material ChaseBoneMaterial(Material plaster)
        {
            const string path = "Assets/_Project/Materials/Mat_MannequinHand.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(plaster); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", null); m.SetTexture("_MainTex", null); m.SetTexture("_BumpMap", null); m.SetTexture("_MetallicGlossMap", null); m.SetTexture("_OcclusionMap", null);
            m.DisableKeyword("_NORMALMAP"); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.DisableKeyword("_OCCLUSIONMAP");
            m.SetColor("_BaseColor", new Color(0.66f, 0.63f, 0.57f)); m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.34f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, saved); Object.DestroyImmediate(mesh);
            return saved;
        }

        // shells = vertices joined by triangles, seams welded by position. Returns the shell of every vertex and the box around each shell
        private static int[] MannequinShells(Mesh mesh, out Dictionary<int, Bounds> box)
        {
            Vector3[] v = mesh.vertices; int[] tris = mesh.triangles;
            var parent = new int[v.Length]; for (int i = 0; i < v.Length; i++) parent[i] = i;
            int Top(int i) { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }
            var weld = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 10000f); if (weld.TryGetValue(k, out int j)) parent[Top(i)] = Top(j); else weld[k] = i; }
            for (int i = 0; i < tris.Length; i += 3) { parent[Top(tris[i + 1])] = Top(tris[i]); parent[Top(tris[i + 2])] = Top(tris[i]); }
            box = new Dictionary<int, Bounds>(); var shell = new int[v.Length];
            for (int i = 0; i < v.Length; i++) { int t = shell[i] = Top(i); if (box.TryGetValue(t, out var b)) { b.Encapsulate(v[i]); box[t] = b; } else box[t] = new Bounds(v[i], Vector3.zero); }
            return shell;
        }

        // one finger bone: radius 1, length 1 along +Z, a little waisted, rounded at the end
        private static Mesh ChaseLimbMesh(string file, bool pointed)
        {
            string path = $"Assets/_Project/Models/Entities/{file}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            (float z, float r)[] line = pointed ? new[] { (0f, 0.55f), (0.05f, 0.88f), (0.14f, 1f), (0.35f, 0.90f), (0.60f, 0.70f), (0.80f, 0.46f), (0.93f, 0.24f), (0.985f, 0.10f), (1f, 0f) }
                : new[] { (0f, 0.55f), (0.05f, 0.88f), (0.14f, 1f), (0.35f, 0.93f), (0.62f, 0.84f), (0.82f, 0.88f), (0.92f, 0.82f), (0.975f, 0.58f), (1f, 0f) };
            const int Around = 16;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            for (int i = 0; i < line.Length; i++)
                for (int a = 0; a <= Around; a++) { float w = a * Mathf.PI * 2f / Around; v.Add(new Vector3(Mathf.Cos(w) * line[i].r, Mathf.Sin(w) * line[i].r, line[i].z)); uv.Add(new Vector2(0.46f + 0.10f * a / Around, 0.50f + 0.10f * line[i].z)); }
            for (int i = 0; i < line.Length - 1; i++)
                for (int a = 0; a < Around; a++) { int p = i * (Around + 1) + a, q = p + Around + 1; tris.AddRange(new[] { p, p + 1, q, p + 1, q + 1, q }); }
            mesh = new Mesh { name = file }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Material ChaseScratchMaterial()
        {
            const string path = "Assets/_Project/Materials/Mat_WallScratches.mat", tex = "Assets/_Project/Textures/Decals/Tex_WallScratches.png";
            var like = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Mat_BloodStain.mat");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(like); AssetDatabase.CreateAsset(m, path); }
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
            m.SetTexture("_BaseMap", t); m.SetTexture("_MainTex", t); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Cull", 0f); m.DisableKeyword("_ALPHATEST_ON"); m.SetFloat("_AlphaClip", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// A third pose of the mannequin: upright, arms hanging. The lunging mesh has no bones, but every limb is a separate shell, so the arms can be turned around their own ball joints.
        /// </summary>
        private static Mesh StillMannequinMesh(Mesh lunge)
        {
            const string path = "Assets/_Project/Models/Entities/WeepingAngel_Mannequin_Still.asset";
            Vector3[] v = lunge.vertices, n = lunge.normals; Vector4[] tan = lunge.tangents;
            int[] shell = MannequinShells(lunge, out var box);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 shoulder = new Vector3(side * 0.15f, 1.35f, 0f), elbow = side < 0 ? new Vector3(-0.26f, 1.245f, 0.145f) : new Vector3(0.27f, 1.195f, 0.105f), wrist = side < 0 ? new Vector3(-0.185f, 1.37f, 0.355f) : new Vector3(0.205f, 1.27f, 0.30f);
                Quaternion upper = Quaternion.FromToRotation(elbow - shoulder, new Vector3(side * 0.16f, -1f, -0.04f)), fore = Quaternion.FromToRotation(wrist - elbow, new Vector3(side * -0.01f, -1f, 0.13f));
                Vector3 newElbow = shoulder + upper * (elbow - shoulder);
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 c = box[shell[i]].center;
                    if (c.x * side < 0.13f || c.y < 1.13f) continue;
                    if (c.z > 0.10f) { v[i] = newElbow + fore * (v[i] - elbow); n[i] = fore * n[i]; if (tan.Length > 0) { Vector3 q = fore * tan[i]; tan[i] = new Vector4(q.x, q.y, q.z, tan[i].w); } }
                    else if (c.z > 0.02f) { v[i] = shoulder + upper * (v[i] - shoulder); n[i] = upper * n[i]; if (tan.Length > 0) { Vector3 q = upper * tan[i]; tan[i] = new Vector4(q.x, q.y, q.z, tan[i].w); } }
                }
            }
            var mesh = Object.Instantiate(lunge);
            mesh.name = "WeepingAngel_Mannequin_Still";
            mesh.vertices = v; mesh.normals = n; if (tan.Length > 0) mesh.tangents = tan;
            mesh.RecalculateBounds();
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved != null) { EditorUtility.CopySerialized(mesh, saved); Object.DestroyImmediate(mesh); return saved; }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        [MenuItem("All of the Lights/Polish/Rebuild Lobby? Chase Corridor")]
        internal static void RebuildLobbyChaseInPrefab()
        {
            string path = $"{PrefabDir}/Floor_09B_FakeLobby.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            AddLobbyChase(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

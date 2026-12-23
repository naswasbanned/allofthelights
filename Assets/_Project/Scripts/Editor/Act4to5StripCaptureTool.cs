using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Reusable Editor tool that captures 16 representative eye-level gameplay frames
    /// (4 per Act: Act 1-4) strictly from Main Camera (zero UI, zero Viewmodel hands,
    /// zero flashlight, real lighting/fog/materials) into Assets/_Project/Cutscenes/Act4to5/,
    /// and generates a labeled 4x4 contact sheet at Screenshots/Act4to5_ContactSheet.png.
    ///
    /// Menu: All of the Lights -> Capture Act 4-5 Transition Strip
    /// </summary>
    public static class Act4to5StripCaptureTool
    {
        public const string OutputDir = "Assets/_Project/Cutscenes/Act4to5";
        public const string ContactSheetPath = "Screenshots/Act4to5_ContactSheet.png";
        public const int ShotW = 1280;
        public const int ShotH = 720;

        public struct ShotSpec
        {
            public string fileName;
            public string actLabel;
            public string locationLabel;
            public string floorId;
            public Vector3 pos;
            public Vector3 lookAt;
            public float fov;
            public bool includeWatcherEyes;
        }

        public static readonly ShotSpec[] Shots =
        {
            // ACT 1 — The Regular Office
            new ShotSpec { fileName = "act1_01_lobby.png",       actLabel = "ACT 1", locationLabel = "HOTEL LOBBY",        floorId = "lobby",        pos = new Vector3(-2.0f, 1.62f, -5.5f),  lookAt = new Vector3(-7.0f, 1.45f,  0.2f),  fov = 64f },
            new ShotSpec { fileName = "act1_02_f1_office.png",   actLabel = "ACT 1", locationLabel = "F1 TUTORIAL OFFICE", floorId = "floor_1",      pos = new Vector3(-3.5f, 1.62f, -6.2f),  lookAt = new Vector3( 3.5f, 1.35f,  2.5f),  fov = 66f },
            new ShotSpec { fileName = "act1_03_f3_corridor.png", actLabel = "ACT 1", locationLabel = "F3 CORRIDOR",        floorId = "floor_3",      pos = new Vector3(-11.2f, 1.62f, -6.0f), lookAt = new Vector3( 4.0f, 1.50f, -1.0f),  fov = 64f },
            new ShotSpec { fileName = "act1_04_f4_foyer.png",    actLabel = "ACT 1", locationLabel = "F4 FOYER",           floorId = "floor_4",      pos = new Vector3(-8.5f, 1.62f,  1.5f),  lookAt = new Vector3( 3.5f, 1.35f,  5.0f),  fov = 64f },

            // ACT 2 — The Uncanny Office
            new ShotSpec { fileName = "act2_01_f5_uncanny.png",    actLabel = "ACT 2", locationLabel = "F5 UNCANNY WING", floorId = "floor_5",      pos = new Vector3(-10.5f, 1.62f, -5.2f), lookAt = new Vector3( 3.5f, 1.45f,  1.5f),  fov = 64f },
            new ShotSpec { fileName = "act2_02_f7_darkness.png",   actLabel = "ACT 2", locationLabel = "F7 DARK HALL",    floorId = "floor_7",      pos = new Vector3(-8.2f, 1.62f, -5.8f), lookAt = new Vector3( 3.5f, 1.45f,  2.0f),  fov = 66f },
            new ShotSpec { fileName = "act2_03_f9_collapse.png",   actLabel = "ACT 2", locationLabel = "F9 COLLAPSE",     floorId = "floor_9",      pos = new Vector3(-10.2f, 1.62f, -5.5f), lookAt = new Vector3( 5.0f, 1.50f,  0.5f),  fov = 64f },
            new ShotSpec { fileName = "act2_04_fake_lobby.png",    actLabel = "ACT 2", locationLabel = "LOBBY? BRICKED",  floorId = "lobby_return", pos = new Vector3(-2.0f, 1.62f, -5.5f),  lookAt = new Vector3(-7.0f, 1.45f,  0.2f),  fov = 64f },

            // ACT 3 — The Realization
            new ShotSpec { fileName = "act3_01_f10_barricade.png", actLabel = "ACT 3", locationLabel = "F10 BARRICADE",   floorId = "floor_10",     pos = new Vector3(-9.5f, 1.62f, -5.5f),  lookAt = new Vector3(-2.5f, 1.45f, -4.0f),  fov = 64f },
            new ShotSpec { fileName = "act3_02_f10_watcher.png",   actLabel = "ACT 3", locationLabel = "F10 WATCHER",     floorId = "floor_10",     pos = new Vector3(16.0f, 1.62f,  1.0f),  lookAt = new Vector3(23.8f, 1.98f,  1.0f),  fov = 68f, includeWatcherEyes = true },
            new ShotSpec { fileName = "act3_03_f11_cages.png",     actLabel = "ACT 3", locationLabel = "F11 CAGES",       floorId = "floor_11",     pos = new Vector3(-11.2f, 1.62f, -5.8f), lookAt = new Vector3(-3.0f, 1.45f,  1.0f),  fov = 64f },
            new ShotSpec { fileName = "act3_04_f12_spiral.png",    actLabel = "ACT 3", locationLabel = "F12 SPIRAL",      floorId = "floor_12",     pos = new Vector3(-12.5f, 1.62f, -5.5f), lookAt = new Vector3(-12.5f, 1.55f, 6.0f),  fov = 64f },

            // ACT 4 — The Reveal
            new ShotSpec { fileName = "act4_01_f14_atrium.png",      actLabel = "ACT 4", locationLabel = "F14 CANYON ATRIUM", floorId = "floor_14", pos = new Vector3(-8.5f, 1.65f, -5.8f), lookAt = new Vector3(18.0f, 2.50f,  1.0f),  fov = 66f },
            new ShotSpec { fileName = "act4_02_f15_observatory.png", actLabel = "ACT 4", locationLabel = "F15 OBSERVATORY",   floorId = "floor_15", pos = new Vector3(-5.0f, 1.65f, -5.8f), lookAt = new Vector3(18.0f, 4.20f,  1.0f),  fov = 68f },
            new ShotSpec { fileName = "act4_03_f16_skybridges.png",  actLabel = "ACT 4", locationLabel = "F16 SKYBRIDGES",    floorId = "floor_16", pos = new Vector3(-8.0f, 1.65f, -6.0f), lookAt = new Vector3(22.0f, 2.50f,  2.0f),  fov = 66f },
            new ShotSpec { fileName = "act4_04_f19_helipad.png",     actLabel = "ACT 4", locationLabel = "F19 DUSK HELIPAD",  floorId = "floor_19", pos = new Vector3(-5.5f, 1.65f, -5.5f), lookAt = new Vector3(22.0f, 1.80f,  2.0f),  fov = 66f },
        };

        [MenuItem("All of the Lights/Capture Act 4-5 Transition Strip")]
        public static void CaptureFromMenu()
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Enter Play Mode First",
                    "Please enter Play Mode first, then run:\nAll of the Lights -> Capture Act 4-5 Transition Strip",
                    "OK");
                return;
            }
            StartCaptureRun();
        }

        public static string StartCaptureRun()
        {
            if (!Application.isPlaying) return "FAIL: Must be in Play Mode.";
            Directory.CreateDirectory(OutputDir);
            Directory.CreateDirectory("Screenshots");

            var go = new GameObject("__Act4to5StripCapturer");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Capturer>().StartCoroutine(go.GetComponent<Capturer>().RunAll());
            return "STARTED";
        }

        private class Capturer : MonoBehaviour
        {
            public IEnumerator RunAll()
            {
                var glm = GameLoopManager.Instance;
                if (glm == null) { Debug.LogError("[Act4to5Capture] GameLoopManager missing!"); Destroy(gameObject); yield break; }

                if (glm.IsInMainMenu)
                {
                    glm.StartFromMenu();
                    yield return new WaitForSeconds(1.8f);
                }
                yield return new WaitForSeconds(0.4f);

                var player = glm.Player;
                var flash = glm.Flashlight;
                var mainCam = player != null ? player.PlayerCamera : Camera.main;
                if (mainCam == null) { Debug.LogError("[Act4to5Capture] Main Camera missing!"); Destroy(gameObject); yield break; }

                // Hide ALL UI canvases, disable flashlight, and disable ViewmodelCamera + strip from URP cameraStack!
                var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                var savedC = new Dictionary<Canvas, bool>();
                foreach (var c in canvases) { savedC[c] = c.enabled; c.enabled = false; }
                bool savedFlash = flash != null && flash.IsOn;
                if (flash != null) flash.SetState(false, silent: true);

                // Detach ViewmodelCamera from Main Camera's URP stack & disable its renderers so ZERO hands/flashlight appear!
                Camera vmCam = null;
                foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (c.name == "ViewmodelCamera") vmCam = c;
                var urpData = mainCam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                var savedStack = urpData != null ? new List<Camera>(urpData.cameraStack) : null;
                bool savedVmEnabled = vmCam != null && vmCam.enabled;
                if (urpData != null && vmCam != null) urpData.cameraStack.Remove(vmCam);
                if (vmCam != null) vmCam.enabled = false;

                // Find FloorDefinitionSO indices
                var fi = typeof(GameLoopManager).GetField("floorSequence", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var seq = fi?.GetValue(glm) as List<FloorDefinitionSO>;
                int IndexOf(string fid)
                {
                    if (seq == null) return -1;
                    for (int i = 0; i < seq.Count; i++)
                        if (seq[i] != null && seq[i].floorId == fid) return i;
                    return -1;
                }

                // Render strictly Main Camera (no ViewmodelCamera overlay, no UI, no OnGUI!)
                var rt = new RenderTexture(ShotW, ShotH, 24, RenderTextureFormat.ARGB32);
                var readTex = new Texture2D(ShotW, ShotH, TextureFormat.RGB24, false);
                var captured = new List<Texture2D>(Shots.Length);

                float savedFov = mainCam.fieldOfView;
                var savedRT = mainCam.targetTexture;
                string lastFloorId = "";

                for (int i = 0; i < Shots.Length; i++)
                {
                    var s = Shots[i];
                    int idx = IndexOf(s.floorId);
                    if (idx < 0)
                    {
                        Debug.LogWarning($"[Act4to5Capture] Floor id '{s.floorId}' not found!");
                        continue;
                    }

                    if (s.floorId != lastFloorId)
                    {
                        glm.JumpToFloorPreview(idx, true);
                        lastFloorId = s.floorId;
                        yield return new WaitForSeconds(0.85f);
                    }

                    // Optional Act 3 Watcher cameo: open the East Annex eyes briefly for a haunting glimpse!
                    WatcherIntroRoom intro = null;
                    if (s.includeWatcherEyes)
                    {
                        intro = WatcherDirector.Instance != null ? WatcherDirector.Instance.ActiveIntroRoom : null;
                        if (intro != null)
                        {
                            intro.DebugStartFromBeginning();
                            yield return null;
                            intro.DebugJumpToStage(WatcherIntroRoom.IntroStage.HoldAllOpen);
                            yield return new WaitForSeconds(0.15f);
                        }
                    }

                    player.SetCutsceneCameraOverride(s.pos, Quaternion.LookRotation((s.lookAt - s.pos).normalized, Vector3.up), s.fov);
                    yield return null;
                    yield return null;
                    yield return new WaitForEndOfFrame();

                    // Use ScreenCapture when Watcher instanced eyes are drawn (Graphics.DrawMeshInstanced executes cleanly in main frame),
                    // or RenderTexture direct Main Camera otherwise! Either way ViewmodelCamera & UI are completely hidden!
                    if (s.includeWatcherEyes)
                    {
                        var sc = ScreenCapture.CaptureScreenshotAsTexture();
                        var scaled = new Texture2D(ShotW, ShotH, TextureFormat.RGB24, false);
                        var sp = sc.GetPixels32();
                        int sw = sc.width, sh = sc.height;
                        for (int dy = 0; dy < ShotH; dy++)
                        {
                            int sy = Mathf.Clamp(dy * sh / ShotH, 0, sh - 1);
                            for (int dx = 0; dx < ShotW; dx++)
                            {
                                int sx = Mathf.Clamp(dx * sw / ShotW, 0, sw - 1);
                                scaled.SetPixel(dx, dy, sp[sy * sw + sx]);
                            }
                        }
                        scaled.Apply();
                        File.WriteAllBytes(Path.Combine(OutputDir, s.fileName), scaled.EncodeToPNG());
                        captured.Add(scaled);
                        Destroy(sc);
                    }
                    else
                    {
                        mainCam.targetTexture = rt;
                        mainCam.Render();
                        RenderTexture.active = rt;
                        readTex.ReadPixels(new Rect(0, 0, ShotW, ShotH), 0, 0);
                        readTex.Apply();
                        mainCam.targetTexture = savedRT;
                        RenderTexture.active = null;

                        string outPath = Path.Combine(OutputDir, s.fileName);
                        File.WriteAllBytes(outPath, readTex.EncodeToPNG());

                        var copy = new Texture2D(ShotW, ShotH, TextureFormat.RGB24, false);
                        copy.SetPixels32(readTex.GetPixels32());
                        copy.Apply();
                        captured.Add(copy);
                    }

                    if (intro != null)
                    {
                        intro.AbortAndRestore();
                        yield return null;
                    }
                    Debug.Log($"[Act4to5Capture] Captured {s.fileName} ({s.actLabel} - {s.locationLabel})");
                }

                // Restore state cleanly
                if (urpData != null && savedStack != null)
                {
                    urpData.cameraStack.Clear();
                    foreach (var cam in savedStack) urpData.cameraStack.Add(cam);
                }
                if (vmCam != null) vmCam.enabled = savedVmEnabled;
                mainCam.fieldOfView = savedFov;
                mainCam.targetTexture = savedRT;
                if (flash != null) flash.SetState(savedFlash, silent: true);
                foreach (var kv in savedC) if (kv.Key != null) kv.Key.enabled = kv.Value;

                // Build crisp labeled 4x4 Contact Sheet PNG
                BuildContactSheet(captured, ContactSheetPath);

                foreach (var t in captured) Destroy(t);
                Destroy(readTex);
                rt.Release();
                Destroy(rt);

                AssetDatabase.Refresh();
                File.WriteAllText("Screenshots/act4to5_capture_done.flag", "DONE");
                Destroy(gameObject);
            }
        }

        private static void BuildContactSheet(List<Texture2D> thumbs, string outPath)
        {
            const int cols = 4;
            const int rows = 4;
            const int tw = 480;
            const int th = 270;
            const int labelH = 38;
            const int pad = 12;

            int sheetW = cols * tw + (cols + 1) * pad;
            int sheetH = rows * (th + labelH) + (rows + 1) * pad + 44;

            var sheet = new Texture2D(sheetW, sheetH, TextureFormat.RGB24, false);
            var bg = new Color32(18, 20, 24, 255);
            var pixels = new Color32[sheetW * sheetH];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;
            sheet.SetPixels32(pixels);

            DrawText(sheet, 18, sheetH - 32, "ACT 4 TO 5 TRANSITION STRIP - CONTACT SHEET (16 CAPTURES, MAIN CAMERA ONLY)", new Color32(235, 238, 245, 255), 2);

            for (int idx = 0; idx < Mathf.Min(thumbs.Count, Shots.Length); idx++)
            {
                int r = idx / cols;
                int c = idx % cols;
                int x0 = pad + c * (tw + pad);
                // Texture2D y=0 is bottom!
                int yTop = sheetH - 44 - pad - r * (th + labelH + pad);
                int yImg = yTop - th;

                var src = thumbs[idx];
                var sPix = src.GetPixels32();
                int sw = src.width, sh = src.height;
                for (int dy = 0; dy < th; dy++)
                {
                    int sy = Mathf.Clamp(dy * sh / th, 0, sh - 1);
                    for (int dx = 0; dx < tw; dx++)
                    {
                        int sx = Mathf.Clamp(dx * sw / tw, 0, sw - 1);
                        sheet.SetPixel(x0 + dx, yImg + dy, sPix[sy * sw + sx]);
                    }
                }

                // Dark label bar under each thumbnail
                var barColor = Shots[idx].actLabel switch
                {
                    "ACT 1" => new Color32(42, 78, 92, 255),
                    "ACT 2" => new Color32(62, 72, 54, 255),
                    "ACT 3" => new Color32(82, 48, 48, 255),
                    _       => new Color32(88, 72, 42, 255)
                };
                for (int dy = 0; dy < labelH; dy++)
                    for (int dx = 0; dx < tw; dx++)
                        sheet.SetPixel(x0 + dx, yImg - labelH + dy, barColor);

                string text = $"{idx + 1:00} {Shots[idx].actLabel} - {Shots[idx].locationLabel}";
                DrawText(sheet, x0 + 8, yImg - labelH + 12, text, new Color32(245, 246, 248, 255), 2);
            }

            sheet.Apply();
            File.WriteAllBytes(outPath, sheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(sheet);
            Debug.Log($"[Act4to5Capture] Saved contact sheet: {outPath}");
        }

        // Crisp 3x5 uppercase bitmap font (zero external dependencies)
        private static readonly Dictionary<char, string[]> Glyph3x5 = new Dictionary<char, string[]>
        {
            ['A'] = new[] { "010", "101", "111", "101", "101" },
            ['B'] = new[] { "110", "101", "110", "101", "110" },
            ['C'] = new[] { "011", "100", "100", "100", "011" },
            ['D'] = new[] { "110", "101", "101", "101", "110" },
            ['E'] = new[] { "111", "100", "110", "100", "111" },
            ['F'] = new[] { "111", "100", "110", "100", "100" },
            ['G'] = new[] { "011", "100", "101", "101", "011" },
            ['H'] = new[] { "101", "101", "111", "101", "101" },
            ['I'] = new[] { "111", "010", "010", "010", "111" },
            ['J'] = new[] { "001", "001", "001", "101", "010" },
            ['K'] = new[] { "101", "101", "110", "101", "101" },
            ['L'] = new[] { "100", "100", "100", "100", "111" },
            ['M'] = new[] { "101", "111", "111", "101", "101" },
            ['N'] = new[] { "110", "101", "101", "101", "101" },
            ['O'] = new[] { "010", "101", "101", "101", "010" },
            ['P'] = new[] { "110", "101", "110", "100", "100" },
            ['Q'] = new[] { "010", "101", "101", "111", "011" },
            ['R'] = new[] { "110", "101", "110", "101", "101" },
            ['S'] = new[] { "011", "100", "010", "001", "110" },
            ['T'] = new[] { "111", "010", "010", "010", "010" },
            ['U'] = new[] { "101", "101", "101", "101", "111" },
            ['V'] = new[] { "101", "101", "101", "101", "010" },
            ['W'] = new[] { "101", "101", "111", "111", "101" },
            ['X'] = new[] { "101", "101", "010", "101", "101" },
            ['Y'] = new[] { "101", "101", "010", "010", "010" },
            ['Z'] = new[] { "111", "001", "010", "100", "111" },
            ['0'] = new[] { "111", "101", "101", "101", "111" },
            ['1'] = new[] { "010", "110", "010", "010", "111" },
            ['2'] = new[] { "111", "001", "111", "100", "111" },
            ['3'] = new[] { "111", "001", "111", "001", "111" },
            ['4'] = new[] { "101", "101", "111", "001", "001" },
            ['5'] = new[] { "111", "100", "111", "001", "111" },
            ['6'] = new[] { "111", "100", "111", "101", "111" },
            ['7'] = new[] { "111", "001", "001", "010", "010" },
            ['8'] = new[] { "111", "101", "111", "101", "111" },
            ['9'] = new[] { "111", "101", "111", "001", "111" },
            ['-'] = new[] { "000", "000", "111", "000", "000" },
            ['?'] = new[] { "110", "001", "010", "000", "010" },
            ['('] = new[] { "010", "100", "100", "100", "010" },
            [')'] = new[] { "010", "001", "001", "001", "010" },
            [','] = new[] { "000", "000", "000", "010", "100" },
            [' '] = new[] { "000", "000", "000", "000", "000" },
        };

        private static void DrawText(Texture2D tex, int x, int y, string text, Color32 col, int scale)
        {
            text = text.ToUpperInvariant();
            int cx = x;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (!Glyph3x5.TryGetValue(ch, out var rows)) rows = Glyph3x5[' '];
                for (int ry = 0; ry < 5; ry++)
                {
                    string row = rows[4 - ry]; // bottom-up Texture2D!
                    for (int rx = 0; rx < 3; rx++)
                    {
                        if (row[rx] != '1') continue;
                        for (int sy = 0; sy < scale; sy++)
                            for (int sx = 0; sx < scale; sx++)
                            {
                                int px = cx + rx * scale + sx;
                                int py = y + ry * scale + sy;
                                if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                                    tex.SetPixel(px, py, col);
                            }
                    }
                }
                cx += 4 * scale;
            }
        }
    }
}

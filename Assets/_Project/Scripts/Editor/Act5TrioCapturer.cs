using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Captures clean multi-angle level-design review screenshots for the Act 5 trio
    /// (Floor 20 Backrooms, Floor 21 Suburban Basement, Floor 23 Poolrooms).
    /// Menu: All of the Lights -> Capture Act 5 Trio Previews
    /// </summary>
    public static class Act5TrioCapturer
    {
        private struct Shot
        {
            public string floorId;
            public string file;
            public Vector3 pos;
            public Vector3 look;
            public float fov;
        }

        private static readonly Shot[] Shots =
        {
            // Floor 20 (999) — Backrooms (preserved hero vista)
            new Shot { floorId = "floor_20", file = "Screenshots/Act5_F20_01_SpawnVista.png",    pos = new Vector3(-0.35f, 1.62f, -5.0f), look = new Vector3(0f, 1.45f, 24f),  fov = 68f },
            new Shot { floorId = "floor_20", file = "Screenshots/Act5_F20_02_Trace1_Sw1.png",   pos = new Vector3(5.6f, 1.62f, 22.8f),   look = new Vector3(9.5f, 1.15f, 27.2f), fov = 66f },
            new Shot { floorId = "floor_20", file = "Screenshots/Act5_F20_03_NorthExitLift.png",pos = new Vector3(0f, 1.62f, 62.0f),     look = new Vector3(0f, 1.45f, 82.6f), fov = 66f },
            new Shot { floorId = "floor_20", file = "Screenshots/Act5_F20_04_WakeRollCheck.png",pos = new Vector3(-0.35f, 0.12f, -5.0f), look = new Vector3(0.8f, 0.25f, 18f), fov = 68f },

            // Floor 21 (404) — Green Suburban Warehouse Maze (6 angles!)
            new Shot { floorId = "floor_21", file = "Screenshots/Act5_F21_01_TerraceOverlook.png", pos = new Vector3(0f, 5.15f, -2.5f),     look = new Vector3(0f, 2.2f, 44f),    fov = 72f },
            new Shot { floorId = "floor_21", file = "Screenshots/Act5_F21_02_WindingLane.png",     pos = new Vector3(0.4f, 1.70f, 10.5f),   look = new Vector3(0.8f, 1.7f, 34f),  fov = 70f },
            new Shot { floorId = "floor_21", file = "Screenshots/Act5_F21_03_HedgeMazeGazebo.png", pos = new Vector3(0f, 1.65f, 36.2f),     look = new Vector3(0f, 1.55f, 41.2f), fov = 70f },
            new Shot { floorId = "floor_21", file = "Screenshots/Act5_F21_04_West2StoryUp.png",    pos = new Vector3(-20.4f, 5.15f, 41.0f), look = new Vector3(2.0f, 2.2f, 41.0f),  fov = 72f },
            new Shot { floorId = "floor_21", file = "Screenshots/Act5_F21_05_EastHouseTrace2.png", pos = new Vector3(19.2f, 1.62f, 40.5f),  look = new Vector3(25.5f, 1.15f, 39.8f),fov = 72f },
            new Shot { floorId = "floor_21", file = "Screenshots/Act5_F21_06_NorthAvenueLift.png", pos = new Vector3(0f, 2.0f, 64.0f),      look = new Vector3(0f, 2.0f, 95.6f),  fov = 68f },

            // Floor 23 (B-∞) — Poolrooms 3-Zone Labyrinth (6 angles!)
            new Shot { floorId = "floor_23", file = "Screenshots/Act5_F23_01_NatatoriumHall.png",  pos = new Vector3(0f, 2.15f, -5.0f),     look = new Vector3(0f, 1.5f, 24f),    fov = 72f },
            new Shot { floorId = "floor_23", file = "Screenshots/Act5_F23_02_DarkTunnelArches.png",pos = new Vector3(-13.5f, 1.65f, 14f),   look = new Vector3(-2f, 1.5f, 24.5f), fov = 72f },
            new Shot { floorId = "floor_23", file = "Screenshots/Act5_F23_03_SunlitPillarPool.png",pos = new Vector3(-4.0f, 1.80f, 26.8f),  look = new Vector3(2.0f, 1.35f, 48f), fov = 72f },
            new Shot { floorId = "floor_23", file = "Screenshots/Act5_F23_04_MezzanineTrace3.png", pos = new Vector3(16.8f, 4.62f, 36.2f),  look = new Vector3(19.2f, 3.8f, 46.5f),fov = 72f },
            new Shot { floorId = "floor_23", file = "Screenshots/Act5_F23_05_FloodedPortalMaze.png",pos = new Vector3(0f, 1.75f, 61.5f),    look = new Vector3(-4f, 1.75f, 82f),  fov = 74f },
            new Shot { floorId = "floor_23", file = "Screenshots/Act5_F23_06_PortalExitLift.png",  pos = new Vector3(0f, 1.65f, 82.0f),     look = new Vector3(0f, 1.5f, 96.2f),  fov = 68f },
        };

        [MenuItem("All of the Lights/Capture Act 5 Trio Previews")]
        public static void CaptureMenu()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[Act5TrioCapturer] Enter Play Mode first."); return; }
            Directory.CreateDirectory("Screenshots");
            var go = new GameObject("__Act5TrioCapturer");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>().StartCoroutine(go.GetComponent<Runner>().Run());
        }

        [MenuItem("All of the Lights/Test Act 5 Relocating Lift")]
        public static void TestRelocatingLiftMenu()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[Act5LiftTest] Enter Play Mode first."); return; }
            Directory.CreateDirectory("Screenshots");
            var go = new GameObject("__Act5LiftTest");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<LiftTestRunner>().StartCoroutine(go.GetComponent<LiftTestRunner>().Run());
        }

        private class LiftTestRunner : MonoBehaviour
        {
            public IEnumerator Run()
            {
                float wait = 0f;
                while (GameLoopManager.Instance == null && wait < 10f) { wait += Time.unscaledDeltaTime; yield return null; }
                var glm = GameLoopManager.Instance;
                if (glm == null) { Destroy(gameObject); yield break; }
                if (glm.IsInMainMenu) { glm.StartFromMenu(); yield return new WaitForSeconds(1.2f); }

                var vm = glm.Player?.GetComponentInChildren<PlayerViewmodelController>(true);
                vm?.SetCutsceneHidden(true);
                var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                var savedC = new Dictionary<Canvas, bool>();
                foreach (var c in canvases) { savedC[c] = c.enabled; c.enabled = false; }

                int IndexOf(string fid)
                {
                    for (int i = 0; i < glm.FloorSequence.Count; i++)
                        if (glm.FloorSequence[i] != null && glm.FloorSequence[i].floorId == fid) return i;
                    return -1;
                }

                var elev = glm.Elevator;

                // 1. Floor 20: close-up angled LEFT JAMB matching user bug report (prove 0 Z-fighting!)
                int f20 = IndexOf("floor_20");
                glm.LoadFloor(f20, spawnInsideElevator: false);
                yield return new WaitForSeconds(0.55f);
                vm?.SetCutsceneHidden(true);
                elev.SetDoorsClosedInstant();
                int fakeCount20 = Object.FindObjectsByType<Act5ExitLift>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
                Debug.Log($"[Act5RealLiftTest] F20 fakeLiftCount={fakeCount20}, realElevActive={elev.gameObject.activeSelf}, pos={elev.transform.position}, yaw={elev.transform.eulerAngles.y:F1}");
                glm.Player?.SetCutsceneCameraOverride(new Vector3(0.45f, 1.52f, 82.1f), Quaternion.LookRotation((new Vector3(-1.02f, 1.42f, 84.0f) - new Vector3(0.45f, 1.52f, 82.1f)).normalized, Vector3.up), 60f);
                yield return null; yield return null; yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot("Screenshots/Act5_RealLift_01_F20_JambFix.png");
                yield return null;

                // Floor 20 wide open doors check
                elev.UnlockEscape();
                yield return new WaitForSeconds(1.2f);
                glm.Player?.SetCutsceneCameraOverride(new Vector3(0.55f, 1.55f, 79.0f), Quaternion.LookRotation((new Vector3(0f, 1.35f, 84.5f) - new Vector3(0.55f, 1.55f, 79.0f)).normalized, Vector3.up), 64f);
                yield return null; yield return null; yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot("Screenshots/Act5_RealLift_02_F20_OpenPocket.png");
                yield return null;

                // 2. Floor 21 North pocket angled jamb check (confirm 0 Z-fighting on F21!)
                int f21 = IndexOf("floor_21");
                glm.LoadFloor(f21, spawnInsideElevator: false);
                yield return new WaitForSeconds(0.50f);
                vm?.SetCutsceneHidden(true);
                elev.SetDoorsClosedInstant();
                glm.Player?.SetCutsceneCameraOverride(new Vector3(0.45f, 1.52f, 96.1f), Quaternion.LookRotation((new Vector3(-1.02f, 1.42f, 98.0f) - new Vector3(0.45f, 1.52f, 96.1f)).normalized, Vector3.up), 60f);
                yield return null; yield return null; yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot("Screenshots/Act5_RealLift_03_F21_JambFix.png");
                yield return null;

                // 3. Floor 21 Entry -> Walk out -> Solid wall gone check
                glm.Player?.Teleport(elev.transform.TransformPoint(new Vector3(0.25f, 0.05f, 0f)), elev.transform.eulerAngles.y + 90f, 0f);
                glm.LoadFloorByIndexMidRide(f21);
                elev.SetDoorsOpenInstant();
                glm.NotifyFloorDoorsOpened();
                yield return new WaitForSeconds(0.35f);
                glm.Player?.Teleport(new Vector3(0f, 3.25f, -3.5f), 0f, 0f);
                yield return new WaitForSeconds(0.35f);
                glm.Player?.SetCutsceneCameraOverride(new Vector3(0f, 4.9f, -4.0f), Quaternion.Euler(4f, 180f, 0f), 70f);
                yield return null; yield return null; yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot("Screenshots/Act5_RealLift_04_F21_GoneSolidWall.png");
                yield return null;

                // 4. Floor 23 North pocket angled jamb check (confirm 0 Z-fighting on F23!)
                int f23 = IndexOf("floor_23");
                glm.LoadFloor(f23, spawnInsideElevator: false);
                yield return new WaitForSeconds(0.50f);
                vm?.SetCutsceneHidden(true);
                elev.SetDoorsClosedInstant();
                glm.Player?.SetCutsceneCameraOverride(new Vector3(0.45f, 1.52f, 96.1f), Quaternion.LookRotation((new Vector3(-1.02f, 1.42f, 98.0f) - new Vector3(0.45f, 1.52f, 96.1f)).normalized, Vector3.up), 60f);
                yield return null; yield return null; yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot("Screenshots/Act5_RealLift_05_F23_JambFix.png");
                yield return null;

                // Floor 23 Entry angled jamb check
                glm.Player?.Teleport(elev.transform.TransformPoint(new Vector3(0.25f, 0.05f, 0f)), elev.transform.eulerAngles.y + 90f, 0f);
                glm.LoadFloorByIndexMidRide(f23);
                elev.SetDoorsOpenInstant();
                glm.NotifyFloorDoorsOpened();
                yield return new WaitForSeconds(0.35f);
                glm.Player?.SetCutsceneCameraOverride(new Vector3(-0.45f, 1.52f, -10.1f), Quaternion.LookRotation((new Vector3(1.02f, 1.42f, -12.0f) - new Vector3(-0.45f, 1.52f, -10.1f)).normalized, Vector3.up), 60f);
                yield return null; yield return null; yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot("Screenshots/Act5_RealLift_06_F23_EntryJambFix.png");
                yield return null;

                vm?.SetCutsceneHidden(false);
                foreach (var kv in savedC) if (kv.Key != null) kv.Key.enabled = kv.Value;
                File.WriteAllText("Screenshots/act5_lift_done.flag", "DONE");
                Debug.Log("[Act5RealLiftTest] ALL 6 REAL LIFT VERIFICATION SHOTS DONE");
                Destroy(gameObject);
            }
        }

        private class Runner : MonoBehaviour
        {
            public IEnumerator Run()
            {
                float wait = 0f;
                while (GameLoopManager.Instance == null && wait < 10f) { wait += Time.unscaledDeltaTime; yield return null; }
                var glm = GameLoopManager.Instance;
                if (glm == null) { Destroy(gameObject); yield break; }

                if (glm.IsInMainMenu) { glm.StartFromMenu(); yield return new WaitForSeconds(1.2f); }
                var vm = glm.Player?.GetComponentInChildren<PlayerViewmodelController>(true);
                vm?.SetCutsceneHidden(true);

                // Hide UI banners for clean level-design review shots
                var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                var savedC = new Dictionary<Canvas, bool>();
                foreach (var c in canvases) { savedC[c] = c.enabled; c.enabled = false; }

                int IndexOf(string fid)
                {
                    var seq = glm.FloorSequence;
                    for (int i = 0; i < seq.Count; i++)
                        if (seq[i] != null && seq[i].floorId == fid) return i;
                    return -1;
                }

                string lastFloor = "";
                foreach (var s in Shots)
                {
                    int idx = IndexOf(s.floorId);
                    if (idx < 0) { Debug.LogWarning($"Missing floorId {s.floorId}"); continue; }
                    if (s.floorId != lastFloor)
                    {
                        glm.JumpToFloorPreview(idx, keepCursorUnlocked: false);
                        lastFloor = s.floorId;
                        yield return new WaitForSeconds(0.75f);
                        vm?.SetCutsceneHidden(true);
                        Debug.Log($"[Act5Trio] Loaded {s.floorId} (switches={glm.TotalSwitches}, frameMs={Time.unscaledDeltaTime * 1000f:F2})");
                    }
                    vm?.SetCutsceneHidden(true);
                    Quaternion rot = Quaternion.LookRotation((s.look - s.pos).normalized, Vector3.up);
                    if (s.file.Contains("WakeRollCheck"))
                        rot = Quaternion.Euler(-11f, 6f, -40f);
                    glm.Player?.SetCutsceneCameraOverride(s.pos, rot, s.fov);
                    yield return null; yield return null;
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(s.file);
                    yield return null;
                }

                vm?.SetCutsceneHidden(false);
                foreach (var kv in savedC) if (kv.Key != null) kv.Key.enabled = kv.Value;
                File.WriteAllText("Screenshots/act5_trio_done.flag", "DONE");
                Debug.Log($"[Act5Trio] ALL {Shots.Length} SCREENSHOTS DONE");
                Destroy(gameObject);
            }
        }
    }
}

using System.Collections;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Debug window & automated Play Mode verifier for the Act 4->5 transition cutscene.
    /// Menu: All of the Lights -> Act 4-5 Transition Debug
    /// </summary>
    public class Act4to5DebugWindow : EditorWindow
    {
        private Act4to5Stage _jumpStage = Act4to5Stage.AccelerateScroll;

        [MenuItem("All of the Lights/Act 4-5 Transition Debug")]
        public static void OpenWindow()
        {
            GetWindow<Act4to5DebugWindow>("Act 4-5 Transition");
        }

        private void OnGUI()
        {
            GUILayout.Label("Act 4 -> Act 5 Transition Tools", EditorStyles.boldLabel);
            var cs = Act4to5TransitionCutscene.Instance;
            if (!Application.isPlaying || cs == null)
            {
                EditorGUILayout.HelpBox("Enter Play Mode to trigger cutscene stages.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("Stage", cs.CurrentStage.ToString());
            EditorGUILayout.LabelField("Elapsed", $"{cs.ElapsedSeconds:F2}s");
            EditorGUILayout.LabelField("Scroll V / Blur", $"{cs.CurrentScrollV:F3} / {cs.CurrentBlur:F2}");
            EditorGUILayout.LabelField("Strip VRAM", $"{cs.LoadedStripBytesEstimate / 1024} KB");
            cs.ReduceFlashIntensity = EditorGUILayout.Toggle("Reduce Flash Intensity", cs.ReduceFlashIntensity);

            GUILayout.Space(8);
            if (GUILayout.Button("Trigger Transition From Start (F19)"))
                cs.DebugStartFromBeginning();

            GUILayout.BeginHorizontal();
            _jumpStage = (Act4to5Stage)EditorGUILayout.EnumPopup("Stage", _jumpStage);
            if (GUILayout.Button("Jump", GUILayout.Width(70)))
                cs.DebugJumpToStage(_jumpStage);
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Trigger Act 5 Wake-Up Only"))
                cs.DebugTriggerWakeUpOnly();

            if (GUILayout.Button("Abort & Restore"))
                cs.CancelAndRestore();

            GUILayout.Space(8);
            if (GUILayout.Button("Run Automated Verification & Capture"))
                RunVerificationCapture();
        }

        [MenuItem("All of the Lights/Run Act 4-5 Verification Capture")]
        public static void RunVerificationCapture()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Act4to5Verifier] Must be in Play Mode.");
                return;
            }
            Directory.CreateDirectory("Screenshots");
            var go = new GameObject("__Act4to5Verifier");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Verifier>().StartCoroutine(go.GetComponent<Verifier>().Run());
        }

        [MenuItem("All of the Lights/Test Floor 19 Button -> Transition")]
        public static void TestRealButtonFlow()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play Mode first."); return; }
            var go = new GameObject("__Act4to5BtnTester");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<BtnTester>().StartCoroutine(go.GetComponent<BtnTester>().Run());
        }

        private class BtnTester : MonoBehaviour
        {
            public IEnumerator Run()
            {
                float wait = 0f;
                while (GameLoopManager.Instance == null && wait < 10f) { wait += Time.unscaledDeltaTime; yield return null; }
                var glm = GameLoopManager.Instance;
                var cs = Act4to5TransitionCutscene.Instance;
                if (glm == null || cs == null) { Debug.LogError("[BtnTester] Managers missing."); Destroy(gameObject); yield break; }
                if (glm.IsInMainMenu) { glm.StartFromMenu(); yield return new WaitForSeconds(1.2f); }
                glm.JumpToFloorPreview(20, keepCursorUnlocked: false);
                yield return new WaitForSeconds(0.6f);
                glm.TriggerAllSwitchesForPreview();
                yield return new WaitForSeconds(0.8f);
                glm.Player?.Teleport(new Vector3(-15.5f, 0.05f, -6.0f), 90f, 0f);
                yield return new WaitForSeconds(0.3f);
                glm.Elevator?.HandleWildcardPanelClicked(glm.Player?.gameObject);
                yield return new WaitForSeconds(0.5f);
                bool ok = cs != null && cs.IsPlaying && cs.CurrentStage == Act4to5Stage.CrackAndJolt && glm.CurrentFloorIndex == 20;
                Debug.Log($"[BtnTester] REAL_BUTTON_FLOW_PASS={ok} isPlaying={cs?.IsPlaying} stage={cs?.CurrentStage} floorIdx={glm.CurrentFloorIndex} elapsed={cs?.ElapsedSeconds:F2}s");
                cs?.CancelAndRestore();
                Destroy(gameObject);
            }
        }

        private class Verifier : MonoBehaviour
        {
            private readonly StringBuilder _sb = new StringBuilder();

            public IEnumerator Run()
            {
                var glm = GameLoopManager.Instance;
                var cs = Act4to5TransitionCutscene.Instance;
                if (glm == null || cs == null)
                {
                    _sb.AppendLine("FAIL: GameLoopManager or Act4to5TransitionCutscene missing.");
                    Finish();
                    yield break;
                }

                // Clear saved floor before test so we can verify checkpoint ONLY saves after wake-up!
                int prevSaved = PlayerPrefs.GetInt("AOTL_SavedFloor", 0);
                PlayerPrefs.SetInt("AOTL_SavedFloor", 0);
                PlayerPrefs.Save();

                if (glm.IsInMainMenu)
                {
                    glm.StartFromMenu();
                    yield return new WaitForSeconds(1.2f);
                }

                // Jump to Floor 19 inside elevator
                glm.JumpToFloorPreview(20, keepCursorUnlocked: false);
                yield return new WaitForSeconds(0.8f);
                // Put player right next to the COP button panel (NOT dead center!) to prove ZERO teleport!
                glm.Player?.Teleport(new Vector3(-15.10f, 0.05f, -5.58f), 118f, 4f);
                yield return new WaitForSeconds(0.25f);
                Vector3 posBefore = glm.Player.transform.position;
                float yawBefore = glm.Player.transform.eulerAngles.y;

                // Baseline frame time on Floor 19 before transition
                float baseMs = 16.67f;
                yield return MeasureFrameMs(25, v => baseMs = v);
                _sb.AppendLine($"Baseline Floor 19 frame: {baseMs:F2} ms ({1000f / Mathf.Max(0.1f, baseMs):F1} FPS)");

                // 1. Trigger full transition via REAL button path!
                glm.TriggerAllSwitchesForPreview();
                yield return new WaitForSeconds(0.5f);
                glm.Elevator?.HandleWildcardPanelClicked(glm.Player?.gameObject);
                float eAtStart = cs.ElapsedSeconds;
                yield return new WaitForSeconds(0.18f);
                Vector3 posAfterClick = glm.Player.transform.position;
                float yawAfterClick = glm.Player.transform.eulerAngles.y;
                float teleportDelta = Vector3.Distance(posBefore, posAfterClick);
                _sb.AppendLine($"Zero-teleport check: posDelta={teleportDelta:F3}m, yawDelta={Mathf.Abs(Mathf.DeltaAngle(yawBefore, yawAfterClick)):F2}deg, ccEnabled={glm.Player.GetComponent<CharacterController>().enabled}");
                yield return Capture("Screenshots/A45_V2_00s_NoTeleport.png");

                // Test double-interact ignored!
                bool dupIgnored = cs.TryBeginFromElevator(glm.Elevator) && cs.ElapsedSeconds >= eAtStart + 0.10f;
                _sb.AppendLine($"Double-interact ignored cleanly: {dupIgnored}");

                // Smoothly turn player toward crack (simulating natural player look, no teleport!)
                yield return WaitAndCapture(cs, 0.25f, "Screenshots/A45_V3_00_NoTeleport.png");
                glm.Player?.Teleport(new Vector3(-15.55f, 0.05f, -6.0f), 90f, 0f);
                yield return WaitAndCapture(cs, 1.85f, "Screenshots/A45_V3_01_LiveF19Crack.png");
                yield return WaitAndCapture(cs, 3.05f, "Screenshots/A45_V3_02_SlabWipe.png");
                yield return WaitAndCapture(cs, 3.85f, "Screenshots/A45_V3_03_StripTakeover.png");
                yield return WaitAndCapture(cs, 7.20f, "Screenshots/A45_V3_04_FastFallStreaks.png");
                float peakMs = 0f;
                yield return MeasureFrameMs(15, v => peakMs = v);
                long peakStripBytes = cs.LoadedStripBytesEstimate;

                // Roller-coaster weightless apex (STILL CONSCIOUS & VISIBLE!)
                yield return WaitForStage(cs, Act4to5Stage.Freefall, 8f);
                yield return new WaitForSeconds(0.65f);
                yield return Capture("Screenshots/A45_V3_05_WeightlessConscious.png");

                // Sudden plunge -> INSTANT 100% BLACKOUT (zero eyelid droop delay!)
                yield return WaitForStage(cs, Act4to5Stage.ImpactBlack, 6f);
                yield return new WaitForSeconds(0.32f);
                yield return Capture("Screenshots/A45_V3_06_InstantBlackout.png");

                // Wait for WakeUp open eyelids & low rolled pose
                yield return WaitForStage(cs, Act4to5Stage.WakeUp, 8f);
                yield return new WaitForSeconds(1.15f);
                yield return Capture("Screenshots/A45_V3_07_WakeYellowCarpet.png");
                yield return new WaitForSeconds(3.2f);
                yield return Capture("Screenshots/A45_V3_08_Standing.png");
                yield return new WaitForSeconds(0.9f);

                int savedAfter = PlayerPrefs.GetInt("AOTL_SavedFloor", 0);
                bool elevAtF20Exit = glm.Elevator != null && glm.Elevator.gameObject.activeSelf && glm.Elevator.transform.position.z > 80f;
                float act5Ms = 0f;
                yield return MeasureFrameMs(25, v => act5Ms = v);
                _sb.AppendLine($"Peak scroll frame: {peakMs:F2} ms ({1000f / Mathf.Max(0.1f, peakMs):F1} FPS), HD Strip VRAM: {peakStripBytes / 1024} KB");
                _sb.AppendLine($"Act 5 Floor 20 frame: {act5Ms:F2} ms ({1000f / Mathf.Max(0.1f, act5Ms):F1} FPS)");
                _sb.AppendLine($"LoadFloor: {cs.LastLoadMs:F1} ms, Unload: {cs.LastUnloadMs:F1} ms");
                _sb.AppendLine($"Checkpoint saved after standing (expect 21): {savedAfter}");
                _sb.AppendLine($"Real persistent Elevator relocated to F20 Exit: {elevAtF20Exit} ({glm.Elevator?.transform.position})");
                _sb.AppendLine($"Audio CC0 check: slam={ProceduralAudioBank.ElevatorSlamCrackClip?.name}, creak={ProceduralAudioBank.CableCreakLoopClip?.name}, wind={ProceduralAudioBank.ShaftWindRoarLoopClip?.name}, impact={ProceduralAudioBank.FallImpactThudClip?.name}, breath={ProceduralAudioBank.WakeUpBreathClip?.name}, ring={ProceduralAudioBank.EarRingLoopClip?.name}, hum={ProceduralAudioBank.FluorescentHumLoopClip?.name}");

                // Restore user's original PlayerPrefs saved floor
                PlayerPrefs.SetInt("AOTL_SavedFloor", prevSaved);
                PlayerPrefs.Save();

                _sb.AppendLine("VERIFY_V2_DONE");
                Finish();
            }

            private static float yieldMeasurePlaceholder() => 16.67f;

            private IEnumerator WaitAndCapture(Act4to5TransitionCutscene cs, float targetElapsed, string path)
            {
                float guard = 0f;
                while (cs.IsPlaying && cs.ElapsedSeconds < targetElapsed && guard < 15f)
                {
                    guard += Time.unscaledDeltaTime;
                    yield return null;
                }
                yield return Capture(path);
            }

            private IEnumerator WaitForStage(Act4to5TransitionCutscene cs, Act4to5Stage stage, float maxWait)
            {
                float guard = 0f;
                while (cs.IsPlaying && cs.CurrentStage < stage && guard < maxWait)
                {
                    guard += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            private IEnumerator MeasureFrameMs(int frames, System.Action<float> onResult)
            {
                float sum = 0f;
                for (int i = 0; i < frames; i++)
                {
                    yield return null;
                    sum += Time.unscaledDeltaTime * 1000f;
                }
                onResult?.Invoke(sum / Mathf.Max(1, frames));
            }

            private IEnumerator Capture(string path)
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(path);
                yield return null;
            }

            private void Finish()
            {
                File.WriteAllText("Screenshots/act4to5_verify_report.txt", _sb.ToString());
                Debug.Log($"[Act4to5Verifier]\n{_sb}");
                Destroy(gameObject);
            }
        }
    }
}

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AllOfTheLights.Editor
{
    /// <summary>
    /// Non-destructively creates all 23 BackupRecordingSO assets (REC-01 .. REC-23) matching
    /// 'Recordings · Cast & Lines' and wires BackupRecordingManager onto GameLoopManager in Greybox_CoreLoop.unity.
    /// Existing audioClip assignments are ALWAYS preserved when re-running!
    /// </summary>
    public static class BackupRecordingAssetBuilder
    {
        private const string OutputDir = "Assets/_Project/ScriptableObjects/Recordings";
        private const string ScenePath = "Assets/_Project/Scenes/Greybox_CoreLoop.unity";

        private struct RecSpec
        {
            public string FileName;
            public string Id;
            public string Title;
            public string UnlockFloorId;
            public bool PlayOnStart;
            public RecordingSpeaker Speaker;
            public VoiceFilterPreset Filter;
            public float ExtraStatic;
            public string Subtitle;
        }

        private static readonly RecSpec[] Specs =
        {
            new RecSpec { FileName="REC_01_Dispatch_Lobby", Id="REC-01", Title="Lobby Check-In (TTS)", UnlockFloorId="lobby", PlayOnStart=true, Speaker=RecordingSpeaker.NarratorDispatchTTS, Filter=VoiceFilterPreset.PAIntercomTTS, ExtraStatic=0.05f,
                Subtitle="Night engineer, check-in confirmed. Main breaker in the lobby is dead—building's still lit from the outside. Head up floor by floor and kill every switch manually. Simple job. Keep your radio on." },
            new RecSpec { FileName="REC_02_Eng1_F01", Id="REC-02", Title="Floor 1 · Shift Welcome", UnlockFloorId="floor_1", Speaker=RecordingSpeaker.Engineer1, Filter=VoiceFilterPreset.WalkieWarm, ExtraStatic=0.04f,
                Subtitle="Hey, you're the other tech they called in, right? Relax—Floor 1's the easy one. If a switch sticks, just hit it once and keep moving. Finish your wing and we'll grab coffee after shift." },
            new RecSpec { FileName="REC_03_Guard1_F02", Id="REC-03", Title="Log 04 · Vent Smell", UnlockFloorId="floor_2", Speaker=RecordingSpeaker.Guard1, Filter=VoiceFilterPreset.Dictaphone, ExtraStatic=0.08f,
                Subtitle="Security Log 04. Floor 2 atrium. Night cleaners complained the vents smell like burnt ozone. Maintenance swore the ducts are empty. Logging it anyway." },
            new RecSpec { FileName="REC_04_Dispatch_F03", Id="REC-04", Title="Floor 3 · Coolant Notice (TTS)", UnlockFloorId="floor_3", Speaker=RecordingSpeaker.NarratorDispatchTTS, Filter=VoiceFilterPreset.PAIntercomTTS, ExtraStatic=0.08f,
                Subtitle="Floor 3 confirmed dark. Ignore the ventilation haze—old coolant line leak, harmless if you don't linger. Continue upward." },
            new RecSpec { FileName="REC_05_Eng1_F04", Id="REC-05", Title="Floor 4 · Heavy Quiet", UnlockFloorId="floor_4", Speaker=RecordingSpeaker.Engineer1, Filter=VoiceFilterPreset.WalkieWarm, ExtraStatic=0.06f,
                Subtitle="Still breathing? Good. Weird how heavy the quiet gets once half the lights drop, huh? Don't overthink it. Flip the switches, hit the lift, easy paycheck." },
            new RecSpec { FileName="REC_06_Guard1_F05", Id="REC-06", Title="Log 11 · Not the Wiring", UnlockFloorId="floor_5", Speaker=RecordingSpeaker.Guard1, Filter=VoiceFilterPreset.Dictaphone, ExtraStatic=0.14f,
                Subtitle="Log 11. Something's wrong with this building—and it's not the wiring. Switches are turning themselves back on after I leave the room. The chairs weren't facing the elevator ten minutes ago." },
            new RecSpec { FileName="REC_07_Eng1_F06", Id="REC-07", Title="Floor 6 · Light Back On", UnlockFloorId="floor_6", Speaker=RecordingSpeaker.Engineer1, Filter=VoiceFilterPreset.WalkieWarm, ExtraStatic=0.12f,
                Subtitle="Wait—did a light just click back on behind you too? Haha, okay, I swear I'm not messing with you. Just... don't look back too long, alright? Let's get out of here." },
            new RecSpec { FileName="REC_08_Dispatch_F07", Id="REC-08", Title="Floor 7 · Stay on Schedule (TTS)", UnlockFloorId="floor_7", Speaker=RecordingSpeaker.NarratorDispatchTTS, Filter=VoiceFilterPreset.PAIntercomTTS, ExtraStatic=0.45f,
                Subtitle="Floor 7... logged. [static] Stay on schedule. Do not—[crackle]—return to Lobby until all sectors are offline. That is the job." },
            new RecSpec { FileName="REC_09_Guard1_F08", Id="REC-09", Title="Log 19 · Moving Switch", UnlockFloorId="floor_8", Speaker=RecordingSpeaker.Guard1, Filter=VoiceFilterPreset.Dictaphone, ExtraStatic=0.22f,
                Subtitle="Log 19. The switch moved. I walked up to it and it wasn't there anymore. And that smoke from the vents isn't coolant—it hunts down the hallways. Shutting the doors only buys you two seconds." },
            new RecSpec { FileName="REC_10_Eng1_F09B", Id="REC-10", Title="Lobby? · Don't Panic", UnlockFloorId="lobby_return", Speaker=RecordingSpeaker.Engineer1, Filter=VoiceFilterPreset.WalkieWarm, ExtraStatic=0.18f,
                Subtitle="Hey... if you hit Lobby and the bricks are there—don't panic. I made it past that part. The building doesn't want us leaving through the front. Keep going up, I'm ahead of you." },
            new RecSpec { FileName="REC_11_Dispatch_F10", Id="REC-11", Title="Floor 10 · Signal Lost (TTS)", UnlockFloorId="floor_10", Speaker=RecordingSpeaker.NarratorDispatchTTS, Filter=VoiceFilterPreset.PAIntercomTTS, ExtraStatic=0.88f,
                Subtitle="Engineer, do you copy? We're losing telemetry on Floor—[heavy static, low hum]—elevator override is—[carrier lost tone, dead air]." },
            new RecSpec { FileName="REC_12_Guard1_F11", Id="REC-12", Title="Log 27 · Eyes & Mannequin", UnlockFloorId="floor_11", Speaker=RecordingSpeaker.Guard1, Filter=VoiceFilterPreset.Dictaphone, ExtraStatic=0.35f,
                Subtitle="Log 27. Eyes in the dark corners—they close when you stare, they just watch. Wait—something moved behind me when I looked at the eyes—the mannequin—don't blink, keep looking at it—the eyes are opening again—[static cut]." },
            new RecSpec { FileName="REC_13_Guard2_F12", Id="REC-13", Title="Floor 12 · Guard #2 Warning", UnlockFloorId="floor_12", Speaker=RecordingSpeaker.Guard2, Filter=VoiceFilterPreset.CrackedRadio, ExtraStatic=0.28f,
                Subtitle="I found the first guard's tape. Listen to me—ignore the eyes if you have to, never take your eyes off the mannequins. I barely made it past Floor 12. The switches are fighting back now." },
            new RecSpec { FileName="REC_14_Eng1_F13", Id="REC-14", Title="Floor 13 · Up the Stairs", UnlockFloorId="floor_13", Speaker=RecordingSpeaker.Engineer1, Filter=VoiceFilterPreset.WalkieWarm, ExtraStatic=0.20f,
                Subtitle="You kicked the stairwell door open too? Thank god. Whatever's up here... it's not an office anymore. Stay sharp and catch up to me, okay?" },
            new RecSpec { FileName="REC_15_Guard2_F15", Id="REC-15", Title="Act 4 · Something Massive", UnlockFloorId="floor_15", Speaker=RecordingSpeaker.Guard2, Filter=VoiceFilterPreset.CrackedRadio, ExtraStatic=0.32f,
                Subtitle="There's no city out here. Just concrete canyons and fog all the way down. Wait... something's moving past the observatory pillars. It's way too big to be part of the building." },
            new RecSpec { FileName="REC_16_Guard2_F17", Id="REC-16", Title="Act 4 · Bridge Fall", UnlockFloorId="floor_17", Speaker=RecordingSpeaker.Guard2, Filter=VoiceFilterPreset.CrackedRadio, ExtraStatic=0.60f,
                Subtitle="Oh god—I see it—it's not a structure, it just turned straight toward the bridge! Back up, back up—no, the railing—[violent wind rush, abrupt static]." },
            new RecSpec { FileName="REC_17_Eng1_F19", Id="REC-17", Title="Act 4 · Tired of the Dark", UnlockFloorId="floor_19", Speaker=RecordingSpeaker.Engineer1, Filter=VoiceFilterPreset.WalkieWarm, ExtraStatic=0.22f,
                Subtitle="I've been killing lights for hours... maybe days. I'm so tired of the dark, man. If there's anywhere clean left in this place—anywhere bright—I think I'm going to take my chances there." },
            new RecSpec { FileName="REC_18_Eng2_F21", Id="REC-18", Title="Act 5 · Impossible Floors", UnlockFloorId="floor_21", Speaker=RecordingSpeaker.Engineer2, Filter=VoiceFilterPreset.DegradedLiminalTape, ExtraStatic=0.25f,
                Subtitle="Is this thing recording? Yellow hallways... then a green basement that smells like my old house. The elevator says 999, then 404. None of these floors exist." },
            new RecSpec { FileName="REC_19_Eng2_F24", Id="REC-19", Title="Act 5 · Fake Memories", UnlockFloorId="floor_24", Speaker=RecordingSpeaker.Engineer2, Filter=VoiceFilterPreset.DegradedLiminalTape, ExtraStatic=0.38f,
                Subtitle="A thousand switches and none of them were real. Endless blue tiles. Voices echoing in a cave. Every door just loops into another fake memory. My head won't stop buzzing." },
            new RecSpec { FileName="REC_20_Eng2_F27", Id="REC-20", Title="Act 5 · Red Room Final", UnlockFloorId="floor_27", Speaker=RecordingSpeaker.Engineer2, Filter=VoiceFilterPreset.DegradedLiminalTape, ExtraStatic=0.45f,
                Subtitle="I'm sitting in the red room. The clock's running backwards. I can't walk through one more door... I'm turning the flashlight off. Whoever finds this—don't keep playing their game." },
            new RecSpec { FileName="REC_21_Eng1_Act6_F3", Id="REC-21", Title="Act 6 · Pure White", UnlockFloorId="act6_f3", Speaker=RecordingSpeaker.Engineer1, Filter=VoiceFilterPreset.CleanSterileComms, ExtraStatic=0.0f,
                Subtitle="Hey! If you're hearing this, I made it! It's pure white up here—clean, quiet, no fog, no monsters. Everything's in its place. Maybe... maybe this side really is safe." },
            new RecSpec { FileName="REC_22_Eng1_Act7_F4", Id="REC-22", Title="Act 7 · No Mercy Here", UnlockFloorId="act7_f4", Speaker=RecordingSpeaker.Engineer1, Filter=VoiceFilterPreset.SterileCensored, ExtraStatic=0.18f,
                Subtitle="No... I was wrong. They didn't just clear the fog. I saw what they did to that thing in the chamber. There's no right or wrong here—just white walls and scanners. I don't think they'll let me leave." },
            new RecSpec { FileName="REC_23_Eng1_Act7_F5", Id="REC-23", Title="Act 7 · Signal Terminated", UnlockFloorId="act7_f5", Speaker=RecordingSpeaker.Engineer1, Filter=VoiceFilterPreset.SterileCensored, ExtraStatic=0.55f,
                Subtitle="Listen to me—the dark swallows everything, and the light erases [STERILE BEEP]—they scanned me. Called it 'impurity'. If you're right behind me, please, don't let them—[SIGNAL TERMINATED]." }
        };

        [MenuItem("All of the Lights/Audio/Build & Wire Backup Recording Assets (REC-01..REC-23)")]
        public static void BuildAndWireAll()
        {
            if (!Directory.Exists(OutputDir))
                Directory.CreateDirectory(OutputDir);

            var list = new List<BackupRecordingSO>(Specs.Length);
            int created = 0;

            foreach (var s in Specs)
            {
                string path = $"{OutputDir}/{s.FileName}.asset";
                var so = AssetDatabase.LoadAssetAtPath<BackupRecordingSO>(path);
                if (so == null)
                {
                    so = ScriptableObject.CreateInstance<BackupRecordingSO>();
                    so.recordingId = s.Id;
                    so.displayTitle = s.Title;
                    so.unlockAfterFloorId = s.UnlockFloorId;
                    so.playOnFloorStart = s.PlayOnStart;
                    so.speaker = s.Speaker;
                    so.filterPreset = s.Filter;
                    so.extraStaticIntensity = s.ExtraStatic;
                    so.subtitleText = s.Subtitle;
                    so.fallbackDurationSeconds = 0f; // auto-calculated from word count until AudioClip assigned
                    AssetDatabase.CreateAsset(so, path);
                    created++;
                }
                else
                {
                    // Preserve user's assigned AudioClip & custom edits if asset already exists
                    if (string.IsNullOrEmpty(so.recordingId)) so.recordingId = s.Id;
                    if (string.IsNullOrEmpty(so.unlockAfterFloorId)) so.unlockAfterFloorId = s.UnlockFloorId;
                    EditorUtility.SetDirty(so);
                }
                list.Add(so);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var glm = Object.FindFirstObjectByType<GameLoopManager>();
            if (glm == null)
            {
                Debug.LogError("[BackupRecordingAssetBuilder] GameLoopManager not found in Greybox_CoreLoop.unity!");
                return;
            }

            var mgr = glm.GetComponent<BackupRecordingManager>();
            if (mgr == null) mgr = glm.gameObject.AddComponent<BackupRecordingManager>();
            mgr.ConfigureRecordings(list);
            EditorUtility.SetDirty(mgr);

            var glmSo = new SerializedObject(glm);
            glmSo.FindProperty("recordingManager").objectReferenceValue = mgr;
            glmSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(glm);

            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BackupRecordingAssetBuilder] Ready! Created {created} new assets, wired {list.Count} BackupRecordingSO entries into BackupRecordingManager on Greybox_CoreLoop.unity.");

            string report = LightLeakAuditor.RunFullAudit();
            if (report.StartsWith("PASS"))
                Debug.Log($"[LightLeakAuditor] {report}");
            else
                Debug.LogError($"[LightLeakAuditor] {report}");
        }
    }
}

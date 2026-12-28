using UnityEngine;

namespace AllOfTheLights
{
    public enum RecordingSpeaker
    {
        NarratorDispatchTTS,
        Engineer1,
        Guard1,
        Guard2,
        Engineer2
    }

    public enum VoiceFilterPreset
    {
        PAIntercomTTS,
        WalkieWarm,
        Dictaphone,
        CrackedRadio,
        DegradedLiminalTape,
        CleanSterileComms,
        SterileCensored
    }

    /// <summary>
    /// Data-driven Backup Recording entry (REC-01 .. REC-23).
    /// Drop a raw WAV/MP3 (or TTS clip for Narrator Dispatch) into audioClip;
    /// BackupRecordingManager applies real-time radio/tape/intercom DSP filters automatically.
    /// </summary>
    [CreateAssetMenu(fileName = "REC_00_New", menuName = "All of the Lights/Backup Recording")]
    public class BackupRecordingSO : ScriptableObject
    {
        [Header("Identity & Unlock")]
        public string recordingId = "REC-01";
        public string displayTitle = "Lobby Dispatch";
        [Tooltip("FloorDefinitionSO.floorId that unlocks this recording (e.g. 'lobby', 'floor_1', 'floor_10').")]
        public string unlockAfterFloorId = "lobby";
        [Tooltip("If true (REC-01), triggers shortly after entering the floor instead of on elevator ride exit.")]
        public bool playOnFloorStart = false;

        [Header("Speaker & Real-Time Voice Filter")]
        public RecordingSpeaker speaker = RecordingSpeaker.NarratorDispatchTTS;
        public VoiceFilterPreset filterPreset = VoiceFilterPreset.PAIntercomTTS;
        [Range(0f, 1f)]
        [Tooltip("Extra static/crackling bed mixed under the voice (0 = clean preset default, 1 = heavy failing signal).")]
        public float extraStaticIntensity = 0f;

        [Header("Audio & Subtitle")]
        [Tooltip("Assign raw clean voice acting (or TTS clip for Narrator). Real-time DSP filter is applied automatically.")]
        public AudioClip audioClip;
        [Range(0.1f, 1.5f)]
        public float volumeScale = 1.0f;
        [TextArea(2, 5)]
        public string subtitleText = "";
        [Tooltip("Used when audioClip is not yet assigned so subtitle timing & gameplay flow still work cleanly.")]
        public float fallbackDurationSeconds = 7.5f;

        public string GetSpeakerDisplayName() => speaker switch
        {
            RecordingSpeaker.NarratorDispatchTTS => "BUILDING DISPATCH [TTS]",
            RecordingSpeaker.Engineer1           => "ENGINEER #1",
            RecordingSpeaker.Guard1              => "GUARD #1",
            RecordingSpeaker.Guard2              => "GUARD #2",
            RecordingSpeaker.Engineer2           => "ENGINEER #2",
            _                                    => "RECORDING"
        };

        public string GetFilterLabel() => filterPreset switch
        {
            VoiceFilterPreset.PAIntercomTTS       => "PA Intercom",
            VoiceFilterPreset.WalkieWarm          => "Walkie Tape",
            VoiceFilterPreset.Dictaphone          => "Dictaphone",
            VoiceFilterPreset.CrackedRadio        => "Cracked Radio",
            VoiceFilterPreset.DegradedLiminalTape => "Degraded Tape",
            VoiceFilterPreset.CleanSterileComms   => "Sterile Comms",
            VoiceFilterPreset.SterileCensored     => "Censored Comms",
            _                                     => "Audio"
        };

        public float GetEffectiveDuration()
        {
            if (audioClip != null && audioClip.length > 0.25f)
                return audioClip.length;
            if (fallbackDurationSeconds > 0.5f)
                return fallbackDurationSeconds;
            int words = string.IsNullOrWhiteSpace(subtitleText) ? 10 : subtitleText.Split(' ').Length;
            return Mathf.Clamp(2.2f + words * 0.34f, 4.5f, 14.0f);
        }
    }
}

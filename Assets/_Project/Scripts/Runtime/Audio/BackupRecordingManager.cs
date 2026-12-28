using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Plays and persists multi-character Backup Recordings (Narrator TTS + 4 VA characters)
    /// with real-time Unity DSP radio/tape/intercom distortion filters.
    /// - Automatically unlocks & plays recordings as a reward inside the elevator ride (non-blocking:
    ///   continues smoothly as an earpiece overlay if the next floor's doors open mid-recording).
    /// - Supports live replay inside the Pause Menu 'Recordings' tab (ignoreListenerPause = true).
    /// - Works cleanly even before VA/TTS AudioClips are dropped in (plays radio click + filtered bed + timed subtitle).
    /// </summary>
    public class BackupRecordingManager : MonoBehaviour
    {
        public static BackupRecordingManager Instance { get; private set; }

        private const string SaveKeyUnlocked = "AOTL_UnlockedRecordings";

        [Header("Ordered Backup Recordings (REC-01 .. REC-23)")]
        [SerializeField] private List<BackupRecordingSO> recordings = new List<BackupRecordingSO>();

        [Header("Playback Tuning")]
        [SerializeField] private float elevatorRideStartDelay = 0.65f;
        [SerializeField] private float floorStartDelay = 1.45f;
        [Range(0f, 1.5f)] [SerializeField] private float masterVoiceGain = 0.92f;
        [Range(0f, 0.25f)] [SerializeField] private float baseHissVolume = 0.045f;

        private AudioSource _voiceSource;
        private AudioSource _hissSource;
        private AudioSource _sfxClickSource;
        private AudioHighPassFilter _highPass;
        private AudioLowPassFilter _lowPass;
        private AudioDistortionFilter _distortion;
        private AudioReverbFilter _reverb;

        private AudioClip _hissLoopClip;
        private AudioClip _radioClickOnClip;
        private AudioClip _radioClickOffClip;
        private AudioClip _sterileBeepClip;

        private readonly HashSet<string> _unlockedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _playedThisSessionIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private BackupRecordingSO _activeRecording;
        private Coroutine _playbackRoutine;
        private bool _playingInPausePreview;
        private float _wowClock;
        private bool _enablePitchWow;

        public IReadOnlyList<BackupRecordingSO> AllRecordings => recordings;
        public BackupRecordingSO ActiveRecording => _activeRecording;
        public bool IsPlaying => _activeRecording != null;
        public int UnlockedCount => _unlockedIds.Count;
        public int TotalCount => recordings != null ? recordings.Count : 0;

        public event Action<BackupRecordingSO> OnRecordingStarted;
        public event Action OnRecordingFinished;
        public event Action OnUnlockedListChanged;

        public void ConfigureRecordings(List<BackupRecordingSO> list)
        {
            recordings = list ?? new List<BackupRecordingSO>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            BuildAudioChain();
            BuildUtilityClips();
            LoadUnlockedFromPrefs();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_hissLoopClip != null) Destroy(_hissLoopClip);
            if (_radioClickOnClip != null) Destroy(_radioClickOnClip);
            if (_radioClickOffClip != null) Destroy(_radioClickOffClip);
            if (_sterileBeepClip != null) Destroy(_sterileBeepClip);
        }

        private void Update()
        {
            if (_activeRecording == null) return;

            float sfxScale = GameSettingsManager.SfxVolumeScale;
            if (_voiceSource != null)
            {
                _voiceSource.volume = masterVoiceGain * _activeRecording.volumeScale * sfxScale;
                if (_enablePitchWow)
                {
                    _wowClock += Time.unscaledDeltaTime;
                    _voiceSource.pitch = 1f + Mathf.Sin(_wowClock * 1.9f) * 0.014f + Mathf.Sin(_wowClock * 4.7f) * 0.005f;
                }
                else
                {
                    _voiceSource.pitch = 1f;
                }
            }
            if (_hissSource != null && _hissSource.isPlaying)
            {
                float staticBoost = 1f + _activeRecording.extraStaticIntensity * 2.2f;
                _hissSource.volume = baseHissVolume * staticBoost * sfxScale;
            }
        }

        public bool IsUnlocked(BackupRecordingSO rec)
        {
            return rec != null && !string.IsNullOrEmpty(rec.recordingId) && _unlockedIds.Contains(rec.recordingId);
        }

        public List<BackupRecordingSO> GetUnlockedRecordings()
        {
            var result = new List<BackupRecordingSO>();
            if (recordings == null) return result;
            for (int i = 0; i < recordings.Count; i++)
            {
                var r = recordings[i];
                if (r != null && IsUnlocked(r))
                    result.Add(r);
            }
            return result;
        }

        public void ClearUnlockedRecordings()
        {
            StopRecording();
            _unlockedIds.Clear();
            _playedThisSessionIds.Clear();
            PlayerPrefs.DeleteKey(SaveKeyUnlocked);
            PlayerPrefs.Save();
            OnUnlockedListChanged?.Invoke();
        }

        /// <summary>
        /// Called when a floor is entered (triggers playOnFloorStart recordings such as REC-01 in Hotel Lobby).
        /// </summary>
        public void NotifyFloorEntered(string floorId)
        {
            if (string.IsNullOrEmpty(floorId) || recordings == null) return;
            for (int i = 0; i < recordings.Count; i++)
            {
                var rec = recordings[i];
                if (rec == null || !rec.playOnFloorStart) continue;
                if (!string.Equals(rec.unlockAfterFloorId, floorId, StringComparison.OrdinalIgnoreCase)) continue;

                UnlockRecording(rec);
                if (_playedThisSessionIds.Add(rec.recordingId))
                    PlayRecording(rec, allowWhilePaused: false, delaySeconds: floorStartDelay);
                break;
            }
        }

        /// <summary>
        /// Called when the player finishes a floor and begins riding the elevator to the next floor.
        /// </summary>
        public void NotifyFloorCompletedInElevator(string completedFloorId)
        {
            if (string.IsNullOrEmpty(completedFloorId) || recordings == null) return;
            for (int i = 0; i < recordings.Count; i++)
            {
                var rec = recordings[i];
                if (rec == null || rec.playOnFloorStart) continue;
                if (!string.Equals(rec.unlockAfterFloorId, completedFloorId, StringComparison.OrdinalIgnoreCase)) continue;

                UnlockRecording(rec);
                if (_playedThisSessionIds.Add(rec.recordingId))
                    PlayRecording(rec, allowWhilePaused: false, delaySeconds: elevatorRideStartDelay);
                break;
            }
        }

        public void UnlockRecording(BackupRecordingSO rec)
        {
            if (rec == null || string.IsNullOrEmpty(rec.recordingId)) return;
            if (_unlockedIds.Add(rec.recordingId))
            {
                SaveUnlockedToPrefs();
                OnUnlockedListChanged?.Invoke();
            }
        }

        public void PlayRecording(BackupRecordingSO rec, bool allowWhilePaused = false, float delaySeconds = 0f)
        {
            if (rec == null) return;
            StopRecording();

            _playingInPausePreview = allowWhilePaused;
            _playbackRoutine = StartCoroutine(PlayRecordingRoutine(rec, allowWhilePaused, delaySeconds));
        }

        public void StopRecording()
        {
            if (_playbackRoutine != null)
            {
                StopCoroutine(_playbackRoutine);
                _playbackRoutine = null;
            }
            if (_voiceSource != null) { _voiceSource.Stop(); _voiceSource.clip = null; _voiceSource.pitch = 1f; }
            if (_hissSource != null) { _hissSource.Stop(); }
            if (_sfxClickSource != null) { _sfxClickSource.Stop(); }

            bool wasPlaying = _activeRecording != null;
            _activeRecording = null;
            _playingInPausePreview = false;
            _enablePitchWow = false;
            if (wasPlaying)
                OnRecordingFinished?.Invoke();
        }

        private IEnumerator PlayRecordingRoutine(BackupRecordingSO rec, bool allowWhilePaused, float delaySeconds)
        {
            if (delaySeconds > 0.01f)
            {
                float d = 0f;
                while (d < delaySeconds)
                {
                    if (allowWhilePaused || !GameSettingsManager.IsGamePaused)
                        d += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            _activeRecording = rec;
            _wowClock = 0f;
            ApplyFilterPreset(rec.filterPreset, rec.extraStaticIntensity, allowWhilePaused);

            OnRecordingStarted?.Invoke(rec);

            // Intro radio / cassette click (or sterile tone for Light comms)
            float sfxScale = GameSettingsManager.SfxVolumeScale;
            if (_sfxClickSource != null)
            {
                AudioClip intro = (rec.filterPreset == VoiceFilterPreset.CleanSterileComms || rec.filterPreset == VoiceFilterPreset.SterileCensored)
                    ? _sterileBeepClip
                    : _radioClickOnClip;
                _sfxClickSource.PlayOneShot(intro, 0.42f * sfxScale);
            }

            // Start subtle filtered static/tape hiss bed
            if (_hissSource != null && _hissLoopClip != null)
            {
                float staticBoost = 1f + rec.extraStaticIntensity * 2.2f;
                _hissSource.clip = _hissLoopClip;
                _hissSource.volume = baseHissVolume * staticBoost * sfxScale;
                _hissSource.Play();
            }

            float waitIntro = 0.18f;
            float tIntro = 0f;
            while (tIntro < waitIntro)
            {
                if (allowWhilePaused || !GameSettingsManager.IsGamePaused)
                    tIntro += Time.unscaledDeltaTime;
                yield return null;
            }

            float duration = rec.GetEffectiveDuration();
            if (_voiceSource != null && rec.audioClip != null)
            {
                _voiceSource.clip = rec.audioClip;
                _voiceSource.volume = masterVoiceGain * rec.volumeScale * GameSettingsManager.SfxVolumeScale;
                _voiceSource.Play();
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (!allowWhilePaused && GameSettingsManager.IsGamePaused)
                {
                    yield return null;
                    continue;
                }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (_voiceSource != null && _voiceSource.isPlaying)
                _voiceSource.Stop();
            if (_hissSource != null && _hissSource.isPlaying)
                _hissSource.Stop();

            if (_sfxClickSource != null)
            {
                AudioClip outro = rec.filterPreset == VoiceFilterPreset.SterileCensored
                    ? _sterileBeepClip
                    : _radioClickOffClip;
                _sfxClickSource.PlayOneShot(outro, 0.38f * GameSettingsManager.SfxVolumeScale);
            }

            _activeRecording = null;
            _playingInPausePreview = false;
            _enablePitchWow = false;
            _playbackRoutine = null;
            OnRecordingFinished?.Invoke();
        }

        private void ApplyFilterPreset(VoiceFilterPreset preset, float extraStatic, bool ignorePause)
        {
            if (_voiceSource != null) _voiceSource.ignoreListenerPause = ignorePause;
            if (_hissSource != null) _hissSource.ignoreListenerPause = ignorePause;
            if (_sfxClickSource != null) _sfxClickSource.ignoreListenerPause = ignorePause;

            _enablePitchWow = false;
            float dExtra = Mathf.Clamp01(extraStatic) * 0.22f;

            switch (preset)
            {
                case VoiceFilterPreset.PAIntercomTTS:
                    SetDsp(hpHz: 450f, lpHz: 3000f, dist: 0.18f + dExtra, reverb: AudioReverbPreset.Hallway, reverbOn: true);
                    break;
                case VoiceFilterPreset.WalkieWarm:
                    SetDsp(hpHz: 280f, lpHz: 4200f, dist: 0.10f + dExtra, reverb: AudioReverbPreset.Off, reverbOn: false);
                    break;
                case VoiceFilterPreset.Dictaphone:
                    SetDsp(hpHz: 380f, lpHz: 3600f, dist: 0.22f + dExtra, reverb: AudioReverbPreset.Room, reverbOn: true);
                    break;
                case VoiceFilterPreset.CrackedRadio:
                    SetDsp(hpHz: 320f, lpHz: 3700f, dist: 0.28f + dExtra, reverb: AudioReverbPreset.Off, reverbOn: false);
                    break;
                case VoiceFilterPreset.DegradedLiminalTape:
                    SetDsp(hpHz: 300f, lpHz: 2750f, dist: 0.22f + dExtra, reverb: AudioReverbPreset.Room, reverbOn: true);
                    _enablePitchWow = true;
                    break;
                case VoiceFilterPreset.CleanSterileComms:
                    SetDsp(hpHz: 160f, lpHz: 6500f, dist: 0.04f + dExtra, reverb: AudioReverbPreset.Bathroom, reverbOn: true);
                    break;
                case VoiceFilterPreset.SterileCensored:
                    SetDsp(hpHz: 220f, lpHz: 5200f, dist: 0.14f + dExtra, reverb: AudioReverbPreset.Bathroom, reverbOn: true);
                    break;
                default:
                    SetDsp(hpHz: 300f, lpHz: 3800f, dist: 0.12f, reverb: AudioReverbPreset.Off, reverbOn: false);
                    break;
            }
        }

        private void SetDsp(float hpHz, float lpHz, float dist, AudioReverbPreset reverb, bool reverbOn)
        {
            if (_highPass != null) { _highPass.enabled = true; _highPass.cutoffFrequency = hpHz; _highPass.highpassResonanceQ = 1.15f; }
            if (_lowPass != null) { _lowPass.enabled = true; _lowPass.cutoffFrequency = lpHz; _lowPass.lowpassResonanceQ = 1.10f; }
            if (_distortion != null) { _distortion.enabled = dist > 0.01f; _distortion.distortionLevel = Mathf.Clamp(dist, 0f, 0.75f); }
            if (_reverb != null) { _reverb.enabled = reverbOn; if (reverbOn) _reverb.reverbPreset = reverb; }
        }

        private void BuildAudioChain()
        {
            var voiceGo = new GameObject("BackupRecording_VoiceChannel");
            voiceGo.transform.SetParent(transform, false);
            _voiceSource = voiceGo.AddComponent<AudioSource>();
            _voiceSource.playOnAwake = false;
            _voiceSource.loop = false;
            _voiceSource.spatialBlend = 0f;
            _voiceSource.priority = 32;

            _highPass = voiceGo.AddComponent<AudioHighPassFilter>();
            _lowPass = voiceGo.AddComponent<AudioLowPassFilter>();
            _distortion = voiceGo.AddComponent<AudioDistortionFilter>();
            _reverb = voiceGo.AddComponent<AudioReverbFilter>();

            var hissGo = new GameObject("BackupRecording_HissChannel");
            hissGo.transform.SetParent(transform, false);
            _hissSource = hissGo.AddComponent<AudioSource>();
            _hissSource.playOnAwake = false;
            _hissSource.loop = true;
            _hissSource.spatialBlend = 0f;
            _hissSource.volume = 0f;

            var sfxGo = new GameObject("BackupRecording_ClickChannel");
            sfxGo.transform.SetParent(transform, false);
            _sfxClickSource = sfxGo.AddComponent<AudioSource>();
            _sfxClickSource.playOnAwake = false;
            _sfxClickSource.loop = false;
            _sfxClickSource.spatialBlend = 0f;
        }

        private void BuildUtilityClips()
        {
            const int sr = 22050;
            // 2.0s subtle band-limited tape/radio hiss loop
            int hLen = sr * 2;
            float[] hData = new float[hLen];
            float lp = 0f, hp = 0f, prev = 0f;
            for (int i = 0; i < hLen; i++)
            {
                float n = HashNoise(i + 101);
                lp += (n - lp) * 0.28f;
                hp = 0.85f * (hp + lp - prev);
                prev = lp;
                float crackle = (HashNoise(i + 7919) > 0.996f) ? 0.55f : 0f;
                hData[i] = Mathf.Clamp(hp * 0.45f + crackle, -0.95f, 0.95f);
            }
            _hissLoopClip = AudioClip.Create("Rec_TapeHiss", hLen, 1, sr, false);
            _hissLoopClip.SetData(hData, 0);

            _radioClickOnClip = BuildRadioClick(sr, 0.14f, 1280f, 1850f);
            _radioClickOffClip = BuildRadioClick(sr, 0.12f, 980f, 640f);
            _sterileBeepClip = BuildSterileBeep(sr, 0.22f, 1760f);
        }

        private static AudioClip BuildRadioClick(int sr, float dur, float f1, float f2)
        {
            int n = Mathf.RoundToInt(sr * dur);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)n;
                float snap = Mathf.Exp(-t * 75f) * HashNoise(i + 37) * 0.65f;
                float squelch = Mathf.Exp(-t * 28f) * Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(f1, f2, u) * t) * 0.35f;
                d[i] = Mathf.Clamp(snap + squelch, -0.95f, 0.95f);
            }
            var c = AudioClip.Create("Rec_RadioClick", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        private static AudioClip BuildSterileBeep(int sr, float dur, float freq)
        {
            int n = Mathf.RoundToInt(sr * dur);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)n;
                float env = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u * 12f)) * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, (1f - u) * 10f));
                d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.42f * env;
            }
            var c = AudioClip.Create("Rec_SterileBeep", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        private static float HashNoise(int seed)
        {
            seed = (seed << 13) ^ seed;
            return 1.0f - ((seed * (seed * seed * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824.0f;
        }

        private void LoadUnlockedFromPrefs()
        {
            _unlockedIds.Clear();
            string raw = PlayerPrefs.GetString(SaveKeyUnlocked, string.Empty);
            if (string.IsNullOrEmpty(raw)) return;
            foreach (string part in raw.Split('|'))
            {
                if (!string.IsNullOrWhiteSpace(part))
                    _unlockedIds.Add(part.Trim());
            }
        }

        private void SaveUnlockedToPrefs()
        {
            if (_unlockedIds.Count == 0)
            {
                PlayerPrefs.DeleteKey(SaveKeyUnlocked);
            }
            else
            {
                var list = new List<string>(_unlockedIds);
                list.Sort(StringComparer.OrdinalIgnoreCase);
                PlayerPrefs.SetString(SaveKeyUnlocked, string.Join("|", list));
            }
            PlayerPrefs.Save();
        }
    }
}

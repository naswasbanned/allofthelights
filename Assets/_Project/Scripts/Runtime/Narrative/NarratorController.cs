using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Plays event-driven intercom lines (PA chime + subtitle + optional voice clip) synced with GameLoopManager.
    /// Mirrors Story & Narrator tab triggers so Google Sheet lines wire directly into NarratorLineSO assets.
    /// </summary>
    public class NarratorController : MonoBehaviour
    {
        [Header("Master Toggle (UPD-002: Dumped for Self-Driven Story Pivot)")]
        [SerializeField] private bool narratorEnabled = false;
        [SerializeField] private List<NarratorLineSO> lines = new List<NarratorLineSO>();

        public bool IsEnabled => narratorEnabled;

        private readonly HashSet<string> _playedThisFloor = new HashSet<string>();
        private readonly Queue<NarratorLineSO> _queue = new Queue<NarratorLineSO>();
        private AudioSource _voiceSource;
        private Coroutine _playbackRoutine;
        private string _currentFloorId = string.Empty;
        private bool _halfSwitchFired;
        private bool _doorBlockFired;
        private bool _inFogFired;

        public event Action<string, NarratorStage, float> OnSubtitleShow;
        public event Action OnSubtitleHide;

        public string ActiveSubtitle { get; private set; } = string.Empty;

        public void SetLines(List<NarratorLineSO> lineAssets)
        {
            lines = lineAssets ?? new List<NarratorLineSO>();
        }

        private void Awake()
        {
            _voiceSource = gameObject.AddComponent<AudioSource>();
            _voiceSource.spatialBlend = 0f;
            _voiceSource.playOnAwake = false;
            _voiceSource.volume = 0.85f;
        }

        public void SetEnabled(bool enabled)
        {
            narratorEnabled = enabled;
            if (!enabled)
            {
                _queue.Clear();
                if (_playbackRoutine != null) { StopCoroutine(_playbackRoutine); _playbackRoutine = null; }
                ActiveSubtitle = string.Empty;
                OnSubtitleHide?.Invoke();
            }
        }

        public void NotifyFloorEntered(string floorId)
        {
            _currentFloorId = floorId ?? string.Empty;
            _playedThisFloor.Clear();
            _queue.Clear();
            _halfSwitchFired = false;
            _doorBlockFired = false;
            _inFogFired = false;

            if (_playbackRoutine != null)
            {
                StopCoroutine(_playbackRoutine);
                _playbackRoutine = null;
            }
            ActiveSubtitle = string.Empty;
            OnSubtitleHide?.Invoke();

            if (!narratorEnabled) return;
            Trigger(NarratorTrigger.FloorStart);
        }

        public void Trigger(NarratorTrigger trigger)
        {
            if (!narratorEnabled) return;
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                if (line == null || line.trigger != trigger) continue;
                if (!string.IsNullOrEmpty(line.floorIdFilter) && !string.Equals(line.floorIdFilter, _currentFloorId, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (line.playOncePerFloor && _playedThisFloor.Contains(line.lineId))
                    continue;

                _playedThisFloor.Add(line.lineId);
                _queue.Enqueue(line);
            }

            if (_playbackRoutine == null && _queue.Count > 0)
            {
                _playbackRoutine = StartCoroutine(ProcessQueueRoutine());
            }
        }

        public void NotifySwitchProgress(int switchedOff, int total)
        {
            if (total <= 0) return;
            if (switchedOff == 1)
                Trigger(NarratorTrigger.FirstSwitch);
            else if (!_halfSwitchFired && switchedOff >= Mathf.CeilToInt(total * 0.5f) && switchedOff < total)
            {
                _halfSwitchFired = true;
                Trigger(NarratorTrigger.HalfSwitches);
            }
        }

        public void NotifyDoorHeldFog()
        {
            if (_doorBlockFired) return;
            _doorBlockFired = true;
            Trigger(NarratorTrigger.ClosedDoorBlock);
        }

        public void NotifyPlayerInFog(float normalizedHealth)
        {
            if (_inFogFired || normalizedHealth > 0.6f) return;
            _inFogFired = true;
            Trigger(NarratorTrigger.PlayerInFog);
        }

        private IEnumerator ProcessQueueRoutine()
        {
            while (_queue.Count > 0)
            {
                var line = _queue.Dequeue();
                if (line.delaySeconds > 0f)
                    yield return new WaitForSeconds(line.delaySeconds);

                // Soft PA intercom chime before speaking
                ProceduralAudioBank.PlayIntercomChime();
                yield return new WaitForSeconds(0.28f);

                if (line.voiceClip != null && _voiceSource != null)
                {
                    _voiceSource.clip = line.voiceClip;
                    _voiceSource.Play();
                }

                float dur = Mathf.Max(2.0f, line.voiceClip != null ? line.voiceClip.length : line.displayDuration);
                ActiveSubtitle = line.subtitleText;
                OnSubtitleShow?.Invoke(line.subtitleText, line.stage, dur);

                yield return new WaitForSeconds(dur);
                ActiveSubtitle = string.Empty;
                OnSubtitleHide?.Invoke();
                yield return new WaitForSeconds(0.25f);
            }

            _playbackRoutine = null;
        }
    }
}

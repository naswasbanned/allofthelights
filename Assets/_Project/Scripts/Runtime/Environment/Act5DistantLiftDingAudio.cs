using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Pure ambient spatial audio component for Floor 25 (Dead Mall):
    /// plays soft distant elevator "ding" chimes from alternating fake elevator bays
    /// to create an uncanny, disorienting psychological lure without changing any gameplay logic.
    /// </summary>
    public class Act5DistantLiftDingAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip dingClip;
        [SerializeField] private Vector3[] bayLocalPositions;
        [SerializeField] private float minInterval = 9.5f;
        [SerializeField] private float maxInterval = 17.5f;
        [SerializeField] private float volume = 0.24f;

        private AudioSource _source;
        private float _timer;
        private int _lastIdx = -1;

        public void Configure(AudioClip clip, Vector3[] localPositions, float vol = 0.24f, float minInt = 9.5f, float maxInt = 17.5f)
        {
            dingClip = clip;
            bayLocalPositions = localPositions;
            volume = vol;
            minInterval = minInt;
            maxInterval = maxInt;
        }

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            if (_source == null) _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 1f;
            _source.rolloffMode = AudioRolloffMode.Logarithmic;
            _source.minDistance = 4f;
            _source.maxDistance = 62f;
            _source.dopplerLevel = 0f;
            _timer = Random.Range(4.5f, 8.5f);
        }

        private void Update()
        {
            if (dingClip == null || bayLocalPositions == null || bayLocalPositions.Length == 0) return;
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            int idx = Random.Range(0, bayLocalPositions.Length);
            if (bayLocalPositions.Length > 1 && idx == _lastIdx)
                idx = (idx + 1) % bayLocalPositions.Length;
            _lastIdx = idx;

            transform.localPosition = bayLocalPositions[idx];
            _source.pitch = Random.Range(0.94f, 1.05f);
            _source.PlayOneShot(dingClip, volume * GameSettingsManager.AmbienceVolumeScale);
            _timer = Random.Range(minInterval, maxInterval);
        }
    }
}

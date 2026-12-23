using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Attaches the procedural subtle fluorescent ballast hum (AUD-25) to Floor 20's AudioSource at runtime
    /// so zero external WAV file is required yet. Respects Pause/Time.timeScale cleanly.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class Act5FluorescentAudio : MonoBehaviour
    {
        [Range(0f, 0.5f)]
        [SerializeField] private float volume = 0.16f;
        [SerializeField] private AudioClip customHumClip;

        private AudioSource _src;

        private void Awake()
        {
            _src = GetComponent<AudioSource>();
            _src.spatialBlend = 0f;
            _src.loop = true;
            _src.playOnAwake = false;
            _src.volume = volume;
            _src.clip = customHumClip != null ? customHumClip : ProceduralAudioBank.FluorescentHumLoopClip;
        }

        private void OnEnable()
        {
            if (_src != null && _src.clip != null && !_src.isPlaying)
                _src.Play();
        }

        private void OnDisable()
        {
            if (_src != null && _src.isPlaying)
                _src.Stop();
        }
    }
}

using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Procedural subtle 3D ambient hum (Floor 1 harmless distant intercom hum, Act 2 fluorescent buzz, etc.)
    /// synthesized cleanly at runtime so zero external audio files are needed yet.
    /// </summary>
    public class AmbientHumSource : MonoBehaviour
    {
        [SerializeField] private float baseFrequency = 120f;
        [SerializeField] private float volume = 0.09f;
        [SerializeField] private float maxDistance = 14f;
        [SerializeField] private bool spatial3D = true;

        private AudioSource _src;

        public void Configure(float freq = 120f, float vol = 0.09f, float maxDist = 14f, bool is3D = true)
        {
            baseFrequency = freq;
            volume = vol;
            maxDistance = maxDist;
            spatial3D = is3D;
        }

        private void Start()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.loop = true;
            _src.playOnAwake = false;
            _src.spatialBlend = spatial3D ? 1f : 0f;
            _src.minDistance = 1.5f;
            _src.maxDistance = maxDistance;
            _src.rolloffMode = AudioRolloffMode.Linear;
            _src.clip = BuildHumClip(baseFrequency);
            RefreshVolume();
            _src.Play();
        }

        private void OnEnable()
        {
            GameSettingsManager.OnSettingsApplied += RefreshVolume;
            RefreshVolume();
        }

        private void OnDisable()
        {
            GameSettingsManager.OnSettingsApplied -= RefreshVolume;
        }

        public void RefreshVolume()
        {
            if (_src != null)
                _src.volume = volume * GameSettingsManager.AmbienceVolumeScale;
        }

        private static AudioClip BuildHumClip(float freq)
        {
            int sr = 22050;
            int len = sr * 2;
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float s1 = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.55f;
                float s2 = Mathf.Sin(2f * Mathf.PI * (freq * 2f) * t) * 0.22f;
                float s3 = Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * t) * 0.18f;
                float mod = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 1.5f * t);
                data[i] = (s1 + s2 + s3) * mod * 0.35f;
            }
            var clip = AudioClip.Create($"Hum_{freq:F0}", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

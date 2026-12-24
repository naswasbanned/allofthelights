using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 26 (666 — Endless Red Waiting Room) Option B "Hush" controller:
    /// Starts with a roaring crimson neon drone; each flipped switch smoothly lowers the
    /// roar until flipping the final switch drops the entire hall into chilling total hush!
    /// </summary>
    public class Act5CrimsonHushController : MonoBehaviour
    {
        [SerializeField] private AudioSource neonRoarSource;
        [SerializeField] private float startVolume = 0.42f;
        [SerializeField] private float targetVolume = 0.42f;

        public void Configure(AudioSource src, float initialVol)
        {
            neonRoarSource = src;
            startVolume = initialVol;
            targetVolume = initialVol;
        }

        private void Start()
        {
            targetVolume = startVolume;
            var glm = GameLoopManager.Instance;
            if (glm != null)
            {
                glm.OnSwitchFlipped += HandleSwitchFlipped;
                glm.OnLastSwitchTriggered += HandleLastSwitch;
            }
        }

        private void OnDestroy()
        {
            var glm = GameLoopManager.Instance;
            if (glm != null)
            {
                glm.OnSwitchFlipped -= HandleSwitchFlipped;
                glm.OnLastSwitchTriggered -= HandleLastSwitch;
            }
        }

        private void HandleSwitchFlipped(int switchedOff, int total)
        {
            if (total <= 0) return;
            float remain = Mathf.Clamp01(1f - (float)switchedOff / total);
            targetVolume = startVolume * remain;
        }

        private void HandleLastSwitch()
        {
            targetVolume = 0f;
        }

        private void Update()
        {
            if (neonRoarSource == null) return;
            if (Mathf.Abs(neonRoarSource.volume - targetVolume) > 0.002f)
                neonRoarSource.volume = Mathf.MoveTowards(neonRoarSource.volume, targetVolume, Time.deltaTime * 0.65f);
        }
    }
}

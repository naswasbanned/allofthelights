using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Act 2 Narrator-taunt switch: when the player approaches within triggerDistance
    /// (trying to flip it cleanly near the elevator/hub), it snaps/relocates to a deeper backup wall spot
    /// and fires NarratorTrigger.SwitchMoved ("Uhh... that seemed a little TOO easy for you...").
    /// </summary>
    [RequireComponent(typeof(LightSwitch))]
    public class RelocatingLightSwitch : MonoBehaviour
    {
        [SerializeField] private Vector3 relocatedLocalPosition;
        [SerializeField] private Vector3 relocatedLocalEuler;
        [SerializeField] private float triggerDistance = 2.6f;
        [SerializeField] private int minSwitchesOffBeforeRelocate = 3;

        private LightSwitch _sw;
        private bool _relocated;

        public void Configure(Vector3 targetLocalPos, Vector3 targetLocalEuler, float distance = 2.6f, int minSw = 3)
        {
            relocatedLocalPosition = targetLocalPos;
            relocatedLocalEuler = targetLocalEuler;
            triggerDistance = distance;
            minSwitchesOffBeforeRelocate = minSw;
        }

        private void Awake()
        {
            _sw = GetComponent<LightSwitch>();
        }

        private void Update()
        {
            if (_relocated || _sw == null || _sw.IsSwitchedOff) return;
            var glm = GameLoopManager.Instance;
            if (glm == null || glm.Player == null) return;
            if (glm.SwitchedOffCount < minSwitchesOffBeforeRelocate) return;

            float dist = Vector3.Distance(glm.Player.transform.position, transform.position);
            if (dist <= triggerDistance)
            {
                _relocated = true;
                ProceduralAudioBank.PlaySwitchOff(transform.position, _sw.SwitchToggleClip);
                transform.localPosition = relocatedLocalPosition;
                transform.localRotation = Quaternion.Euler(relocatedLocalEuler);
                glm.Narrator?.Trigger(NarratorTrigger.SwitchMoved);
            }
        }
    }
}

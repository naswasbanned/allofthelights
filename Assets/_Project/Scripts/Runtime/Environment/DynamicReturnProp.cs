using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Subtle liminal horror prop (e.g. Floor 4 Records Room chair facing the elevator door):
    /// starts hidden, then silently manifests once enough switches are off AND the player is far away
    /// so it feels like it was moved while their back was turned.
    /// </summary>
    public class DynamicReturnProp : MonoBehaviour
    {
        [SerializeField] private GameObject targetProp;
        [SerializeField] private int minSwitchesOff = 4;
        [SerializeField] private float minPlayerDistance = 8.5f;

        private bool _revealed;

        public void Configure(GameObject prop, int requiredSwitches = 4, float safeDistance = 8.5f)
        {
            targetProp = prop;
            minSwitchesOff = requiredSwitches;
            minPlayerDistance = safeDistance;
        }

        private void Awake()
        {
            if (targetProp != null)
                targetProp.SetActive(false);
        }

        private void Update()
        {
            if (_revealed || targetProp == null) return;
            var glm = GameLoopManager.Instance;
            if (glm == null || glm.Player == null) return;

            if (glm.SwitchedOffCount < minSwitchesOff) return;

            float dist = Vector3.Distance(glm.Player.transform.position, targetProp.transform.position);
            if (dist >= minPlayerDistance)
            {
                _revealed = true;
                targetProp.SetActive(true);
            }
        }
    }
}

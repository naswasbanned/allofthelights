using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Gentle ankle/knee-deep wading slowdown zone for Act 5 Poolrooms water canals.
    /// Checks actual feet elevation against waterSurfaceY so raised dry decks, islands,
    /// walkways, and staircases inside the same XZ footprint NEVER trigger wading or wet footsteps!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PoolWaterSlowZone : MonoBehaviour
    {
        [Range(0.45f, 1.0f)]
        [SerializeField] private float speedMultiplier = 0.78f;
        [Tooltip("World Y of the water plane top surface. Feet above (waterSurfaceY - 0.02m) are dry!")]
        [SerializeField] private float waterSurfaceY = -0.04f;

        private PlayerController _insidePlayer;
        private bool _appliedSlow;

        public void SetWaterSurfaceY(float y) => waterSurfaceY = y;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            var pc = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
            if (pc == null) return;
            _insidePlayer = pc;
            UpdatePlayerWading(pc);
        }

        private void OnTriggerStay(Collider other)
        {
            var pc = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
            if (pc == null) return;
            _insidePlayer = pc;
            UpdatePlayerWading(pc);
        }

        private void OnTriggerExit(Collider other)
        {
            var pc = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
            if (pc == null) return;
            ClearSlow(pc);
            if (_insidePlayer == pc) _insidePlayer = null;
        }

        private void UpdatePlayerWading(PlayerController pc)
        {
            // Basin floor top is Y = -0.24m; dry decks/walkways/islands are Y >= 0.00m.
            // Player feet (transform.position.y) < waterSurfaceY - 0.02m means actually submerged in water!
            bool isSubmerged = pc.transform.position.y < (waterSurfaceY - 0.02f);
            if (isSubmerged)
            {
                pc.SetMoveSpeedMultiplier(speedMultiplier);
                _appliedSlow = true;
            }
            else if (_appliedSlow)
            {
                pc.SetMoveSpeedMultiplier(1.0f);
                _appliedSlow = false;
            }
        }

        private void ClearSlow(PlayerController pc)
        {
            if (pc != null) pc.SetMoveSpeedMultiplier(1.0f);
            _appliedSlow = false;
        }

        private void OnDisable()
        {
            if (_insidePlayer != null)
            {
                ClearSlow(_insidePlayer);
                _insidePlayer = null;
            }
        }
    }
}

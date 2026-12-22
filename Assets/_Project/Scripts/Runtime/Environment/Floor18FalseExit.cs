using System.Collections;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 18 (Act 4 — The Outer Lobby, Option A): "Every switch you flip pulls the exit further away."
    /// The massive sunlit ground-floor exit recedes to a further waypoint on every switch flip, flickering
    /// as if it is a trick of the light. On the final switch it seals solid, revealing the real way out
    /// is the persistent elevator behind the player.
    /// </summary>
    public class Floor18FalseExit : MonoBehaviour
    {
        [SerializeField] private Transform exitPortal;
        [SerializeField] private Vector3[] localWaypoints;
        [SerializeField] private GameObject exitGlowVisual;
        [SerializeField] private GameObject sealedPanel;
        [SerializeField] private Light exitBeaconLight;

        [SerializeField] private float exitSlideDuration = 0.65f;

        private GameLoopManager _glm;
        private bool _sealed;
        private bool _flickering;
        private int _lastCount;
        private Vector3 _targetLocalPos;
        private bool _hasTarget;

        public void Configure(
            Transform portal,
            Vector3[] waypoints,
            GameObject glowVisual,
            GameObject sealedPanelObj,
            Light beaconLight)
        {
            exitPortal = portal;
            localWaypoints = waypoints;
            exitGlowVisual = glowVisual;
            sealedPanel = sealedPanelObj;
            exitBeaconLight = beaconLight;
        }

        private void OnEnable()
        {
            _glm = GameLoopManager.Instance;
            if (_glm != null) _glm.OnSwitchFlipped += HandleSwitchFlipped;
            if (sealedPanel != null) sealedPanel.SetActive(false);
            _sealed = false;
            _flickering = false;
            _lastCount = 0;
            _hasTarget = false;
            if (exitPortal != null && localWaypoints != null && localWaypoints.Length > 0)
            {
                exitPortal.localPosition = localWaypoints[0];
                _targetLocalPos = localWaypoints[0];
                _hasTarget = true;
            }
        }

        private void OnDisable()
        {
            if (_glm != null) _glm.OnSwitchFlipped -= HandleSwitchFlipped;
        }

        private void OnDestroy()
        {
            if (_glm != null) _glm.OnSwitchFlipped -= HandleSwitchFlipped;
        }

        private void HandleSwitchFlipped(int count, int total)
        {
            if (_sealed || exitPortal == null) return;

            if (total > 0 && count >= total)
            {
                _sealed = true;
                if (localWaypoints != null && localWaypoints.Length > 0)
                {
                    _targetLocalPos = localWaypoints[localWaypoints.Length - 1];
                    if (exitPortal != null) exitPortal.localPosition = _targetLocalPos;
                }
                StartCoroutine(SealRoutine());
                return;
            }

            if (count == _lastCount) return;
            _lastCount = count;

            if (localWaypoints != null && localWaypoints.Length > 0)
            {
                int idx = Mathf.Clamp(count, 0, localWaypoints.Length - 1);
                _targetLocalPos = localWaypoints[idx];
                _hasTarget = true;
            }

            if (exitBeaconLight != null)
                exitBeaconLight.intensity = Mathf.Max(2.5f, exitBeaconLight.intensity * 0.92f);

            if (!_flickering)
                StartCoroutine(FlickerRoutine());
        }

        private void Update()
        {
            if (_hasTarget && exitPortal != null)
            {
                float speed = 1f / Mathf.Max(0.15f, exitSlideDuration);
                exitPortal.localPosition = Vector3.Lerp(exitPortal.localPosition, _targetLocalPos, Time.deltaTime * speed * 4.5f);
            }
        }

        private IEnumerator FlickerRoutine()
        {
            _flickering = true;
            ProceduralAudioBank.PlayDoor(exitPortal.position, opening: false);
            if (exitGlowVisual != null) exitGlowVisual.SetActive(false);
            yield return new WaitForSeconds(0.11f);
            if (!_sealed && exitGlowVisual != null) exitGlowVisual.SetActive(true);
            yield return new WaitForSeconds(0.06f);
            if (!_sealed && exitGlowVisual != null) exitGlowVisual.SetActive(false);
            yield return new WaitForSeconds(0.05f);
            if (!_sealed && exitGlowVisual != null) exitGlowVisual.SetActive(true);
            _flickering = false;
        }

        private IEnumerator SealRoutine()
        {
            ProceduralAudioBank.PlayDoor(exitPortal.position, opening: false);
            ProceduralAudioBank.PlayPowerDown(exitPortal.position, 0.6f);
            ProceduralAudioBank.PlayElevatorLocked(exitPortal.position);
            if (exitGlowVisual != null) exitGlowVisual.SetActive(false);
            if (sealedPanel != null) sealedPanel.SetActive(true);
            if (exitBeaconLight != null) exitBeaconLight.enabled = false;
            yield break;
        }
    }
}

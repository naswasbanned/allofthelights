using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AllOfTheLights
{
    public class FlashlightController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Light spotLight;
        [SerializeField] private Transform followTarget;
        [SerializeField] private FloorConfigSO config;
        [SerializeField] private AudioClip toggleClip;
        [SerializeField] private PlayerViewmodelController viewmodel;

        [Header("Feel")]
        [SerializeField] private float rotationSmoothSpeed = 16f;
        [SerializeField] private Vector3 localOffset = new Vector3(0.18f, -0.14f, 0.12f);

        private InputAction _toggleAction;
        private bool _isOn;
        private bool _inputEnabled = true;

        public bool IsOn => _isOn;
        public event Action<bool> OnFlashlightToggled;

        public void SetViewmodel(PlayerViewmodelController vm) => viewmodel = vm;

        public void SetConfig(FloorConfigSO floorConfig)
        {
            config = floorConfig;
            ApplyLightParameters();
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
        }

        private void Awake()
        {
            if (spotLight == null)
                spotLight = GetComponent<Light>();
            if (spotLight != null)
            {
                // Never illuminate the first-person Viewmodel layer (prevents blinding white blowout on guard's hand/sleeve!)
                int vmLayer = LayerMask.NameToLayer("Viewmodel");
                if (vmLayer >= 0) spotLight.cullingMask &= ~(1 << vmLayer);
            }

            if (followTarget == null)
            {
                var cam = GetComponentInParent<Camera>();
                if (cam != null) followTarget = cam.transform;
            }
            if (viewmodel == null)
                viewmodel = transform.root.GetComponentInChildren<PlayerViewmodelController>(true);

            // Toggle strictly bound to F per GDD R7
            _toggleAction = new InputAction("Flashlight", InputActionType.Button, "<Keyboard>/f");
            ApplyLightParameters();

            // Starts OFF at floor start per GDD R7
            SetState(false, silent: true);
        }

        private void OnEnable() => _toggleAction?.Enable();
        private void OnDisable() => _toggleAction?.Disable();
        private void OnDestroy() => _toggleAction?.Dispose();

        private void Update()
        {
            if (followTarget != null)
            {
                transform.position = followTarget.TransformPoint(localOffset);
                transform.rotation = Quaternion.Slerp(transform.rotation, followTarget.rotation, Time.deltaTime * rotationSmoothSpeed);
            }

            if (_inputEnabled && _toggleAction.WasPressedThisFrame())
            {
                SetState(!_isOn, silent: false);
            }
        }

        public void SetState(bool on, bool silent = false)
        {
            _isOn = on;
            if (spotLight != null)
                spotLight.enabled = _isOn;
            if (viewmodel != null)
                viewmodel.SetFlashlightState(_isOn, playClickAnim: !silent);

            if (!silent)
                ProceduralAudioBank.PlayFlashlightClick(transform.position, _isOn, toggleClip);

            OnFlashlightToggled?.Invoke(_isOn);
        }

        private void ApplyLightParameters()
        {
            if (spotLight == null || config == null) return;
            spotLight.intensity = config.flashlightIntensity;
            spotLight.range = config.flashlightRange;
            spotLight.spotAngle = config.flashlightSpotAngle;
            spotLight.innerSpotAngle = config.flashlightSpotAngle * 0.52f;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AllOfTheLights
{
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private PlayerViewmodelController viewmodel;
        [SerializeField] private float interactDistance = 3.0f;
        [SerializeField] private float assistSphereRadius = 0.14f;
        [SerializeField] private LayerMask interactLayerMask = ~0;

        private InputAction _interactAction;
        private InputAction _clickAction;
        private IInteractable _currentTarget;
        private int _currentGallerySlot = -1;
        private bool _enabled = true;

        private readonly RaycastHit[] _rayHits = new RaycastHit[16];

        public IInteractable CurrentTarget => _currentTarget;
        public string CurrentPrompt => _currentTarget != null ? _currentTarget.GetPromptText() : (_currentGallerySlot >= 0 ? "[E] Switch Off" : string.Empty);
        public bool HasInteractable => (_currentTarget != null && _currentTarget.CanInteract()) || _currentGallerySlot >= 0;

        public event Action<string, bool> OnPromptChanged;
        private string _lastPrompt = string.Empty;
        private bool _lastCanInteract;

        public void SetInteractionEnabled(bool enabled)
        {
            _enabled = enabled;
            if (!enabled)
            {
                _currentTarget = null;
                _currentGallerySlot = -1;
                EmitPromptIfChanged(string.Empty, false);
            }
        }

        private void Awake()
        {
            if (playerCamera == null)
                playerCamera = GetComponentInChildren<Camera>();
            if (viewmodel == null)
                viewmodel = transform.root.GetComponentInChildren<PlayerViewmodelController>(true);

            RebuildInteractBindings();
            GameSettingsManager.OnBindingsChanged += RebuildInteractBindings;
            _clickAction = new InputAction("InteractClick", InputActionType.Button, "<Mouse>/leftButton");
        }

        private void RebuildInteractBindings()
        {
            bool wasEnabled = _interactAction != null && _interactAction.enabled;
            _interactAction?.Disable();
            _interactAction?.Dispose();

            string kbPath = GameSettingsManager.Instance != null
                ? GameSettingsManager.Instance.GetBindingPath(ControlAction.Interact)
                : "<Keyboard>/e";
            if (string.IsNullOrEmpty(kbPath)) kbPath = "<Keyboard>/e";

            _interactAction = new InputAction("Interact", InputActionType.Button);
            _interactAction.AddBinding(kbPath);
            _interactAction.AddBinding("<Gamepad>/buttonSouth");
            _interactAction.AddBinding("<Gamepad>/buttonWest");
            if (wasEnabled || isActiveAndEnabled) _interactAction.Enable();
        }

        private void OnEnable()
        {
            _interactAction?.Enable();
            _clickAction?.Enable();
        }

        private void OnDisable()
        {
            _interactAction?.Disable();
            _clickAction?.Disable();
        }

        private void OnDestroy()
        {
            GameSettingsManager.OnBindingsChanged -= RebuildInteractBindings;
            _interactAction?.Dispose();
            _clickAction?.Dispose();
        }

        private void Update()
        {
            if (!_enabled || playerCamera == null)
                return;

            ScanTarget();

            bool pressedE = _interactAction != null && _interactAction.WasPressedThisFrame();
            bool pressedClickOnButton = _clickAction != null && _clickAction.WasPressedThisFrame() && _currentTarget is ElevatorButton;
            if (_currentTarget != null && (pressedE || pressedClickOnButton))
            {
                var target = _currentTarget;
                if (target is LightSwitch || target is DoorController)
                    viewmodel?.PlayInteract();
                target.Interact(gameObject);
                if (target != null && !target.Equals(null))
                    EmitPromptIfChanged(target.GetPromptText(), target.CanInteract());
                else
                    EmitPromptIfChanged(string.Empty, false);
            }
            else if (_currentGallerySlot >= 0 && pressedE)
            {
                var gallery = SwitchWallGallerySystem.ActiveInstance;
                if (gallery != null)
                {
                    viewmodel?.PlayInteract();
                    gallery.InteractSlot(_currentGallerySlot);
                    _currentGallerySlot = -1;
                    EmitPromptIfChanged(string.Empty, false);
                }
            }
        }

        private void ScanTarget()
        {
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

            // 1. Exact center raycast (ignoring Player's own colliders and non-interactable triggers like ElevatorSafeZone)
            IInteractable found = FindFirstValidInteractable(ray, useSphereCast: false, out bool hitElevatorPanel, out float solidHitDist);

            // 2. Check GPU-instanced Floor 22 wall switch gallery before spherecast fallback so aiming at a specific dummy switch is razor sharp
            int gallerySlot = -1;
            if (found == null && SwitchWallGallerySystem.ActiveInstance != null)
            {
                float maxGalleryDist = Mathf.Min(interactDistance, solidHitDist + 0.10f);
                if (SwitchWallGallerySystem.ActiveInstance.TryRaycastSwitch(ray, maxGalleryDist, out int slotIdx, out bool isOff, out _) && !isOff)
                    gallerySlot = slotIdx;
            }

            // 3. Gentle aim-assist spherecast ONLY when not aiming directly at the dense elevator button panel or a gallery switch
            if (found == null && gallerySlot < 0 && !hitElevatorPanel && assistSphereRadius > 0.01f)
            {
                found = FindFirstValidInteractable(ray, useSphereCast: true, out _, out _);
            }

            _currentTarget = found;
            _currentGallerySlot = gallerySlot;
            string prompt = found != null ? found.GetPromptText() : (gallerySlot >= 0 ? "[E] Switch Off" : string.Empty);
            bool canInteract = found != null ? found.CanInteract() : (gallerySlot >= 0);
            EmitPromptIfChanged(prompt, canInteract);
        }

        private IInteractable FindFirstValidInteractable(Ray ray, bool useSphereCast, out bool hitElevatorPanel, out float solidHitDist)
        {
            hitElevatorPanel = false;
            solidHitDist = interactDistance;
            int count = useSphereCast
                ? Physics.SphereCastNonAlloc(ray, assistSphereRadius, _rayHits, interactDistance, interactLayerMask, QueryTriggerInteraction.Collide)
                : Physics.RaycastNonAlloc(ray, _rayHits, interactDistance, interactLayerMask, QueryTriggerInteraction.Collide);

            if (count <= 0) return null;

            // Sort hits by distance (tiny array, insertion sort = zero GC)
            for (int i = 1; i < count; i++)
            {
                var key = _rayHits[i];
                int j = i - 1;
                while (j >= 0 && _rayHits[j].distance > key.distance)
                {
                    _rayHits[j + 1] = _rayHits[j];
                    j--;
                }
                _rayHits[j + 1] = key;
            }

            Transform selfRoot = transform.root;

            for (int i = 0; i < count; i++)
            {
                var col = _rayHits[i].collider;
                if (col == null) continue;

                // Never hit the player's own CharacterController or child colliders
                if (col.transform.root == selfRoot) continue;

                var interactable = col.GetComponentInParent<IInteractable>();
                if (interactable != null)
                {
                    // For spherecast fallback, verify line-of-sight isn't blocked by a solid wall
                    if (useSphereCast)
                    {
                        Vector3 toTarget = col.bounds.center - ray.origin;
                        float dist = toTarget.magnitude;
                        if (dist > 0.05f && IsBlockedBySolidWall(ray.origin, toTarget / dist, dist, col.transform.root, selfRoot))
                            continue;
                    }
                    return interactable;
                }

                // Ignore non-interactable triggers (e.g. ElevatorSafeZone) so they never block switches/buttons behind them
                if (col.isTrigger) continue;

                // Stop spherecast fallback from accidentally grabbing neighboring floor buttons on the dense elevator panel
                if (col.GetComponentInParent<ModularElevatorPanel>() != null)
                    hitElevatorPanel = true;

                // Record solid wall distance and stop scanning further
                solidHitDist = _rayHits[i].distance;
                return null;
            }

            return null;
        }

        private bool IsBlockedBySolidWall(Vector3 origin, Vector3 dir, float distance, Transform targetRoot, Transform selfRoot)
        {
            var hits = Physics.RaycastAll(origin, dir, distance, interactLayerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i].collider;
                if (c == null) continue;
                if (c.transform.root == selfRoot) continue;
                if (c.transform.root == targetRoot) continue;
                if (c.GetComponentInParent<IInteractable>() != null) continue;
                return true;
            }
            return false;
        }

        private void EmitPromptIfChanged(string prompt, bool canInteract)
        {
            if (prompt == _lastPrompt && canInteract == _lastCanInteract)
                return;

            _lastPrompt = prompt;
            _lastCanInteract = canInteract;
            OnPromptChanged?.Invoke(prompt, canInteract);
        }
    }
}

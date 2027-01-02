using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// First-person Guard Arms + Heavy Flashlight viewmodel controller driven by Blender-authored
    /// FPS_GuardArms_Flashlight.fbx (5 NLA clips):
    /// - FPS_Idle (loop, Trailer3 bottom-right POV authored natively in Blender)
    /// - FPS_FlashClick (thumb press on top-mounted power switch)
    /// - FPS_Interact (snappy left-hand reach/tap)
    /// - FPS_DoorBash_Fail & FPS_DoorBash_Break (direct clenched left-fist door punches)
    /// - Procedural walk/sprint/crouch bob + mouse-look sway + flashlight raise/lower pose
    /// - MaterialPropertyBlock emissive toggle on FPS_M_FlashLens (dark glass OFF, warm glow ON)
    /// - Auto-hides on Main Menu & lowers gently during Abyss vertigo stare
    /// </summary>
    public class PlayerViewmodelController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Animator animator;
        [SerializeField] private Renderer flashlightRenderer;
        [SerializeField] private int flashlightLensMatIndex = 3;
        [SerializeField] private GameObject lightVisualRoot;
        [SerializeField] private Animator lightAnimator;
        [SerializeField] private Renderer lightDesignatorRenderer;
        [SerializeField] private Camera baseCamera;
        [SerializeField] private Camera viewmodelCamera;
        [SerializeField] private PlayerController player;

        [Header("Procedural Pose Tuning (In-game framing adjustment)")]
        [SerializeField] private float viewmodelFov = 64f;
        [SerializeField] private Vector3 baseLocalPos = new Vector3(0.075f, -0.085f, 0.035f);
        [SerializeField] private Vector3 baseLocalEuler = Vector3.zero;
        [SerializeField] private Vector3 offPosOffset = new Vector3(0.01f, -0.025f, -0.012f);
        [SerializeField] private Vector3 offEulerOffset = new Vector3(5.5f, -1f, 0.8f);
        [SerializeField] private Vector3 abyssPosOffset = new Vector3(0.02f, -0.14f, -0.06f);
        [SerializeField] private Vector3 abyssEulerOffset = new Vector3(18f, 0f, 0f);
        [Tooltip("Safe fallback sun-glare pose: cleanly lowers hand & flashlight out of view without breaking Blender grip/parenting.")]
        [SerializeField] private Vector3 sunShieldPosOffset = new Vector3(0.09f, -0.34f, -0.10f);
        [SerializeField] private Vector3 sunShieldEulerOffset = new Vector3(34f, 8f, -10f);
        [Tooltip("Subtle upward lift applied during Interact so the reaching hand stays clearly visible even while sprinting, without exposing the shoulder edge.")]
        [SerializeField] private Vector3 interactPosOffset = new Vector3(0.0f, 0.042f, -0.035f);
        [SerializeField] private Vector3 interactEulerOffset = new Vector3(-4.5f, 0.0f, 0.0f);
        [SerializeField] private float interactLiftDuration = 0.50f;

        private MaterialPropertyBlock _lensMpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private bool _flashlightOn;
        private bool _useLightFlashlight;
        private int[] _lightEmitMatIndices;
        private int[] _lightHeatMatIndices;
        private bool _abyssLowered;
        private bool _cutsceneHidden;
        private float _onBlend;
        private float _abyssBlend;
        private float _sunShieldBlend;
        private float _interactTimer;
        private float _interactBlend;
        private float _interactPreviewOverride = -1f;
        private float _bobTime;
        private Vector3 _swayPos;
        private Vector3 _swayRot;
        private Vector3 _lastForward;

        private bool _isBashing;
        private Coroutine _bashRoutine;

        public bool IsBashing => _isBashing;
        public bool IsSunShielded => _sunShieldBlend > 0.01f;
        public bool IsUsingLightFlashlight => _useLightFlashlight;
        public bool HasLightFlashlightModel => lightVisualRoot != null;

        private GameObject ActiveVisualRoot => (_useLightFlashlight && lightVisualRoot != null) ? lightVisualRoot : visualRoot;
        private Animator ActiveAnimator => (_useLightFlashlight && lightAnimator != null) ? lightAnimator : animator;

        public void Configure(
            GameObject visual,
            Animator anim,
            Renderer flashRend,
            int lensMatIdx,
            Camera mainCam,
            Camera vmCam,
            PlayerController pc)
        {
            visualRoot = visual;
            animator = anim;
            flashlightRenderer = flashRend;
            flashlightLensMatIndex = lensMatIdx;
            baseCamera = mainCam;
            viewmodelCamera = vmCam;
            player = pc;
            CacheRigBones();
        }

        private void Awake()
        {
            _lensMpb = new MaterialPropertyBlock();
            if (player == null) player = GetComponentInParent<PlayerController>();
            if (baseCamera == null) baseCamera = GetComponentInParent<Camera>();
            CacheRigBones();
            CacheLightFlashlightRenderers();
            if (baseCamera != null) _lastForward = baseCamera.transform.forward;
            ApplyFlashlightModelVisibility();
            ApplyLensVisual(false);
        }

        private void CacheRigBones()
        {
            // Whole-rig replacement authored natively in Blender (FPS_GuardArms_LightDesignator.fbx).
            if (lightVisualRoot == null && visualRoot != null && visualRoot.transform.parent != null)
            {
                var sib = visualRoot.transform.parent.Find("FPS_GuardArms_LightDesignator");
                if (sib != null) lightVisualRoot = sib.gameObject;
            }
            if (lightVisualRoot != null)
            {
                if (lightAnimator == null) lightAnimator = lightVisualRoot.GetComponent<Animator>();
                if (lightDesignatorRenderer == null)
                {
                    var tr = lightVisualRoot.transform.Find("FPS_LightDesignator");
                    if (tr != null) lightDesignatorRenderer = tr.GetComponent<Renderer>();
                }
            }
        }

        private void CacheLightFlashlightRenderers()
        {
            if (lightDesignatorRenderer == null) return;
            var pureList = new List<int>();
            var heatList = new List<int>();
            var mats = lightDesignatorRenderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string mn = mats[i].name;
                if (mn.Contains("EmissivePure") || mn.Contains("OpticPrism")) pureList.Add(i);
                else if (mn.Contains("EmissiveHeat")) heatList.Add(i);
            }
            _lightEmitMatIndices = pureList.ToArray();
            _lightHeatMatIndices = heatList.ToArray();
        }

        /// <summary>
        /// Swaps the entire Blender-authored Arms+Flashlight viewmodel rig between Guard Classic
        /// and The Light's Act 7 Light Designator (exact hand pose preserved natively in Blender).
        /// </summary>
        public void SetLightFlashlightVariant(bool useLight, bool playClickAnim = false)
        {
            if (lightVisualRoot == null) CacheRigBones();
            _useLightFlashlight = useLight && lightVisualRoot != null;
            ApplyFlashlightModelVisibility();
            ApplyLensVisual(_flashlightOn);
            var activeAnim = ActiveAnimator;
            var activeRoot = ActiveVisualRoot;
            if (playClickAnim && activeAnim != null && !_isBashing && activeRoot != null && activeRoot.activeInHierarchy)
                activeAnim.CrossFadeInFixedTime("FlashClick", 0.02f, 0, 0f);
        }

        public void ToggleLightFlashlightVariant(bool playClickAnim = true)
        {
            SetLightFlashlightVariant(!_useLightFlashlight, playClickAnim);
        }

        private void ApplyFlashlightModelVisibility()
        {
            var glm = GameLoopManager.Instance;
            bool hideAll = _cutsceneHidden || (glm != null && glm.IsInMainMenu);
            if (visualRoot != null)
                visualRoot.SetActive(!hideAll && !_useLightFlashlight);
            if (lightVisualRoot != null)
                lightVisualRoot.SetActive(!hideAll && _useLightFlashlight);
            if (flashlightRenderer != null)
                flashlightRenderer.enabled = true;
        }

        public void SetFlashlightState(bool isOn, bool playClickAnim)
        {
            _flashlightOn = isOn;
            ApplyLensVisual(isOn);
            var activeAnim = ActiveAnimator;
            var activeRoot = ActiveVisualRoot;
            if (playClickAnim && activeAnim != null && !_isBashing && activeRoot != null && activeRoot.activeInHierarchy)
            {
                activeAnim.CrossFadeInFixedTime("FlashClick", 0.02f, 0, 0f);
            }
        }

        public void PlayInteract()
        {
            var activeAnim = ActiveAnimator;
            var activeRoot = ActiveVisualRoot;
            if (activeAnim == null || _isBashing || activeRoot == null || !activeRoot.activeInHierarchy) return;
            _interactTimer = interactLiftDuration;
            activeAnim.CrossFadeInFixedTime("Interact", 0.03f, 0, 0f);
        }

        public void SetInteractLiftPreview(float blend01)
        {
            _interactPreviewOverride = blend01;
        }

        public void SetAbyssStarePose(bool lowered)
        {
            _abyssLowered = lowered;
        }

        public void SetSunShieldPose(float blend01)
        {
            _sunShieldBlend = Mathf.Clamp01(blend01);
        }

        public void SetCutsceneHidden(bool hidden)
        {
            _cutsceneHidden = hidden;
            ApplyFlashlightModelVisibility();
            if (viewmodelCamera != null) viewmodelCamera.enabled = !hidden;
        }

        public Coroutine PlayDoorBash(bool isBreakthrough)
        {
            if (_bashRoutine != null) StopCoroutine(_bashRoutine);
            _bashRoutine = StartCoroutine(OneShotActionRoutine(isBreakthrough ? "DoorBash_Break" : "DoorBash_Fail", isBreakthrough ? 0.80f : 0.70f));
            return _bashRoutine;
        }

        public Coroutine PlayDoorSlam()
        {
            if (_bashRoutine != null) StopCoroutine(_bashRoutine);
            _bashRoutine = StartCoroutine(OneShotActionRoutine("DoorSlam", 0.83f));
            return _bashRoutine;
        }

        private IEnumerator OneShotActionRoutine(string stateName, float lockDur)
        {
            _isBashing = true;

            var activeAnim = ActiveAnimator;
            var activeRoot = ActiveVisualRoot;
            if (activeAnim != null && activeRoot != null && activeRoot.activeInHierarchy)
            {
                activeAnim.CrossFadeInFixedTime(stateName, 0.03f, 0, 0f);
            }

            yield return new WaitForSeconds(lockDur);
            _isBashing = false;
            _bashRoutine = null;
        }

        private void ApplyLensVisual(bool isOn)
        {
            if (_lensMpb == null) _lensMpb = new MaterialPropertyBlock();

            if (flashlightRenderer != null)
            {
                var mats = flashlightRenderer.sharedMaterials;
                if (flashlightLensMatIndex >= 0 && flashlightLensMatIndex < mats.Length)
                {
                    flashlightRenderer.GetPropertyBlock(_lensMpb, flashlightLensMatIndex);
                    if (isOn)
                    {
                        _lensMpb.SetColor(BaseColorId, new Color(1.0f, 0.96f, 0.86f, 1f));
                        _lensMpb.SetColor(EmissionColorId, ArtPalette.LightFlashlight * 2.8f);
                    }
                    else
                    {
                        _lensMpb.SetColor(BaseColorId, new Color(0.28f, 0.30f, 0.32f, 1f));
                        _lensMpb.SetColor(EmissionColorId, Color.black);
                    }
                    flashlightRenderer.SetPropertyBlock(_lensMpb, flashlightLensMatIndex);
                }
            }

            if (lightDesignatorRenderer != null)
            {
                if (_lightEmitMatIndices != null)
                {
                    foreach (int idx in _lightEmitMatIndices)
                    {
                        lightDesignatorRenderer.GetPropertyBlock(_lensMpb, idx);
                        _lensMpb.SetColor(EmissionColorId, isOn
                            ? new Color(0.95f, 0.985f, 1.0f, 1f) * 2.6f
                            : new Color(0.76f, 0.88f, 1.0f, 1f) * 0.30f);
                        lightDesignatorRenderer.SetPropertyBlock(_lensMpb, idx);
                    }
                }
                if (_lightHeatMatIndices != null)
                {
                    foreach (int idx in _lightHeatMatIndices)
                    {
                        lightDesignatorRenderer.GetPropertyBlock(_lensMpb, idx);
                        _lensMpb.SetColor(EmissionColorId, isOn
                            ? new Color(1.0f, 0.72f, 0.34f, 1f) * 1.45f
                            : new Color(0.42f, 0.28f, 0.14f, 1f) * 0.25f);
                        lightDesignatorRenderer.SetPropertyBlock(_lensMpb, idx);
                    }
                }
            }
        }

        private void LateUpdate()
        {
            var glm = GameLoopManager.Instance;
            bool hideForMenu = _cutsceneHidden || (glm != null && glm.IsInMainMenu);
            ApplyFlashlightModelVisibility();
            if (viewmodelCamera != null && viewmodelCamera.enabled == hideForMenu)
                viewmodelCamera.enabled = !hideForMenu;

            if (viewmodelCamera != null && !hideForMenu)
                viewmodelCamera.fieldOfView = viewmodelFov;

            var activeRoot = ActiveVisualRoot;
            if (activeRoot == null || hideForMenu) return;

            float dt = Time.deltaTime;
            _onBlend = Mathf.MoveTowards(_onBlend, _flashlightOn ? 1f : 0f, dt * 6.5f);
            _abyssBlend = Mathf.MoveTowards(_abyssBlend, _abyssLowered ? 1f : 0f, dt * 2.5f);

            if (_interactPreviewOverride >= 0f)
            {
                _interactBlend = Mathf.Clamp01(_interactPreviewOverride);
            }
            else if (_interactTimer > 0f)
            {
                _interactTimer -= dt;
                // Smooth bell curve matching FPS_Interact (quick rise -> hold at tap -> soft return)
                float t = 1f - Mathf.Clamp01(_interactTimer / Mathf.Max(0.01f, interactLiftDuration));
                _interactBlend = Mathf.Sin(t * Mathf.PI);
            }
            else
            {
                _interactBlend = Mathf.MoveTowards(_interactBlend, 0f, dt * 8f);
            }

            // Walk/sprint/crouch bob + subtle camera-turn sway (suppressed during bash punch so strike is crisp!)
            Vector3 bobPos = Vector3.zero;
            Vector3 bobRot = Vector3.zero;
            if (player != null && !player.IsInCutscene && !_isBashing)
            {
                if (player.IsMoving)
                {
                    float freq = player.IsCrouching ? 5.2f : (player.IsSprinting ? 12.2f : 8.0f);
                    float amp = player.IsCrouching ? 0.008f : (player.IsSprinting ? 0.024f : 0.013f);
                    _bobTime += dt * freq;
                    bobPos.x = Mathf.Cos(_bobTime * 0.5f) * amp * 1.15f;
                    bobPos.y = Mathf.Sin(_bobTime) * amp;
                    if (player.IsSprinting)
                    {
                        float sprintPitchScale = 1f - (_interactBlend * 0.75f);
                        bobRot.x = (6f + Mathf.Sin(_bobTime) * 2.5f) * sprintPitchScale;
                        bobRot.z = Mathf.Cos(_bobTime * 0.5f) * 3.0f * sprintPitchScale;
                    }
                }
                else
                {
                    _bobTime += dt * 1.4f;
                    bobPos.y = Mathf.Sin(_bobTime) * 0.0025f;
                }
            }

            if (baseCamera != null && !_isBashing)
            {
                Vector3 fwd = baseCamera.transform.forward;
                Vector3 delta = baseCamera.transform.InverseTransformDirection(fwd - _lastForward);
                _lastForward = fwd;
                Vector3 targetSwayPos = new Vector3(Mathf.Clamp(-delta.x * 0.14f, -0.028f, 0.028f), Mathf.Clamp(-delta.y * 0.12f, -0.022f, 0.022f), 0f);
                Vector3 targetSwayRot = new Vector3(Mathf.Clamp(delta.y * 18f, -3.5f, 3.5f), Mathf.Clamp(-delta.x * 18f, -4.0f, 4.0f), Mathf.Clamp(delta.x * 10f, -2.5f, 2.5f));
                _swayPos = Vector3.Lerp(_swayPos, targetSwayPos, dt * 10f);
                _swayRot = Vector3.Lerp(_swayRot, targetSwayRot, dt * 10f);
            }
            else if (baseCamera != null)
            {
                _lastForward = baseCamera.transform.forward;
                _swayPos = Vector3.Lerp(_swayPos, Vector3.zero, dt * 12f);
                _swayRot = Vector3.Lerp(_swayRot, Vector3.zero, dt * 12f);
            }

            Vector3 posePos = Vector3.Lerp(offPosOffset, Vector3.zero, _onBlend)
                + Vector3.Lerp(Vector3.zero, abyssPosOffset, _abyssBlend)
                + Vector3.Lerp(Vector3.zero, sunShieldPosOffset, _sunShieldBlend)
                + Vector3.Lerp(Vector3.zero, interactPosOffset, _interactBlend);
            Vector3 poseRot = Vector3.Lerp(offEulerOffset, Vector3.zero, _onBlend)
                + Vector3.Lerp(Vector3.zero, abyssEulerOffset, _abyssBlend)
                + Vector3.Lerp(Vector3.zero, sunShieldEulerOffset, _sunShieldBlend)
                + Vector3.Lerp(Vector3.zero, interactEulerOffset, _interactBlend);

            activeRoot.transform.localPosition = baseLocalPos + posePos + bobPos + _swayPos;
            activeRoot.transform.localRotation = Quaternion.Euler(baseLocalEuler + poseRot + bobRot + _swayRot);
        }
    }
}

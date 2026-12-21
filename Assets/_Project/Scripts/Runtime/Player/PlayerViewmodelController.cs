using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// First-person Guard Arms + Flashlight viewmodel controller driven by FPS_GuardArms_Flashlight.fbx.
    /// Features:
    /// - Built-in Generic Animator clips: FPS_Idle (loop), FPS_FlashClick, FPS_Interact
    /// - Procedural walk/sprint/crouch bob + mouse-look sway + flashlight raise/lower pose
    /// - MaterialPropertyBlock emissive toggle on FPS_M_FlashLens (dark glass OFF, warm glow ON)
    /// - Procedural left-fist clenched Punch/Bash ("mendobrak") for Floor 13 Exit Stairs Action #1 & #2
    /// - Auto-hides on Main Menu & lowers gently during Abyss vertigo stare
    /// </summary>
    public class PlayerViewmodelController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Animator animator;
        [SerializeField] private Renderer flashlightRenderer;
        [SerializeField] private int flashlightLensMatIndex = 3;
        [SerializeField] private Camera baseCamera;
        [SerializeField] private Camera viewmodelCamera;
        [SerializeField] private PlayerController player;

        [Header("Procedural Pose Tuning (Matches Trailer3 Bottom-Right POV)")]
        [SerializeField] private Vector3 baseLocalPos = new Vector3(0.125f, -0.095f, -0.025f);
        [SerializeField] private Vector3 baseLocalEuler = new Vector3(2.5f, -7f, -2f);
        [SerializeField] private Vector3 offPosOffset = new Vector3(0.01f, -0.028f, -0.015f);
        [SerializeField] private Vector3 offEulerOffset = new Vector3(6f, -1f, 1f);
        [SerializeField] private Vector3 abyssPosOffset = new Vector3(0.02f, -0.14f, -0.06f);
        [SerializeField] private Vector3 abyssEulerOffset = new Vector3(18f, 0f, 0f);

        [Header("Right-Hand Thumb Grip Fix (Removes FBX V-Kink)")]
        [SerializeField] private bool fixRightThumbGrip = true;
        [SerializeField] private Vector3 thumb1RLocalEuler = new Vector3(356f, 68f, 348f);
        [SerializeField] private Vector3 thumb2RLocalEuler = new Vector3(14f, 0f, 0f);
        [SerializeField] private Vector3 thumb3RLocalEuler = new Vector3(354f, 0f, 0f);
        [SerializeField] private Vector3 thumb1RLocalPosOffset = Vector3.zero;

        private Transform _forearmL;
        private Transform _handL;
        private Transform _thumb1R;
        private Transform _thumb2R;
        private Transform _thumb3R;
        private Vector3 _thumb1RRestPos;
        private readonly List<Transform> _leftFingers = new List<Transform>();
        private readonly List<Transform> _leftThumbs = new List<Transform>();

        private MaterialPropertyBlock _lensMpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int FlashClickHash = Animator.StringToHash("FlashClick");
        private static readonly int InteractHash = Animator.StringToHash("Interact");

        private bool _flashlightOn;
        private bool _abyssLowered;
        private float _onBlend;
        private float _abyssBlend;
        private float _bobTime;
        private Vector3 _swayPos;
        private Vector3 _swayRot;
        private Vector3 _lastForward;

        // Procedural door punch-bash override state (applied in LateUpdate AFTER Animator!)
        private bool _isBashing;
        private float _bashWeight;
        private Vector3 _bashRootPos;
        private Vector3 _bashRootEuler;
        private Vector3 _bashForearmLPos;
        private Vector3 _bashForearmLEuler;
        private Vector3 _bashHandLEuler;
        private float _fistCurl;
        private Coroutine _bashRoutine;

        public bool IsBashing => _isBashing;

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
            if (baseCamera != null) _lastForward = baseCamera.transform.forward;
            ApplyLensVisual(false);
        }

        private void CacheRigBones()
        {
            if (visualRoot == null) return;
            _forearmL = null;
            _handL = null;
            _thumb1R = null;
            _thumb2R = null;
            _thumb3R = null;
            _leftFingers.Clear();
            _leftThumbs.Clear();

            foreach (var t in visualRoot.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n == "Forearm.L") _forearmL = t;
                else if (n == "Hand.L") _handL = t;
                else if (n == "Thumb1.R") { _thumb1R = t; _thumb1RRestPos = t.localPosition; }
                else if (n == "Thumb2.R") _thumb2R = t;
                else if (n == "Thumb3.R") _thumb3R = t;
                else if (n.EndsWith(".L") && (n.StartsWith("Index") || n.StartsWith("Middle") || n.StartsWith("Ring") || n.StartsWith("Pinky")))
                    _leftFingers.Add(t);
                else if (n.EndsWith(".L") && n.StartsWith("Thumb"))
                    _leftThumbs.Add(t);
            }
        }

        public void SetFlashlightState(bool isOn, bool playClickAnim)
        {
            _flashlightOn = isOn;
            ApplyLensVisual(isOn);
            if (playClickAnim && animator != null && !_isBashing && visualRoot != null && visualRoot.activeInHierarchy)
            {
                animator.CrossFadeInFixedTime("FlashClick", 0.02f, 0, 0f);
            }
        }

        public void PlayInteract()
        {
            if (animator == null || _isBashing || visualRoot == null || !visualRoot.activeInHierarchy) return;
            animator.CrossFadeInFixedTime("Interact", 0.03f, 0, 0f);
        }

        public void SetAbyssStarePose(bool lowered)
        {
            _abyssLowered = lowered;
        }

        public Coroutine PlayDoorBash(bool isBreakthrough)
        {
            if (_bashRoutine != null) StopCoroutine(_bashRoutine);
            _bashRoutine = StartCoroutine(DoorBashRoutine(isBreakthrough));
            return _bashRoutine;
        }

        private IEnumerator DoorBashRoutine(bool isBreakthrough)
        {
            _isBashing = true;

            float windDur = isBreakthrough ? 0.16f : 0.13f;
            float strikeDur = isBreakthrough ? 0.08f : 0.07f;
            float holdDur = isBreakthrough ? 0.11f : 0.09f;
            float recoverDur = isBreakthrough ? 0.30f : 0.25f;

            // Simple, heavy, direct straight-on fist slam (matches user knock/punch reference!):
            // Minimal rotation, tight straight coil -> flat solid impact -> clean drop back.
            Vector3 windRootPos = new Vector3(-0.02f, 0.00f, -0.04f);
            Vector3 windRootEuler = new Vector3(-1.5f, 2.0f, -1.5f);
            Vector3 windArmLPos = new Vector3(-0.02f, 0.00f, -0.03f);
            Vector3 windArmLEuler = new Vector3(-10f, -8f, 8f);
            Vector3 windHandLEuler = new Vector3(-4f, 4f, 0f);

            // Peak strike: clenched fist drives cleanly straight forward into the door face!
            Vector3 hitRootPos = new Vector3(-0.04f, 0.23f, isBreakthrough ? 0.17f : 0.14f);
            Vector3 hitRootEuler = new Vector3(1.5f, -2.5f, 0.5f);
            Vector3 hitArmLPos = new Vector3(0.01f, 0.02f, 0.05f);
            Vector3 hitArmLEuler = new Vector3(28f, 10f, -6f);
            Vector3 hitHandLEuler = new Vector3(10f, -4f, 0f);

            // 1. Coil / Wind-up
            float t = 0f;
            while (t < windDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / windDur);
                float e = u * u * (3f - 2f * u);
                _bashWeight = e;
                _fistCurl = e;
                _bashRootPos = Vector3.Lerp(Vector3.zero, windRootPos, e);
                _bashRootEuler = Vector3.Lerp(Vector3.zero, windRootEuler, e);
                _bashForearmLPos = Vector3.Lerp(Vector3.zero, windArmLPos, e);
                _bashForearmLEuler = Vector3.Lerp(Vector3.zero, windArmLEuler, e);
                _bashHandLEuler = Vector3.Lerp(Vector3.zero, windHandLEuler, e);
                yield return null;
            }

            // 2. Explosive forward punch ("Mendobrak")
            t = 0f;
            while (t < strikeDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / strikeDur);
                float e = 1f - Mathf.Pow(1f - u, 3.2f);
                _bashWeight = 1f;
                _fistCurl = 1f;
                _bashRootPos = Vector3.Lerp(windRootPos, hitRootPos, e);
                _bashRootEuler = Vector3.Lerp(windRootEuler, hitRootEuler, e);
                _bashForearmLPos = Vector3.Lerp(windArmLPos, hitArmLPos, e);
                _bashForearmLEuler = Vector3.Lerp(windArmLEuler, hitArmLEuler, e);
                _bashHandLEuler = Vector3.Lerp(windHandLEuler, hitHandLEuler, e);
                yield return null;
            }

            // 3. Heavy impact contact shake (subtle vibration against solid steel door!)
            t = 0f;
            while (t < holdDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / holdDur);
                float vib = Mathf.Sin(u * 55f) * 0.018f * (1f - u);
                _bashRootPos = hitRootPos + new Vector3(vib, -vib * 0.6f, -0.02f * u);
                _bashForearmLPos = hitArmLPos + new Vector3(vib * 0.8f, vib * 0.5f, 0f);
                yield return null;
            }

            // 4. Recoil & settle back to ready stance
            t = 0f;
            while (t < recoverDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / recoverDur);
                float e = 1f - Mathf.Pow(1f - u, 2.2f);
                _bashWeight = 1f - e;
                _fistCurl = 1f - e;
                _bashRootPos = Vector3.Lerp(hitRootPos, Vector3.zero, e);
                _bashRootEuler = Vector3.Lerp(hitRootEuler, Vector3.zero, e);
                _bashForearmLPos = Vector3.Lerp(hitArmLPos, Vector3.zero, e);
                _bashForearmLEuler = Vector3.Lerp(hitArmLEuler, Vector3.zero, e);
                _bashHandLEuler = Vector3.Lerp(hitHandLEuler, Vector3.zero, e);
                yield return null;
            }

            _bashWeight = 0f;
            _fistCurl = 0f;
            _bashRootPos = Vector3.zero;
            _bashRootEuler = Vector3.zero;
            _bashForearmLPos = Vector3.zero;
            _bashForearmLEuler = Vector3.zero;
            _bashHandLEuler = Vector3.zero;
            _isBashing = false;
            _bashRoutine = null;
        }

        private void ApplyLensVisual(bool isOn)
        {
            if (flashlightRenderer == null) return;
            var mats = flashlightRenderer.sharedMaterials;
            if (flashlightLensMatIndex < 0 || flashlightLensMatIndex >= mats.Length) return;
            if (_lensMpb == null) _lensMpb = new MaterialPropertyBlock();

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

        private void LateUpdate()
        {
            var glm = GameLoopManager.Instance;
            bool hideForMenu = glm != null && glm.IsInMainMenu;
            if (visualRoot != null && visualRoot.activeSelf == hideForMenu)
                visualRoot.SetActive(!hideForMenu);
            if (viewmodelCamera != null && viewmodelCamera.enabled == hideForMenu)
                viewmodelCamera.enabled = !hideForMenu;

            if (baseCamera != null && viewmodelCamera != null && !hideForMenu)
                viewmodelCamera.fieldOfView = Mathf.Clamp(baseCamera.fieldOfView, 45f, 84f);

            if (visualRoot == null || hideForMenu) return;

            float dt = Time.deltaTime;
            _onBlend = Mathf.MoveTowards(_onBlend, _flashlightOn ? 1f : 0f, dt * 6.5f);
            _abyssBlend = Mathf.MoveTowards(_abyssBlend, _abyssLowered ? 1f : 0f, dt * 2.5f);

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
                        bobRot.x = 6f + Mathf.Sin(_bobTime) * 2.5f;
                        bobRot.z = Mathf.Cos(_bobTime * 0.5f) * 3.0f;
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

            Vector3 posePos = Vector3.Lerp(offPosOffset, Vector3.zero, _onBlend) + Vector3.Lerp(Vector3.zero, abyssPosOffset, _abyssBlend);
            Vector3 poseRot = Vector3.Lerp(offEulerOffset, Vector3.zero, _onBlend) + Vector3.Lerp(Vector3.zero, abyssEulerOffset, _abyssBlend);

            visualRoot.transform.localPosition = baseLocalPos + posePos + bobPos + _swayPos + _bashRootPos;
            visualRoot.transform.localRotation = Quaternion.Euler(baseLocalEuler + poseRot + bobRot + _swayRot + _bashRootEuler);

            // Smooth out FBX's pointy right-hand thumb V-kink so it rests naturally along the flashlight barrel!
            if (fixRightThumbGrip && _thumb1R != null)
            {
                _thumb1R.localPosition = _thumb1RRestPos + thumb1RLocalPosOffset;
                _thumb1R.localRotation = Quaternion.Euler(thumb1RLocalEuler);
                if (_thumb2R != null) _thumb2R.localRotation = Quaternion.Euler(thumb2RLocalEuler);
                if (_thumb3R != null) _thumb3R.localRotation = Quaternion.Euler(thumb3RLocalEuler);
            }

            // Apply procedural clenched fist & left-arm punch override cleanly AFTER Animator evaluation!
            // Forearm.R is intentionally NOT modified so the right hand stays 100% locked onto FPS_Flashlight.
            if (_bashWeight > 0.001f)
            {
                if (_forearmL != null)
                {
                    _forearmL.position += visualRoot.transform.TransformVector(_bashForearmLPos * _bashWeight);
                    _forearmL.localRotation = _forearmL.localRotation * Quaternion.Euler(_bashForearmLEuler * _bashWeight);
                }
                if (_handL != null)
                {
                    _handL.localRotation = _handL.localRotation * Quaternion.Euler(_bashHandLEuler * _bashWeight);
                }
                for (int i = 0; i < _leftFingers.Count; i++)
                {
                    var f = _leftFingers[i];
                    if (f != null) f.localRotation = f.localRotation * Quaternion.Euler(-92f * _fistCurl, 0f, 0f);
                }
                for (int i = 0; i < _leftThumbs.Count; i++)
                {
                    var th = _leftThumbs[i];
                    if (th != null) th.localRotation = th.localRotation * Quaternion.Euler(-38f * _fistCurl, 22f * _fistCurl, 0f);
                }
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Interactive test station for M-02 Wave 1 props & SHD-04 shaders:
    ///   - 3D-34A Relay Prism Receiver (spin & charge up over 2.0s)
    ///   - 3D-34B Ceiling Purge Emitter Turret + Act7_PurgeBeam.shader (fires downward column)
    ///   - 3D-33  Light Designator showcase plinth (animates charge segments & 2.5s overheat glow)
    ///   - Target Dark Entity Mannequin with Act7_WhiteBurnDissolve.shader (vaporizes 0 -> 1 then respawns)
    /// Press [E] on the Relay Prism to trigger the complete M-02 purge cycle!
    /// </summary>
    public class Act6PurgeBeamTestStation : MonoBehaviour, IInteractable
    {
        [Header("Props & Pivots")]
        [SerializeField] private Transform prismGimbalPivot;
        [SerializeField] private Renderer prismCoreRenderer;
        [SerializeField] private Renderer emitterChargeRingRenderer;
        [SerializeField] private Renderer emitterApertureRenderer;
        [SerializeField] private Renderer designatorOverheatRenderer;
        [SerializeField] private List<Renderer> designatorChargeRenderers = new List<Renderer>();

        [Header("Purge Beam & Dissolve Target (SHD-04)")]
        [SerializeField] private Renderer purgeBeamRenderer;
        [SerializeField] private List<Renderer> dissolveTargetRenderers = new List<Renderer>();

        [Header("Sequence Timing")]
        [SerializeField] private float chargeDuration = 2.0f;
        [SerializeField] private float purgeDuration = 2.4f;
        [SerializeField] private float overheatDuration = 2.6f;

        private enum Stage { Idle, Charging, Purging, OverheatCooldown }
        private Stage _stage = Stage.Idle;
        private float _timer;
        private MaterialPropertyBlock _mpb;

        private static readonly int BeamIntensityId  = Shader.PropertyToID("_BeamIntensity");
        private static readonly int DissolveAmountId = Shader.PropertyToID("_DissolveAmount");
        private static readonly int EmissionColorId  = Shader.PropertyToID("_EmissionColor");

        public string CurrentStageName => _stage.ToString();

        public void Configure(
            Transform gimbal,
            Renderer prismCore,
            Renderer emitterChargeRing,
            Renderer emitterAperture,
            Renderer designatorOverheat,
            List<Renderer> designatorCharges,
            Renderer beamRenderer,
            List<Renderer> targetRenderers)
        {
            prismGimbalPivot = gimbal;
            prismCoreRenderer = prismCore;
            emitterChargeRingRenderer = emitterChargeRing;
            emitterApertureRenderer = emitterAperture;
            designatorOverheatRenderer = designatorOverheat;
            designatorChargeRenderers = designatorCharges ?? new List<Renderer>();
            purgeBeamRenderer = beamRenderer;
            dissolveTargetRenderers = targetRenderers ?? new List<Renderer>();
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            ResetVisuals();
        }

        public string GetPromptText()
        {
            switch (_stage)
            {
                case Stage.Charging:         return "Charging Relay Prism (M-02)...";
                case Stage.Purging:          return "PURGE BEAM ACTIVE (SHD-04)";
                case Stage.OverheatCooldown: return "Designator Overheat Cooldown...";
                default:                     return "[E] Test Relay Prism -> Purge Beam (M-02 / SHD-04)";
            }
        }

        public bool CanInteract() => _stage == Stage.Idle;

        public void Interact(GameObject interactor)
        {
            TriggerSequence();
        }

        public void TriggerSequence()
        {
            if (_stage != Stage.Idle) return;
            _stage = Stage.Charging;
            _timer = 0f;
            SetDissolve(0f);
        }

        public void JumpToPurgeSnapshot(float beamIntensity, float dissolveAmount)
        {
            _stage = Stage.Purging;
            _timer = purgeDuration * 0.45f;
            if (purgeBeamRenderer != null)
            {
                purgeBeamRenderer.enabled = true;
                SetBeamIntensity(beamIntensity);
            }
            SetDissolve(dissolveAmount);
            SetEmission(prismCoreRenderer, new Color(0.95f, 0.99f, 1.0f) * 3.2f);
            SetEmission(emitterChargeRingRenderer, new Color(0.95f, 0.99f, 1.0f) * 3.0f);
            SetEmission(designatorOverheatRenderer, new Color(1.0f, 0.78f, 0.36f) * 3.4f);
        }

        private void Update()
        {
            float idleSpin = _stage == Stage.Idle ? 18f : (_stage == Stage.Charging ? 140f : 260f);
            if (prismGimbalPivot != null)
                prismGimbalPivot.Rotate(Vector3.up, idleSpin * Time.deltaTime, Space.World);

            if (_stage == Stage.Idle) return;

            _timer += Time.deltaTime;

            if (_stage == Stage.Charging)
            {
                float t = Mathf.Clamp01(_timer / Mathf.Max(0.1f, chargeDuration));
                SetEmission(prismCoreRenderer, Color.Lerp(new Color(0.75f, 0.90f, 1.0f) * 1.2f, new Color(1.0f, 0.99f, 0.97f) * 3.4f, t));
                SetEmission(emitterChargeRingRenderer, Color.Lerp(new Color(0.55f, 0.75f, 0.90f) * 0.6f, new Color(0.95f, 0.99f, 1.0f) * 3.2f, t));
                SetEmission(designatorOverheatRenderer, Color.Lerp(new Color(0.55f, 0.42f, 0.25f) * 0.4f, new Color(1.0f, 0.72f, 0.32f) * 2.6f, t));

                for (int i = 0; i < designatorChargeRenderers.Count; i++)
                {
                    float segOn = (t * designatorChargeRenderers.Count >= i + 0.35f) ? 2.8f : 0.25f;
                    SetEmission(designatorChargeRenderers[i], new Color(0.88f, 0.97f, 1.0f) * segOn);
                }

                if (_timer >= chargeDuration)
                {
                    _stage = Stage.Purging;
                    _timer = 0f;
                    if (purgeBeamRenderer != null) purgeBeamRenderer.enabled = true;
                    if (GameLoopManager.Instance != null && GameLoopManager.Instance.Player != null)
                        GameLoopManager.Instance.Player.TriggerCameraImpactShake(0.28f, 0.45f);
                }
            }
            else if (_stage == Stage.Purging)
            {
                float t = Mathf.Clamp01(_timer / Mathf.Max(0.1f, purgeDuration));
                float beamEnv = Mathf.Sin(t * Mathf.PI);
                float beamInt = Mathf.Lerp(0.4f, 3.0f, Mathf.Pow(Mathf.Clamp01(beamEnv * 1.35f), 0.6f));
                SetBeamIntensity(beamInt);
                SetDissolve(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.12f) / 0.78f)));
                SetEmission(emitterApertureRenderer, new Color(1.0f, 0.99f, 0.98f) * (2.0f + beamInt * 0.6f));
                SetEmission(designatorOverheatRenderer, new Color(1.0f, 0.76f, 0.34f) * 3.5f);

                if (_timer >= purgeDuration)
                {
                    _stage = Stage.OverheatCooldown;
                    _timer = 0f;
                    if (purgeBeamRenderer != null) purgeBeamRenderer.enabled = false;
                    SetDissolve(1f);
                }
            }
            else if (_stage == Stage.OverheatCooldown)
            {
                float t = Mathf.Clamp01(_timer / Mathf.Max(0.1f, overheatDuration));
                SetEmission(designatorOverheatRenderer, Color.Lerp(new Color(1.0f, 0.76f, 0.34f) * 3.5f, new Color(0.75f, 0.56f, 0.30f) * 0.6f, t));
                SetEmission(prismCoreRenderer, Color.Lerp(new Color(1.0f, 0.99f, 0.97f) * 2.5f, new Color(0.85f, 0.95f, 1.0f) * 1.2f, t));
                if (_timer >= overheatDuration)
                {
                    ResetVisuals();
                }
            }
        }

        private void ResetVisuals()
        {
            _stage = Stage.Idle;
            _timer = 0f;
            if (purgeBeamRenderer != null)
            {
                SetBeamIntensity(0f);
                purgeBeamRenderer.enabled = false;
            }
            SetDissolve(0f);
            SetEmission(prismCoreRenderer, new Color(0.85f, 0.95f, 1.0f) * 1.25f);
            SetEmission(emitterChargeRingRenderer, new Color(0.75f, 0.90f, 1.0f) * 0.9f);
            SetEmission(emitterApertureRenderer, new Color(0.92f, 0.97f, 1.0f) * 1.6f);
            SetEmission(designatorOverheatRenderer, new Color(0.85f, 0.62f, 0.34f) * 0.75f);
            for (int i = 0; i < designatorChargeRenderers.Count; i++)
                SetEmission(designatorChargeRenderers[i], new Color(0.85f, 0.95f, 1.0f) * 1.1f);
        }

        private void SetBeamIntensity(float intensity)
        {
            if (purgeBeamRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            purgeBeamRenderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(BeamIntensityId, intensity);
            purgeBeamRenderer.SetPropertyBlock(_mpb);
        }

        private void SetDissolve(float amount)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            for (int i = 0; i < dissolveTargetRenderers.Count; i++)
            {
                Renderer r = dissolveTargetRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat(DissolveAmountId, amount);
                r.SetPropertyBlock(_mpb);
            }
        }

        private void SetEmission(Renderer r, Color hdrColor)
        {
            if (r == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor(EmissionColorId, hdrColor);
            r.SetPropertyBlock(_mpb);
        }
    }
}

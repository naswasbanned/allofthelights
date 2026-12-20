using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AllOfTheLights
{
    public enum ElevatorButtonRole
    {
        FloorSelect,
        DoorClose,
        DoorOpen,
        Alarm
    }

    public enum ElevatorButtonState
    {
        Idle,
        CurrentFloor,
        TargetReady,
        TargetAnomaly,
        Pressed,
        Disabled
    }

    /// <summary>
    /// Tactile pressable elevator button driven by the uploaded modular OBJ meshes
    /// (Button_Bezel + Button_Cap_Pressable) with physical plunger travel, glowing LED ring,
    /// and World-Space uGUI label. Works seamlessly with player clicks ([LMB]/[E]) AND story auto-presses.
    /// </summary>
    public class ElevatorButton : MonoBehaviour, IInteractable
    {
        [Header("Identity")]
        [SerializeField] private ElevatorButtonRole role = ElevatorButtonRole.FloorSelect;
        [SerializeField] private int floorIndex = -1;
        [SerializeField] private string buttonLabel = "1";

        [Header("References")]
        [SerializeField] private ElevatorController elevator;
        [SerializeField] private Transform buttonCap;
        [SerializeField] private Renderer ledRingRenderer;
        [SerializeField] private Renderer capRenderer;
        [SerializeField] private Text labelText;

        [Header("Physical Feel")]
        [SerializeField] private float pressDepth = 0.0032f; // 3.2mm tactile travel in OBJ local meters
        [SerializeField] private float pressSpeed = 22f;
        [SerializeField] private float releaseDelay = 0.16f;

        private Vector3 _restLocalPos;
        private Vector3 _targetLocalPos;
        private ElevatorButtonState _state = ElevatorButtonState.Idle;
        private bool _latchedDown;
        private float _errorFlashUntil;
        private Coroutine _pressRoutine;
        private MaterialPropertyBlock _mpb;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public ElevatorButtonRole Role => role;
        public int FloorIndex => floorIndex;
        public string ButtonLabel => buttonLabel;
        public ElevatorButtonState State => _state;

        public event Action<ElevatorButton> OnButtonPressed;

        public void Configure(
            ElevatorController elev,
            ElevatorButtonRole buttonRole,
            int targetFloorIndex,
            string label,
            Transform cap,
            Renderer capRend,
            Renderer ringRend,
            Text text)
        {
            elevator = elev;
            role = buttonRole;
            floorIndex = targetFloorIndex;
            buttonLabel = label;
            buttonCap = cap;
            capRenderer = capRend;
            ledRingRenderer = ringRend;
            labelText = text;

            if (buttonCap != null)
            {
                _restLocalPos = buttonCap.localPosition;
                _targetLocalPos = _restLocalPos;
            }
            if (labelText != null)
                labelText.text = buttonLabel;

            _mpb = new MaterialPropertyBlock();
            ApplyVisualState(0f);
        }

        private void Awake()
        {
            if (buttonCap != null)
            {
                _restLocalPos = buttonCap.localPosition;
                _targetLocalPos = _restLocalPos;
            }
            if (labelText != null && !string.IsNullOrEmpty(buttonLabel))
                labelText.text = buttonLabel;

            _mpb = new MaterialPropertyBlock();
            ApplyVisualState(0f);
        }

        private void Update()
        {
            if (buttonCap != null)
            {
                buttonCap.localPosition = Vector3.Lerp(
                    buttonCap.localPosition,
                    _targetLocalPos,
                    Time.deltaTime * pressSpeed);
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.4f);
            if (_state == ElevatorButtonState.TargetReady || _state == ElevatorButtonState.TargetAnomaly || Time.time < _errorFlashUntil)
            {
                ApplyVisualState(pulse);
            }
        }

        public void SetButtonState(ElevatorButtonState newState, bool latchedDown = false)
        {
            _state = newState;
            _latchedDown = latchedDown;
            if (buttonCap != null)
                _targetLocalPos = _latchedDown ? _restLocalPos + new Vector3(0f, 0f, -pressDepth * 0.65f) : _restLocalPos;

            ApplyVisualState(0.75f);
        }

        public void SetLabel(string newLabel)
        {
            buttonLabel = newLabel;
            if (labelText != null)
                labelText.text = buttonLabel;
        }

        public void FlashRejected()
        {
            _errorFlashUntil = Time.time + 0.42f;
            PlayPlungerBounce(heavy: false);
            ApplyVisualState(1f);
        }

        public void AnimatePress(bool holdDown, bool isAutoPress = false)
        {
            _latchedDown = holdDown;
            if (_pressRoutine != null) StopCoroutine(_pressRoutine);
            _pressRoutine = StartCoroutine(PressRoutine(holdDown, isAutoPress));
            ProceduralAudioBank.PlayElevatorButtonClick(transform.position, heavy: isAutoPress);
        }

        private void PlayPlungerBounce(bool heavy)
        {
            if (_pressRoutine != null) StopCoroutine(_pressRoutine);
            _pressRoutine = StartCoroutine(PressRoutine(holdDown: false, isAutoPress: heavy));
            ProceduralAudioBank.PlayElevatorButtonClick(transform.position, heavy: heavy);
        }

        private IEnumerator PressRoutine(bool holdDown, bool isAutoPress)
        {
            float depth = isAutoPress ? pressDepth * 1.25f : pressDepth;
            _targetLocalPos = _restLocalPos + new Vector3(0f, 0f, -depth);
            yield return new WaitForSeconds(isAutoPress ? 0.28f : releaseDelay);
            _targetLocalPos = holdDown ? _restLocalPos + new Vector3(0f, 0f, -pressDepth * 0.65f) : _restLocalPos;
            _pressRoutine = null;
        }

        public string GetPromptText()
        {
            var glm = GameLoopManager.Instance;
            if (elevator != null && elevator.IsTransitioning)
                return "Elevator in motion...";

            switch (role)
            {
                case ElevatorButtonRole.Alarm:
                    return "[LMB / E] Emergency Bell";
                case ElevatorButtonRole.DoorOpen:
                    return "[LMB / E] Hold Doors Open";
                case ElevatorButtonRole.DoorClose:
                    if (elevator != null && !elevator.IsEscapeUnlocked)
                        return $"Turn off all lights first ({glm?.RemainingSwitches ?? 1} left)";
                    return "[LMB / E] Close Doors";
                case ElevatorButtonRole.FloorSelect:
                default:
                    if (elevator != null && !elevator.IsEscapeUnlocked)
                    {
                        int rem = glm != null ? glm.RemainingSwitches : 1;
                        return $"[{buttonLabel}] Locked — turn off all lights ({rem} left)";
                    }

                    if (_state == ElevatorButtonState.TargetReady || _state == ElevatorButtonState.TargetAnomaly)
                        return $"[LMB / E] Press Floor {buttonLabel}";

                    if (_state == ElevatorButtonState.CurrentFloor)
                        return $"[{buttonLabel}] Current Floor";

                    if (_state == ElevatorButtonState.Pressed)
                        return $"[{buttonLabel}] Selected...";

                    return $"[LMB / E] Floor {buttonLabel} (Restricted)";
            }
        }

        public bool CanInteract()
        {
            if (elevator != null && elevator.IsTransitioning)
                return false;
            return true;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract()) return;
            if (elevator != null)
            {
                elevator.HandleButtonClicked(this, interactor);
            }
            else
            {
                AnimatePress(false, false);
                OnButtonPressed?.Invoke(this);
            }
        }

        private void ApplyVisualState(float pulse)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            bool rejected = Time.time < _errorFlashUntil;
            Color capEmit = Color.black;
            Color ringEmit = Color.black;
            Color ringBase = ArtPalette.ElevatorDarkRecess;
            Color txtCol = ArtPalette.ElevatorButtonIdle;

            if (rejected)
            {
                ringBase = ArtPalette.SignalDanger;
                ringEmit = ArtPalette.SignalDanger * 2.4f;
                capEmit = ArtPalette.SignalDanger * 0.45f;
                txtCol = ArtPalette.UiTextPrimary;
            }
            else
            {
                switch (_state)
                {
                    case ElevatorButtonState.CurrentFloor:
                        ringBase = ArtPalette.LightElevatorCabin * 0.72f;
                        ringEmit = ArtPalette.LightElevatorCabin * 0.55f;
                        txtCol = ArtPalette.LightElevatorCabin;
                        break;

                    case ElevatorButtonState.TargetReady:
                        float g = Mathf.Lerp(1.1f, 2.75f, pulse);
                        ringBase = ArtPalette.ElevatorButtonAmber;
                        ringEmit = ArtPalette.ElevatorButtonAmber * g;
                        capEmit = ArtPalette.ElevatorButtonAmber * Mathf.Lerp(0.10f, 0.35f, pulse);
                        txtCol = Color.Lerp(ArtPalette.LightElevatorCabin, Color.white, pulse * 0.65f);
                        break;

                    case ElevatorButtonState.TargetAnomaly:
                        float a = Mathf.Lerp(0.8f, 3.2f, pulse);
                        ringBase = ArtPalette.ElevatorButtonAlert;
                        ringEmit = ArtPalette.ElevatorButtonAlert * a;
                        capEmit = ArtPalette.ElevatorButtonAlert * Mathf.Lerp(0.18f, 0.52f, pulse);
                        txtCol = Color.Lerp(ArtPalette.ElevatorButtonAlert, Color.white, pulse * 0.45f);
                        break;

                    case ElevatorButtonState.Pressed:
                        ringBase = ArtPalette.SignalSafeExit;
                        ringEmit = ArtPalette.SignalSafeExit * 2.6f;
                        capEmit = ArtPalette.SignalSafeExit * 0.32f;
                        txtCol = Color.white;
                        break;

                    case ElevatorButtonState.Disabled:
                        txtCol = new Color(0.45f, 0.42f, 0.38f, 0.55f);
                        break;

                    case ElevatorButtonState.Idle:
                    default:
                        ringBase = ArtPalette.ElevatorDarkRecess;
                        ringEmit = Color.black;
                        txtCol = ArtPalette.ElevatorButtonIdle;
                        break;
                }
            }

            if (capRenderer != null)
            {
                capRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorId, capEmit);
                capRenderer.SetPropertyBlock(_mpb);
            }

            if (ledRingRenderer != null)
            {
                ledRingRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, ringBase);
                _mpb.SetColor(EmissionColorId, ringEmit);
                ledRingRenderer.SetPropertyBlock(_mpb);
            }

            if (labelText != null)
                labelText.color = txtCol;
        }
    }
}

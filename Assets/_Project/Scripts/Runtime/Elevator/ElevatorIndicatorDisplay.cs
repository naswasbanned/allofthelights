using UnityEngine;
using UnityEngine.UI;

namespace AllOfTheLights
{
    /// <summary>
    /// Diegetic digital floor display mounted inside & outside the elevator cabin (L -> ▲ 1 -> ▲ 2).
    /// Supports future Act 2 secret floor number distortion/swaps cleanly.
    /// </summary>
    public class ElevatorIndicatorDisplay : MonoBehaviour
    {
        [SerializeField] private Text labelText;
        [SerializeField] private Image bgPanel;

        private string _currentCode = "L";
        private bool _isMoving;
        private bool _goingUp = true;
        private float _blinkTimer;

        public void Configure(Text text, Image bg)
        {
            labelText = text;
            bgPanel = bg;
            ApplyText(_currentCode, ArtPalette.LightElevatorCabin);
        }

        public void SetFloorCode(string code, Color? accentColor = null)
        {
            _isMoving = false;
            _currentCode = code;
            ApplyText(code, accentColor ?? ArtPalette.LightElevatorCabin);
        }

        public void SetMoving(bool moving, bool goingUp = true, string targetCode = "")
        {
            _isMoving = moving;
            _goingUp = goingUp;
            _blinkTimer = 0f;
            if (!moving && !string.IsNullOrEmpty(targetCode))
            {
                _currentCode = targetCode;
                ApplyText(targetCode, ArtPalette.SignalSafeExit);
            }
        }

        private void Update()
        {
            if (!_isMoving || labelText == null) return;
            _blinkTimer += Time.deltaTime * 4.5f;
            bool showArrow = Mathf.FloorToInt(_blinkTimer) % 2 == 0;
            string arrow = _goingUp ? "▲" : "▼";
            ApplyText(showArrow ? $"{arrow} {_currentCode}" : _currentCode, ArtPalette.SignalSafeExit);
        }

        private void ApplyText(string text, Color col)
        {
            if (labelText != null)
            {
                labelText.text = text;
                labelText.color = col;
            }
            if (bgPanel != null)
            {
                bgPanel.color = new Color(ArtPalette.AmbientDarkGround.r, ArtPalette.AmbientDarkGround.g, ArtPalette.AmbientDarkGround.b, 0.94f);
            }
        }
    }
}

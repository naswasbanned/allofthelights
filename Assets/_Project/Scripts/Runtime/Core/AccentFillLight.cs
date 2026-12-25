using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Marks a short-range decorative or bounce-fill light approved under AGENTS.md Patch #1 v2.
    /// Automatically scales with the player's Graphics Quality Tier (disabled on Low matte mode,
    /// active on Recommended real-time mode, and optionally replaced by Baked GI lightmaps on Best).
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class AccentFillLight : MonoBehaviour
    {
        public GraphicsQualityTier minTier = GraphicsQualityTier.Recommended;
        [Tooltip("If true, this bounce fill light smoothly turns off when the floor's last switch triggers darkness/escape.")]
        public bool turnOffOnFloorDark = false;

        private Light _light;
        private float _baseIntensity;
        private bool _darkened;

        private void Awake()
        {
            _light = GetComponent<Light>();
            if (_light != null) _baseIntensity = _light.intensity;
        }

        private void OnEnable()
        {
            _darkened = false;
            GameSettingsManager.OnGraphicsTierChanged += ApplyTier;
            var gm = GameSettingsManager.Instance;
            ApplyTier(gm != null ? gm.QualityTier : GraphicsQualityTier.Recommended);
        }

        private void OnDisable()
        {
            GameSettingsManager.OnGraphicsTierChanged -= ApplyTier;
        }

        public void SetFloorDark(bool isDark)
        {
            _darkened = isDark;
            var gm = GameSettingsManager.Instance;
            ApplyTier(gm != null ? gm.QualityTier : GraphicsQualityTier.Recommended);
        }

        public void ApplyTier(GraphicsQualityTier tier)
        {
            if (_light == null) _light = GetComponent<Light>();
            if (_light == null) return;

            bool shouldEnable = tier >= minTier && !(turnOffOnFloorDark && _darkened);
            _light.enabled = shouldEnable;
            if (shouldEnable && _baseIntensity > 0f)
                _light.intensity = _baseIntensity;
        }
    }
}

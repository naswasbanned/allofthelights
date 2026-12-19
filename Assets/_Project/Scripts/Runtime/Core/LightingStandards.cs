using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AllOfTheLights
{
    /// <summary>
    /// IMPORTANT PATCH — Single source of truth for zero-light-leak URP Forward+ lighting.
    /// Every real-time light in All of the Lights MUST cast shadows (never LightShadows.None)
    /// and prefer single-face directional Spot lights over 6-face Point cubemaps so walls,
    /// ceilings, floors, and closed doors stay 100% opaque at high FPS.
    /// </summary>
    public static class LightingStandards
    {
        public const int RequiredShadowAtlasResolution = 4096;
        public const float MaxPipelineNormalBias = 0.20f;

        // Per-light thin-wall (0.25m) & thin-door (0.08m) shadow biases applied with usePipelineSettings = false
        public const float TightShadowBias = 0.005f;
        public const float TightShadowNormalBias = 0.015f;
        public const float IndicatorShadowBias = 0.005f;
        public const float IndicatorShadowNormalBias = 0.015f;
        public const float FlashlightShadowBias = 0.005f;
        public const float FlashlightShadowNormalBias = 0.015f;
        public const float DefaultShadowNearPlane = 0.12f;

        // Wide recessed downward Spot angles replicate corporate fluorescent wash with 1 shadow face instead of 6!
        public const float CeilingSpotAngle = 160f;
        public const float CeilingInnerSpotAngle = 96f;
        public const float LobbySpotAngle = 164f;
        public const float LobbyInnerSpotAngle = 104f;
        public const float CabinSpotAngle = 156f;
        public const float CabinInnerSpotAngle = 92f;
        public const float ExitSignSpotAngle = 156f;
        public const float ExitSignInnerSpotAngle = 82f;
        public const float VentWarningSpotAngle = 136f;
        public const float VentWarningInnerSpotAngle = 70f;
        public const float SwitchIndicatorSpotAngle = 120f;
        public const float SwitchIndicatorInnerSpotAngle = 55f;

        public static void ApplyZeroLeakSpot(
            Light light,
            Color color,
            float intensity,
            float range,
            float spotAngle,
            float innerSpotAngle,
            LightShadows shadows = LightShadows.Soft,
            int resolutionTier = -99,
            float shadowBias = TightShadowBias,
            float shadowNormalBias = TightShadowNormalBias,
            float shadowNearPlane = DefaultShadowNearPlane)
        {
            if (light == null) return;

            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = Mathf.Clamp(spotAngle, 1f, 179f);
            light.innerSpotAngle = Mathf.Clamp(innerSpotAngle, 0f, light.spotAngle);
            light.shadows = shadows == LightShadows.None ? LightShadows.Hard : shadows;
            light.shadowBias = shadowBias;
            light.shadowNormalBias = shadowNormalBias;
            light.shadowNearPlane = Mathf.Max(0.1f, shadowNearPlane);
            light.shadowStrength = 1f;

            var urpData = light.GetComponent<UniversalAdditionalLightData>();
            if (urpData == null)
                urpData = light.gameObject.AddComponent<UniversalAdditionalLightData>();

            urpData.usePipelineSettings = false;
            int tier = resolutionTier == -99
                ? UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium
                : resolutionTier;
#if UNITY_EDITOR
            var so = new UnityEditor.SerializedObject(urpData);
            var tierProp = so.FindProperty("m_AdditionalLightsShadowResolutionTier");
            if (tierProp != null && tierProp.intValue != tier)
            {
                tierProp.intValue = tier;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
#endif
        }
    }
}

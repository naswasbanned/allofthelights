Shader "AllOfTheLights/PoolroomsWater"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise-Green", Color) = (0.11, 0.58, 0.52, 1.0)
        _DeepColor ("Deep Emerald Teal", Color) = (0.043, 0.322, 0.298, 1.0)
        _DepthFade ("Color Absorption Depth (m)", Float) = 0.58
        _BodyOpacity ("Water Tint Opacity", Range(0.05, 0.95)) = 0.42
        _WaterAlpha ("Surface Alpha", Range(0.15, 1.0)) = 0.88
        _EdgeSoftness ("Rim Edge Blend (m)", Float) = 0.05
        _RefractionStrength ("Subtle Floor Refraction", Range(0.0, 0.04)) = 0.010
        _CausticsTex ("Caustics Texture (Calinou CC0)", 2D) = "black" {}
        _CausticsColor ("Caustics Warm-Teal Tint", Color) = (0.83, 0.97, 0.92, 1.0)
        _CausticsScale ("Caustics Tiling", Float) = 0.34
        _CausticsIntensity ("Surface Caustics Intensity (keep near 0)", Range(0.0, 0.8)) = 0.00
        _RippleScale ("Calm Micro-Ripple Scale", Float) = 3.4
        _RippleSpeed ("Calm Ripple Speed", Float) = 0.06
        _RippleStrength ("Calm Ripple Strength", Range(0.001, 0.05)) = 0.004
        _WaterNormalMap ("Water Normal Map (optional)", 2D) = "bump" {}
        _UseWaterNormalMap ("Use Water Normal Map", Float) = 0
        _WaterNormalScale ("Water Normal Scale", Float) = 0.34
        _WaterNormalStrength ("Water Normal Strength", Range(0.0, 2.5)) = 1.15
        _PlanarDistort ("Planar Reflection Ripple Distortion", Range(0.0, 0.04)) = 0.006
        _FresnelPower ("Fresnel Power", Range(1.5, 6.0)) = 2.7
        _ReflectStrength ("Real Reflection Strength", Range(0.0, 0.95)) = 0.72
        _SpecularColor ("Warm Specular Tint", Color) = (1.0, 0.97, 0.88, 1.0)
        _Shininess ("Specular Shininess", Range(32.0, 256.0)) = 128.0
        _SpecularStrength ("Specular Strength", Range(0.0, 1.2)) = 0.42
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "PoolroomsWaterForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_CausticsTex);
            SAMPLER(sampler_CausticsTex);
            TEXTURE2D(_WaterNormalMap);
            SAMPLER(sampler_WaterNormalMap);
            TEXTURE2D(_PoolPlanarReflectionTex);
            SAMPLER(sampler_PoolPlanarReflectionTex);
            float _PoolPlanarEnabled;

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float _DepthFade;
                float _BodyOpacity;
                float _WaterAlpha;
                float _EdgeSoftness;
                float _RefractionStrength;
                half4 _CausticsColor;
                float _CausticsScale;
                float _CausticsIntensity;
                float _RippleScale;
                float _RippleSpeed;
                float _RippleStrength;
                float _UseWaterNormalMap;
                float _WaterNormalScale;
                float _WaterNormalStrength;
                float _PlanarDistort;
                float _FresnelPower;
                float _ReflectStrength;
                half4 _SpecularColor;
                float _Shininess;
                float _SpecularStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos  : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Calm glassy dual-layer micro-ripples (quiet indoor pool, NO ocean waves!)
            float calmRippleHeight(float2 xz, float t)
            {
                float2 p1 = xz * _RippleScale + float2(t * 0.36, t * 0.24);
                float2 p2 = xz * (_RippleScale * 1.52) + float2(-t * 0.28, t * 0.35);
                return vnoise(p1 * 1.6) * 0.55 + vnoise(p2 * 2.0) * 0.45;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionWS = posInputs.positionWS;
                OUT.positionCS = posInputs.positionCS;
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _RippleSpeed;
                float2 xz = IN.positionWS.xz;

                // Calm micro-normal via finite differences OR dual-scale author water normal map!
                float3 n;
                if (_UseWaterNormalMap > 0.5)
                {
                    float2 nuv1 = xz * _WaterNormalScale + float2(t * 0.24, t * 0.16);
                    float2 nuv2 = xz * (_WaterNormalScale * 1.62) + float2(-t * 0.19, t * 0.22);
                    float3 n1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_WaterNormalMap, sampler_WaterNormalMap, nuv1), _WaterNormalStrength);
                    float3 n2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_WaterNormalMap, sampler_WaterNormalMap, nuv2), _WaterNormalStrength * 0.72);
                    // Convert tangent normal (Z up) to world Y-up water normal
                    n = normalize(float3(n1.x + n2.x, max(0.25, n1.z * n2.z), n1.y + n2.y));
                }
                else
                {
                    float eps = 0.05;
                    float hC = calmRippleHeight(xz, t);
                    float hX = calmRippleHeight(xz + float2(eps, 0.0), t);
                    float hZ = calmRippleHeight(xz + float2(0.0, eps), t);
                    n = normalize(float3((hC - hX) * _RippleStrength / eps, 1.0, (hC - hZ) * _RippleStrength / eps));
                }

                // True linear water depth via _CameraDepthTexture
                float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 0.0001);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeZ = LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterEyeZ = LinearEyeDepth(IN.positionCS.z, _ZBufferParams);
                float waterDepth = max(0.0, sceneEyeZ - waterEyeZ);

                // Subtle refracted underwater scene sample (mosaic floor tiles stay crisp & visible!)
                float2 refractOffset = n.xz * _RefractionStrength * saturate(waterDepth * 3.0);
                float2 refrUV = clamp(screenUV + refractOffset, 0.002, 0.998);
                float rawRefrDepth = SampleSceneDepth(refrUV);
                if (LinearEyeDepth(rawRefrDepth, _ZBufferParams) < waterEyeZ) refrUV = screenUV;
                half3 sceneCol = SampleSceneColor(refrUV);

                // Beer-Lambert teal-green depth absorption (ZERO blue!)
                float depthT = saturate(1.0 - exp(-waterDepth / max(_DepthFade, 0.08)));
                half3 absorptionTint = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);

                // Blend refracted submerged mosaic floor with clean emerald-teal absorption
                half3 waterBody = lerp(sceneCol * lerp(half3(1, 1, 1), _ShallowColor.rgb * 1.25, 0.38), absorptionTint, lerp(_BodyOpacity * 0.65, min(0.92, _BodyOpacity * 1.35), depthT));

                // Surface caustics kept near ZERO (Tahap D: real caustics live on the submerged pool floor & inner walls!)
                if (_CausticsIntensity > 0.002)
                {
                    float2 cUV1 = xz * _CausticsScale + float2(t * 0.25, -t * 0.19);
                    float2 cUV2 = xz * (_CausticsScale * 1.31) + float2(-t * 0.21, t * 0.28);
                    half c1 = SAMPLE_TEXTURE2D(_CausticsTex, sampler_CausticsTex, cUV1).r;
                    half c2 = SAMPLE_TEXTURE2D(_CausticsTex, sampler_CausticsTex, cUV2).r;
                    half caust = saturate(pow(saturate(max(c1, c2) * 0.90), 2.4)) * _CausticsIntensity * saturate(waterDepth * 2.5);
                    waterBody += _CausticsColor.rgb * caust;
                }

                // Sharper Fresnel: crystal clear refracted bottom looking steeply down, crisp mirror reflection at grazing angles!
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float ndotv = saturate(dot(n, viewDir));
                float fresnel = saturate(0.05 + 0.95 * pow(1.0 - ndotv, _FresnelPower));

                // REAL Planar Reflection of curved cream columns, walls, vaults & ladders!
                // (worldToCameraMatrix * refl already flips clip X when GL.invertCulling=true -> use screenUV.x directly!)
                half3 reflCol;
                if (_PoolPlanarEnabled > 0.5)
                {
                    float2 reflUV = float2(screenUV.x, screenUV.y) + n.xz * _PlanarDistort;
                    reflUV = clamp(reflUV, 0.004, 0.996);
                    reflCol = SAMPLE_TEXTURE2D(_PoolPlanarReflectionTex, sampler_PoolPlanarReflectionTex, reflUV).rgb;
                    // Balanced emerald-teal reflection tint matching Ref #1 serene glossy water
                    reflCol *= half3(0.62, 0.90, 0.85);
                }
                else
                {
                    float3 reflDir = reflect(-viewDir, n);
                    reflCol = GlossyEnvironmentReflection(reflDir, IN.positionWS, 0.08, 1.0);
                    reflCol = lerp(reflCol, half3(0.76, 0.74, 0.66), 0.22);
                }

                half3 col = lerp(waterBody, reflCol, saturate(fresnel * _ReflectStrength));

                // Gentle warm Directional sun specular sheen + additional light sheen
                half3 specSum = 0;
                {
                    float4 sc = TransformWorldToShadowCoord(IN.positionWS);
                    Light ml = GetMainLight(sc);
                    float3 mh = normalize(ml.direction + viewDir);
                    float ms = pow(saturate(dot(n, mh)), _Shininess * 0.85);
                    specSum += ml.color * (ml.distanceAttenuation * ml.shadowAttenuation * ms * 0.45);
                }
                uint lc = GetAdditionalLightsCount();
                for (uint i = 0u; i < lc; i++)
                {
                    Light al = GetAdditionalLight(i, IN.positionWS);
                    float3 h = normalize(al.direction + viewDir);
                    float s = pow(saturate(dot(n, h)), _Shininess);
                    specSum += al.color * (al.distanceAttenuation * s * 0.16);
                }
                col += _SpecularColor.rgb * specSum * _SpecularStrength;

                col = MixFog(col, IN.fogFactor);

                half rimAlpha = smoothstep(0.0, max(_EdgeSoftness, 0.01), waterDepth);
                half alpha = saturate(lerp(_WaterAlpha * 0.82, _WaterAlpha, depthT) * rimAlpha + 0.18 * (1.0 - rimAlpha));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

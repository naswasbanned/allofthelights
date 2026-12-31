Shader "AllOfTheLights/Act7_WhiteBurnDissolve"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (0.04, 0.045, 0.055, 1)
        _Smoothness("Smoothness", Range(0, 1)) = 0.22
        _DissolveAmount("Dissolve Amount", Range(0, 1)) = 0.0
        _NoiseScale("Noise Scale", Float) = 6.5
        _EdgeWidth("White-Burn Edge Width", Range(0.01, 0.35)) = 0.14
        _BurnCoreColor("Burn Core Color", Color) = (1.0, 0.99, 0.96, 1)
        _BurnEdgeColor("Burn Edge Color", Color) = (0.72, 0.92, 1.0, 1)
        _BurnEmission("Burn Emission Strength", Range(0, 4)) = 2.8
    }

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Smoothness;
                half _DissolveAmount;
                float _NoiseScale;
                half _EdgeWidth;
                half4 _BurnCoreColor;
                half4 _BurnEdgeColor;
                half _BurnEmission;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
            };

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float ValueNoise3D(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = Hash31(i + float3(0,0,0));
                float n100 = Hash31(i + float3(1,0,0));
                float n010 = Hash31(i + float3(0,1,0));
                float n110 = Hash31(i + float3(1,1,0));
                float n001 = Hash31(i + float3(0,0,1));
                float n101 = Hash31(i + float3(1,0,1));
                float n011 = Hash31(i + float3(0,1,1));
                float n111 = Hash31(i + float3(1,1,1));
                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);
                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);
                return lerp(nxy0, nxy1, f.z);
            }

            float Fbm3D(float3 p)
            {
                float v = 0.0;
                v += 0.60 * ValueNoise3D(p);
                v += 0.28 * ValueNoise3D(p * 2.07 + 13.7);
                v += 0.12 * ValueNoise3D(p * 4.13 + 27.3);
                return saturate(v);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.positionOS = IN.positionOS.xyz;
                OUT.normalWS   = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv         = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float d = saturate(_DissolveAmount);
                // Top-down purge bias combined with organic 3D noise
                float n = Fbm3D(IN.positionWS * _NoiseScale);
                float topBias = saturate((IN.positionOS.y + 0.2) * 0.22);
                float field = saturate(n * 0.78 + (1.0 - topBias) * 0.22);

                float cut = field - d * 1.08;
                clip(cut);

                // Blinding white-hot disintegration edge band
                half edgeMask = (1.0 - smoothstep(0.0, max(0.01, _EdgeWidth), cut)) * step(0.002, d);
                half innerFlash = saturate(d * 0.85);

                half3 baseCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;
                float3 nWS = normalize(IN.normalWS);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                half ndl = saturate(dot(nWS, mainLight.direction));
                half3 lit = baseCol * (SampleSH(nWS) + mainLight.color * (ndl * mainLight.shadowAttenuation));

                // Bleaches progressively brighter right before disintegrating into pure white ash
                lit = lerp(lit, _BurnCoreColor.rgb * 1.4, innerFlash * 0.75);
                half3 burnCol = lerp(_BurnEdgeColor.rgb, _BurnCoreColor.rgb, edgeMask);
                half3 finalCol = lit + burnCol * (edgeMask * clamp(_BurnEmission, 0.0, 4.0));
                finalCol = clamp(finalCol, half3(0,0,0), half3(3.4, 3.4, 3.4));

                finalCol = MixFog(finalCol, IN.fogFactor);
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Smoothness;
                half _DissolveAmount;
                float _NoiseScale;
                half _EdgeWidth;
                half4 _BurnCoreColor;
                half4 _BurnEdgeColor;
                half _BurnEmission;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; float3 posWS : TEXCOORD0; float3 posOS : TEXCOORD1; };

            float Hash31S(float3 p) { p = frac(p * 0.1031); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }
            float ValueNoise3DS(float3 x)
            {
                float3 i = floor(x); float3 f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(Hash31S(i), Hash31S(i+float3(1,0,0)), f.x), lerp(Hash31S(i+float3(0,1,0)), Hash31S(i+float3(1,1,0)), f.x), f.y),
                    lerp(lerp(Hash31S(i+float3(0,0,1)), Hash31S(i+float3(1,0,1)), f.x), lerp(Hash31S(i+float3(0,1,1)), Hash31S(i+float3(1,1,1)), f.x), f.y),
                    f.z);
            }

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 nrmWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.posWS = posWS;
                OUT.posOS = IN.positionOS.xyz;
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, nrmWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    OUT.positionCS.z = min(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    OUT.positionCS.z = max(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                float d = saturate(_DissolveAmount);
                float n = ValueNoise3DS(IN.posWS * _NoiseScale);
                float topBias = saturate((IN.posOS.y + 0.2) * 0.22);
                clip(saturate(n * 0.78 + (1.0 - topBias) * 0.22) - d * 1.08);
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}

Shader "AllOfTheLights/Act7_ThermalWhitening"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (0.34, 0.36, 0.39, 1)
        _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Scale", Range(0, 2)) = 0.65
        _Metallic("Metallic", Range(0, 1)) = 0.05
        _Smoothness("Smoothness", Range(0, 1)) = 0.25

        [Header(Thermal Whitening M01)]
        _WhiteningProgress("Whitening Progress", Range(0, 1)) = 0.0
        _WhiteTargetColor("Sterile White Target", Color) = (0.965, 0.975, 0.990, 1)
        _EdgeGlowColor("Thermal Wave Frontier Color", Color) = (0.85, 0.96, 1.0, 1)
        _EdgeGlowIntensity("Wave Frontier Intensity", Range(0, 3)) = 1.35
        _WaveOrigin("Wave Origin (World)", Vector) = (0, 1.2, 0, 0)
        _WaveMaxRadius("Wave Max Radius (m)", Float) = 16.0
        _WaveBandWidth("Wave Band Width (m)", Range(0.2, 6.0)) = 2.2
        _ShadowlessStrength("Shadowless Sterile Strength", Range(0, 1)) = 0.92
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _BumpScale;
                half _Metallic;
                half _Smoothness;
                half _WhiteningProgress;
                half4 _WhiteTargetColor;
                half4 _EdgeGlowColor;
                half _EdgeGlowIntensity;
                float4 _WaveOrigin;
                float _WaveMaxRadius;
                float _WaveBandWidth;
                half _ShadowlessStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 tangentWS  : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs nrmInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS   = nrmInputs.normalWS;
                OUT.tangentWS  = float4(nrmInputs.tangentWS, IN.tangentOS.w);
                OUT.uv         = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                // Compute smooth radial + global thermal bleach mask (0 = original dark PBR, 1 = shadowless pure white)
                float progress = saturate(_WhiteningProgress);
                float dist = distance(IN.positionWS, _WaveOrigin.xyz);
                float frontRadius = progress * (_WaveMaxRadius + _WaveBandWidth * 1.5);
                float waveMask = saturate((frontRadius - dist) / max(0.25, _WaveBandWidth));
                // Ensure progress == 0 is strictly 0 and progress == 1 reaches 100% everywhere
                float mask = saturate(lerp(waveMask, progress, smoothstep(0.88, 1.0, progress)) * step(0.001, progress));

                // Luminous frontier scan band right at the leading edge of the bleaching wave
                float band = 4.0 * mask * (1.0 - mask) * step(0.005, progress) * (1.0 - smoothstep(0.95, 1.0, progress));

                // Sample PBR textures
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 albedo = texCol.rgb * _BaseColor.rgb;
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale * (1.0 - mask * 0.78));

                float3 nWS = normalize(IN.normalWS);
                float3 tWS = normalize(IN.tangentWS.xyz);
                float3 bWS = normalize(cross(nWS, tWS) * IN.tangentWS.w);
                float3 finalNormalWS = normalize(tWS * nTS.x + bWS * nTS.y + nWS * nTS.z);

                // Desaturate and bleach albedo smoothly toward clinical pure white
                half luma = dot(albedo, half3(0.299, 0.587, 0.114));
                half3 desat = lerp(albedo, luma.xxx, saturate(mask * 1.4));
                half3 finalAlbedo = lerp(desat, _WhiteTargetColor.rgb, mask);

                // Standard URP Main Light + Shadow
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half ndl = saturate(dot(finalNormalWS, mainLight.direction));
                half shadowAtten = lerp(mainLight.shadowAttenuation, 1.0, mask * _ShadowlessStrength);

                float3 viewDirWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float3 halfVec = normalize(mainLight.direction + viewDirWS);
                half specPow = lerp(16.0, 96.0, saturate(_Smoothness));
                half spec = pow(saturate(dot(finalNormalWS, halfVec)), specPow) * lerp(0.18, 0.35, _Smoothness) * (1.0 - mask * 0.55);

                half3 ambient = SampleSH(finalNormalWS);
                half3 litColor = finalAlbedo * (ambient + mainLight.color * (ndl * shadowAtten)) + mainLight.color * spec * shadowAtten;

                #ifdef _ADDITIONAL_LIGHTS
                uint count = GetAdditionalLightsCount();
                for (uint i = 0u; i < count; ++i)
                {
                    Light addLight = GetAdditionalLight(i, IN.positionWS, half4(1,1,1,1));
                    half addNdl = saturate(dot(finalNormalWS, addLight.direction));
                    half addAtten = addLight.distanceAttenuation * lerp(addLight.shadowAttenuation, 1.0, mask * _ShadowlessStrength);
                    litColor += finalAlbedo * addLight.color * (addNdl * addAtten);
                }
                #endif

                // Sterile shadowless white lift at full whitening (clamped safely to prevent NaN bloom flashes!)
                half3 sterileWhite = _WhiteTargetColor.rgb * (0.94 + 0.06 * saturate(finalNormalWS.y * 0.5 + 0.5));
                half3 finalCol = lerp(litColor, sterileWhite, mask * _ShadowlessStrength);
                finalCol += _EdgeGlowColor.rgb * (band * clamp(_EdgeGlowIntensity, 0.0, 3.0));
                finalCol = clamp(finalCol, half3(0,0,0), half3(2.8, 2.8, 2.8));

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

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 nrmWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, nrmWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    OUT.positionCS.z = min(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    OUT.positionCS.z = max(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return OUT;
            }
            half4 ShadowFrag(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings   { float4 positionCS : SV_POSITION; };
            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }
            half4 DepthFrag(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}

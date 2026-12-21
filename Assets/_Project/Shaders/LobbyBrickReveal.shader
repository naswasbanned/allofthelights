Shader "AllOfTheLights/LobbyBrickReveal"
{
    Properties
    {
        _BaseMap ("Brick Albedo", 2D) = "white" {}
        _Color ("Brick Tint", Color) = (0.87, 0.78, 0.75, 1)
        [NoScaleOffset] _BumpMap ("Brick Normal", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0, 2)) = 0.72
        _Smoothness ("Smoothness", Range(0, 1)) = 0.08
        _TileScale ("World Tiling", Float) = 0.62
        _SeamTint ("Growing Edge Tint", Color) = (0.16, 0.05, 0.04, 1)
        _UseEastOrigin ("Use Dedicated East Touch (1=East, 0=Footprints)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _BumpScale;
                float _Smoothness;
                float _TileScale;
                float4 _SeamTint;
                float _UseEastOrigin;
            CBUFFER_END

            int _LobbyTouchCount;
            float4 _LobbyTouchPoints[32];
            float4 _EastBrickOrigin;
            float _EastBrickRadius;
            float _LobbyMorphBackfill;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
            };

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float BrickStepNoise(float3 p)
            {
                // Quantize Y by brick course height (~0.18m) & X/Z by brick width (~0.36m)
                // so individual masonry rows creep organically into place instead of a flat wipe!
                float row = floor(p.y / 0.18);
                float colOffset = frac(row * 0.5) * 0.18;
                float col = floor((p.x + p.z + colOffset) / 0.36);
                return Hash31(float3(col, row, 1.7));
            }

            float ComputeBrickMask(float3 posWS)
            {
                float brickNoise = BrickStepNoise(posWS) * 1.45;
                if (_UseEastOrigin > 0.5)
                {
                    if (_EastBrickRadius <= 0.01) return 0.0;
                    float d = length(posWS.yz - _EastBrickOrigin.yz) + posWS.y * 0.25 + brickNoise - 0.65;
                    return 1.0 - smoothstep(_EastBrickRadius - 0.85, _EastBrickRadius + 0.15, d);
                }

                float wave = 0.0;
                float vertLag = max(0.0, posWS.y - 0.5) * 0.45;
                for (int ti = 0; ti < _LobbyTouchCount; ti++)
                {
                    float4 tp = _LobbyTouchPoints[ti];
                    float d = length(posWS.xz - tp.xy) + vertLag + brickNoise - 0.65;
                    float w = 1.0 - smoothstep(tp.z - 0.85, tp.z + 0.15, d);
                    wave = max(wave, w);
                }
                return saturate(max(wave, _LobbyMorphBackfill));
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vpi = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = vpi.positionCS;
                OUT.posWS = vpi.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogCoord = ComputeFogFactor(vpi.positionCS.z);
                OUT.shadowCoord = GetShadowCoord(vpi);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float mask = ComputeBrickMask(IN.posWS);
                clip(mask - 0.48);

                float3 nWS = normalize(IN.normalWS);
                float3 an = abs(nWS);
                float2 uv = (an.x >= an.z) ? IN.posWS.zy * _TileScale : IN.posWS.xy * _TileScale;

                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _Color.rgb;
                float3 tsN = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);

                // Dark mortar/wet edge on freshly grown bricks
                float growEdge = 1.0 - smoothstep(0.48, 0.86, mask);
                albedo = lerp(albedo, _SeamTint.rgb, growEdge * 0.72);

                float3 finalN = (an.x >= an.z)
                    ? normalize(nWS + float3(0.0, tsN.y, tsN.x))
                    : normalize(nWS + float3(tsN.x, tsN.y, 0.0));

                InputData inputData = (InputData)0;
                inputData.positionWS = IN.posWS;
                inputData.normalWS = finalN;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.posWS);
                inputData.shadowCoord = IN.shadowCoord;
                inputData.fogCoord = InitializeInputDataFog(float4(IN.posWS, 1.0), IN.fogCoord);
                inputData.bakedGI = SampleSH(finalN);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionHCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = 0.0;
                surfaceData.smoothness = _Smoothness + growEdge * 0.22;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.occlusion = 1.0;
                surfaceData.alpha = 1.0;

                half4 col = UniversalFragmentPBR(inputData, surfaceData);
                col.rgb = MixFog(col.rgb, inputData.fogCoord);
                return col;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _BumpScale;
                float _Smoothness;
                float _TileScale;
                float4 _SeamTint;
                float _UseEastOrigin;
            CBUFFER_END

            int _LobbyTouchCount;
            float4 _LobbyTouchPoints[32];
            float4 _EastBrickOrigin;
            float _EastBrickRadius;
            float _LobbyMorphBackfill;
            float3 _LightDirection;

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float BrickStepNoise(float3 p)
            {
                float row = floor(p.y / 0.18);
                float colOffset = frac(row * 0.5) * 0.18;
                float col = floor((p.x + p.z + colOffset) / 0.36);
                return Hash31(float3(col, row, 1.7));
            }

            float ComputeBrickMask(float3 posWS)
            {
                float brickNoise = BrickStepNoise(posWS) * 1.45;
                if (_UseEastOrigin > 0.5)
                {
                    if (_EastBrickRadius <= 0.01) return 0.0;
                    float d = length(posWS.yz - _EastBrickOrigin.yz) + posWS.y * 0.25 + brickNoise - 0.65;
                    return 1.0 - smoothstep(_EastBrickRadius - 0.85, _EastBrickRadius + 0.15, d);
                }

                float wave = 0.0;
                float vertLag = max(0.0, posWS.y - 0.5) * 0.45;
                for (int ti = 0; ti < _LobbyTouchCount; ti++)
                {
                    float4 tp = _LobbyTouchPoints[ti];
                    float d = length(posWS.xz - tp.xy) + vertLag + brickNoise - 0.65;
                    float w = 1.0 - smoothstep(tp.z - 0.85, tp.z + 0.15, d);
                    wave = max(wave, w);
                }
                return saturate(max(wave, _LobbyMorphBackfill));
            }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 posWS : TEXCOORD0; };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(input.normalOS);
                o.posWS = posWS;
                float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = cs;
                return o;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                clip(ComputeBrickMask(input.posWS) - 0.48);
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack Off
}

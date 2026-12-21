Shader "AllOfTheLights/LobbyTransitionMorph"
{
    Properties
    {
        [Header(State A Clean Hotel)]
        _BaseMapA ("Albedo A", 2D) = "white" {}
        _ColorA ("Tint A", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _BumpMapA ("Normal A", 2D) = "bump" {}
        _BumpScaleA ("Normal Scale A", Range(0, 2)) = 0.45
        _SmoothnessA ("Smoothness A", Range(0, 1)) = 0.08
        _MetallicA ("Metallic A", Range(0, 1)) = 0.0
        _TileScaleA ("World Tiling A", Float) = 0.35

        [Header(State B Act 3 Decay)]
        _BaseMapB ("Albedo B", 2D) = "gray" {}
        _ColorB ("Tint B", Color) = (0.55, 0.56, 0.56, 1)
        [NoScaleOffset] _BumpMapB ("Normal B", 2D) = "bump" {}
        _BumpScaleB ("Normal Scale B", Range(0, 2)) = 0.72
        _SmoothnessB ("Smoothness B", Range(0, 1)) = 0.14
        _MetallicB ("Metallic B", Range(0, 1)) = 0.05
        _TileScaleB ("World Tiling B", Float) = 0.42

        [Header(Transition Seam)]
        _EdgeTint ("Creeping Seam Tint", Color) = (0.20, 0.08, 0.06, 1)
        _EdgeDarken ("Seam Darkening", Range(0, 1)) = 0.68
        _NoiseScale ("Organic Noise Scale", Float) = 0.58
        _NoiseAmplitude ("Organic Noise Meters", Float) = 3.8
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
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

            TEXTURE2D(_BaseMapA); SAMPLER(sampler_BaseMapA);
            TEXTURE2D(_BumpMapA); SAMPLER(sampler_BumpMapA);
            TEXTURE2D(_BaseMapB); SAMPLER(sampler_BaseMapB);
            TEXTURE2D(_BumpMapB); SAMPLER(sampler_BumpMapB);

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorA;
                float _BumpScaleA;
                float _SmoothnessA;
                float _MetallicA;
                float _TileScaleA;
                float4 _ColorB;
                float _BumpScaleB;
                float _SmoothnessB;
                float _MetallicB;
                float _TileScaleB;
                float4 _EdgeTint;
                float _EdgeDarken;
                float _NoiseScale;
                float _NoiseAmplitude;
            CBUFFER_END

            // Driven live by Floor9BrickLobbyTwist.cs:
            // ZERO change until player physically steps onto Lobby? floor (_LobbyTouchCount > 0)!
            int _LobbyTouchCount;
            float4 _LobbyTouchPoints[32]; // xy = world XZ footstep touch, z = expanding radius, w = 1
            float _LobbyMorphWidth;
            float _LobbyMorphBackfill;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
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

            float Noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i);
                float n100 = Hash31(i + float3(1, 0, 0));
                float n010 = Hash31(i + float3(0, 1, 0));
                float n110 = Hash31(i + float3(1, 1, 0));
                float n001 = Hash31(i + float3(0, 0, 1));
                float n101 = Hash31(i + float3(1, 0, 1));
                float n011 = Hash31(i + float3(0, 1, 1));
                float n111 = Hash31(i + float3(1, 1, 1));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);
                return lerp(lerp(nx00, nx10, f.y), lerp(nx01, nx11, f.y), f.z);
            }

            float OrganicFBM(float3 p)
            {
                float n1 = Noise3D(p);
                float n2 = Noise3D(p * 2.15 + float3(13.7, -4.3, 8.9));
                float n3 = Noise3D(p * 4.40 + float3(-5.1, 11.2, -3.6));
                return n1 * 0.56 + n2 * 0.29 + n3 * 0.15;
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

            float3 BlendWorldNormal(float3 geomN, float3 tsN, int axis)
            {
                // axis: 0 = Y-facing (floor/ceiling -> XZ), 1 = X-facing (ZY), 2 = Z-facing (XY)
                float3 wn = geomN;
                if (axis == 0)
                    wn += float3(tsN.x, 0.0, tsN.y);
                else if (axis == 1)
                    wn += float3(0.0, tsN.y, tsN.x);
                else
                    wn += float3(tsN.x, tsN.y, 0.0);
                return normalize(wn);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 nWS = normalize(IN.normalWS);
                float3 an = abs(nWS);
                int axis = 0;
                float2 baseUV;
                if (an.y >= an.x && an.y >= an.z)
                {
                    axis = 0;
                    baseUV = IN.posWS.xz;
                }
                else if (an.x >= an.z)
                {
                    axis = 1;
                    baseUV = IN.posWS.zy;
                }
                else
                {
                    axis = 2;
                    baseUV = IN.posWS.xy;
                }

                float2 uvA = baseUV * _TileScaleA;
                float2 uvB = baseUV * _TileScaleB;

                float3 albedoA = SAMPLE_TEXTURE2D(_BaseMapA, sampler_BaseMapA, uvA).rgb * _ColorA.rgb;
                float3 albedoB = SAMPLE_TEXTURE2D(_BaseMapB, sampler_BaseMapB, uvB).rgb * _ColorB.rgb;

                float3 nA = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMapA, sampler_BumpMapA, uvA), _BumpScaleA);
                float3 nB = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMapB, sampler_BumpMapB, uvB), _BumpScaleB);

                // Footstep-touch decay: stays 100% clean Hotel until player physically touches a tile!
                float width = max(0.28, _LobbyMorphWidth);
                float3 noiseCoord = IN.posWS * _NoiseScale + float3(0.0, _Time.y * 0.012, 0.0);
                float n = OrganicFBM(noiseCoord);
                float fineN = Noise3D(IN.posWS * 2.6);

                float wave = 0.0;
                float vertLag = max(0.0, IN.posWS.y - 0.15) * 0.52; // Blooms on floor FIRST, then crawls UP walls & ceiling!
                float noiseWarp = (n - 0.5) * _NoiseAmplitude;
                for (int ti = 0; ti < _LobbyTouchCount; ti++)
                {
                    float4 tp = _LobbyTouchPoints[ti];
                    float d = length(IN.posWS.xz - tp.xy) + vertLag + noiseWarp;
                    float w = 1.0 - smoothstep(tp.z - width, tp.z + 0.35, d);
                    wave = max(wave, w);
                }

                float morphT = saturate(max(wave, saturate(_LobbyMorphBackfill * (0.72 + 0.38 * n))));

                // Creeping damp dark/rusty seam hugging the advancing transformation front!
                float edgeBand = smoothstep(0.04, 0.42, morphT) * (1.0 - smoothstep(0.56, 0.96, morphT));
                edgeBand *= (0.75 + 0.5 * fineN);

                float3 albedo = lerp(albedoA, albedoB, morphT);
                // Wet/charred creeping front line so the player unmistakably SEES walls/floor rotting with every step!
                albedo = lerp(albedo, albedo * (1.0 - _EdgeDarken) + _EdgeTint.rgb * 0.42, edgeBand);
                // Subtle damp grunge mottling across decayed Act 3 surfaces (keep concrete grain vivid!)
                albedo *= lerp(1.0, 0.86 + 0.28 * n, morphT);

                float3 tsN = normalize(lerp(nA, nB, morphT));
                float3 finalNormalWS = BlendWorldNormal(nWS, tsN, axis);

                float smoothness = lerp(_SmoothnessA, _SmoothnessB, morphT);
                // Subtle glossy wet sheen directly along the active decay front catches flickering spotlights!
                smoothness = saturate(smoothness + edgeBand * 0.36 + (morphT * step(0.60, n) * 0.14));
                float metallic = lerp(_MetallicA, _MetallicB, morphT);

                InputData inputData = (InputData)0;
                inputData.positionWS = IN.posWS;
                inputData.normalWS = finalNormalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.posWS);
                inputData.shadowCoord = IN.shadowCoord;
                inputData.fogCoord = InitializeInputDataFog(float4(IN.posWS, 1.0), IN.fogCoord);
                inputData.bakedGI = SampleSH(finalNormalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionHCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = metallic;
                surfaceData.specular = half3(0, 0, 0);
                surfaceData.smoothness = smoothness;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.emission = half3(0, 0, 0);
                surfaceData.occlusion = lerp(1.0, 0.72 + 0.28 * n, morphT);
                surfaceData.alpha = 1.0;

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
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

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return o;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_TARGET { return 0; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}

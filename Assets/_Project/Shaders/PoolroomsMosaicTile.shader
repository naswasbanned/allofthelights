Shader "AllOfTheLights/PoolroomsMosaicTile"
{
    Properties
    {
        _TileColor ("Tile Albedo (Ivory <= 0.88)", Color) = (0.878, 0.867, 0.816, 1.0)
        _GroutColor ("Grout Color (Soft Light Grey-Cream)", Color) = (0.796, 0.792, 0.753, 1.0)
        _TileSize ("Tile Size (meters)", Float) = 0.11
        _GroutWidth ("Grout Width (fraction)", Range(0.02, 0.14)) = 0.048
        _BevelWidth ("Pillow Bevel Width", Range(0.04, 0.28)) = 0.14
        _TileVariation ("Per-Tile Value Jitter", Range(0.0, 0.08)) = 0.026
        _GlossVariation ("Per-Tile Gloss Jitter", Range(0.0, 0.18)) = 0.095
        _Smoothness ("Ceramic Smoothness", Range(0.2, 0.85)) = 0.56
        _ClearcoatStrength ("Ceramic Clearcoat Glaze", Range(0.0, 0.6)) = 0.28
        _BumpStrength ("Bevel & Grout Normal Depth", Range(0.1, 1.8)) = 0.95
        _MicroBump ("Ceramic Glaze Micro-Wave", Range(0.0, 0.25)) = 0.06

        [Header(Cylindrical Column Mapping)]
        _UseCylindrical ("Use Cylindrical UV (Columns)", Float) = 0.0
        _ColumnRadius ("Column Radius (m)", Float) = 0.72

        [Header(Animated Caustics Bounce (Calinou CC0))]
        _CausticsTex ("Caustics Texture (Seamless)", 2D) = "black" {}
        _CausticsIntensity ("Wall Caustics Intensity", Range(0.0, 1.0)) = 0.13
        _CausticsColor ("Caustics Warm Tint", Color) = (1.0, 0.97, 0.88, 1.0)
        _CausticsScale ("Caustics World Scale", Float) = 0.24
        _CausticsSpeed ("Caustics Speed", Float) = 0.055
        _WaterLineY ("Water Surface World Y", Float) = -0.05
        _CausticsBandHeight ("Wall Bounce Height Above Water", Float) = 2.6
        _UnderwaterCausticsInt ("Submerged Floor/Wall Caustics", Range(0.0, 0.8)) = 0.24
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_CausticsTex);
            SAMPLER(sampler_CausticsTex);
            float _PoolUseGlobalWaterLineY;
            float _PoolGlobalWaterLineY;

            CBUFFER_START(UnityPerMaterial)
                half4 _TileColor;
                half4 _GroutColor;
                float _TileSize;
                float _GroutWidth;
                float _BevelWidth;
                float _TileVariation;
                float _GlossVariation;
                float _Smoothness;
                float _ClearcoatStrength;
                float _BumpStrength;
                float _MicroBump;
                float _UseCylindrical;
                float _ColumnRadius;
                float _CausticsIntensity;
                half4 _CausticsColor;
                float _CausticsScale;
                float _CausticsSpeed;
                float _WaterLineY;
                float _CausticsBandHeight;
                float _UnderwaterCausticsInt;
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
                float3 normalWS   : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.positionOS = IN.positionOS.xyz;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            // Exact analytical box-filtered anti-aliased mosaic grid (ZERO moire, ZERO shimmer at 1m, 5m, 20m, 100m!)
            // Computes exact integral of periodic tile pulse over pixel footprint [uv - fw/2, uv + fw/2].
            void EvalMosaicTile(float2 gridUV, float2 fw, out half3 albedo, out float smoothness, out float2 grad, out float ao)
            {
                float2 cell = floor(gridUV);
                float2 f = frac(gridUV);
                float2 distEdge = min(f, 1.0 - f);
                float g = _GroutWidth;
                float gw = g * 0.5;
                float tileFrac = 1.0 - g;
                float avgCov = tileFrac * tileFrac;
                float maxFw = max(fw.x, fw.y);

                // Analytical box-filter coverage of tile interior (smoothly replaces step/smoothstep with exact area integral!)
                float2 p0 = gridUV - 0.5 * fw;
                float2 p1 = gridUV + 0.5 * fw;
                float2 s0 = floor(p0) * tileFrac + clamp(frac(p0) - gw, 0.0, tileFrac);
                float2 s1 = floor(p1) * tileFrac + clamp(frac(p1) - gw, 0.0, tileFrac);
                float2 covXY = saturate((s1 - s0) / max(fw, 0.0005));
                float filteredTile = covXY.x * covXY.y;

                // Smooth far-distance lock to exact analytical tile+grout coverage average before Nyquist moire begins
                // (box-filter stays alias-free up to ~0.28..0.62 so midground 5-12m walls keep crisp Ref #1 mosaic texture!)
                float gridFade = smoothstep(0.62, 0.28, maxFw);
                float isTile = lerp(avgCov, filteredTile, gridFade);

                // Normal bevel & cavity AO fade cleanly BEFORE sub-pixel normal aliasing occurs!
                float normalFade = smoothstep(0.28, 0.05, maxFw);
                float jitterFade = smoothstep(0.32, 0.06, maxFw);

                float rnd1 = hash21(cell);
                float rnd2 = hash21(cell + 17.7);
                float rnd3 = hash21(cell + 41.3);

                float avgAO = lerp(0.86, 1.0, avgCov);
                if (normalFade > 0.005)
                {
                    // Rounded tile shoulder ramp (visible at 1m and 5m; skipped cleanly on distant walls for speed!)
                    float bx0 = saturate((distEdge.x - gw) / max(_BevelWidth, 0.01));
                    float by0 = saturate((distEdge.y - gw) / max(_BevelWidth, 0.01));
                    float slopeX = (1.0 - bx0 * bx0) * (f.x < 0.5 ? -1.0 : 1.0) * step(gw, distEdge.x);
                    float slopeY = (1.0 - by0 * by0) * (f.y < 0.5 ? -1.0 : 1.0) * step(gw, distEdge.y);
                    float notchX = (f.x < 0.5 ? -1.0 : 1.0) * (1.0 - bx0) * step(gw * 0.65, distEdge.x) * step(distEdge.x, gw + 0.03);
                    float notchY = (f.y < 0.5 ? -1.0 : 1.0) * (1.0 - by0) * step(gw * 0.65, distEdge.y) * step(distEdge.y, gw + 0.03);

                    float2 tilt = (float2(rnd2, rnd3) - 0.5) * _MicroBump * 0.55;
                    float2 glazeWave = float2(
                        sin((f.x - 0.5) * 6.283 + rnd1 * 6.283),
                        cos((f.y - 0.5) * 6.283 + rnd2 * 6.283)) * _MicroBump * 0.25;

                    grad = ((float2(slopeX, slopeY) * 0.42 + float2(notchX, notchY) * 0.52) * _BumpStrength + tilt + glazeWave) * normalFade;
                    ao = lerp(avgAO, lerp(0.86, 1.0, smoothstep(0.0, 0.14, min(bx0, by0))), normalFade);
                }
                else
                {
                    grad = 0;
                    ao = avgAO;
                }

                // Subtle per-tile value & ivory-temperature jitter (faded before Nyquist limit -> zero sparkle!)
                half var = (rnd1 - 0.5) * 2.0 * _TileVariation * jitterFade;
                half3 tileCol = saturate(_TileColor.rgb * (1.0 + var));
                tileCol.r *= (1.0 + (rnd2 - 0.5) * 0.016 * jitterFade);
                tileCol.b *= (1.0 - (rnd2 - 0.5) * 0.016 * jitterFade);

                albedo = lerp(_GroutColor.rgb, tileCol, isTile) * ao;

                // Subtle per-tile gloss variation converging smoothly to clean ceramic average from afar
                float tileSmooth = saturate(_Smoothness + (rnd3 - 0.5) * 2.0 * _GlossVariation * jitterFade);
                smoothness = lerp(0.20, tileSmooth, isTile);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 Ngeom = normalize(IN.normalWS);
                float invSize = 1.0 / max(_TileSize, 0.04);

                // Compute world-space pixel derivatives OUTSIDE any branch (safe HLSL & zero atan2 seam discontinuity!)
                float3 dxWS = ddx(IN.positionWS);
                float3 dyWS = ddy(IN.positionWS);

                half3 albedo;
                float smoothness;
                float2 grad;
                float ao;
                float3 T, B;
                float2 uv, fw;

                if (_UseCylindrical > 0.5 && abs(Ngeom.y) < 0.72)
                {
                    // Seamless integer-snapped arc-length mapping for cylindrical columns (zero atan2 seam & zero fwidth spike!)
                    float ang = atan2(IN.positionOS.x, IN.positionOS.z);
                    float circ = 6.2831853 * max(_ColumnRadius, 0.25);
                    float tilesAround = max(12.0, round(circ * invSize));
                    float effInvU = tilesAround / circ;
                    T = normalize(cross(float3(0, 1, 0), Ngeom));
                    B = float3(0, 1, 0);
                    uv = float2((ang / 6.2831853 + 0.5) * tilesAround, IN.positionWS.y * invSize);
                    fw = max(float2(
                        (abs(dot(dxWS, T)) + abs(dot(dyWS, T))) * effInvU,
                        (abs(dot(dxWS, B)) + abs(dot(dyWS, B))) * invSize), 0.0005);
                }
                else
                {
                    // Consistent world-space triplanar mapping; keep entire 45° rounded coping lip continuously on XZ (zero corner flip!)
                    float3 an = abs(Ngeom);
                    if (an.y >= 0.45)
                    {
                        uv = IN.positionWS.xz * invSize;
                        T = float3(1, 0, 0); B = float3(0, 0, 1);
                    }
                    else if (an.x >= an.z)
                    {
                        uv = IN.positionWS.zy * invSize;
                        T = float3(0, 0, 1); B = float3(0, 1, 0);
                    }
                    else
                    {
                        uv = IN.positionWS.xy * invSize;
                        T = float3(1, 0, 0); B = float3(0, 1, 0);
                    }
                    fw = max(float2(
                        (abs(dot(dxWS, T)) + abs(dot(dyWS, T))) * invSize,
                        (abs(dot(dxWS, B)) + abs(dot(dyWS, B))) * invSize), 0.0005);
                }
                EvalMosaicTile(uv, fw, albedo, smoothness, grad, ao);

                float3 N = normalize(Ngeom - T * grad.x - B * grad.y);
                float3 viewDir = GetWorldSpaceNormalizeViewDir(IN.positionWS);

                // URP PBR Lighting (supports Spot cookies + Soft shadows + ReflectionProbe!)
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = N;
                inputData.viewDirectionWS = viewDir;
                inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                inputData.fogCoord = IN.fogFactor;
                inputData.bakedGI = SampleSH(N) * ao;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.specular = half3(0.05, 0.05, 0.05);
                surfaceData.metallic = 0.0;
                surfaceData.smoothness = smoothness;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.occlusion = ao;
                surfaceData.alpha = 1.0;

                half4 col = UniversalFragmentPBR(inputData, surfaceData);

                // Glazed ceramic clearcoat specular highlight catching warm Directional sun + additional lights!
                float ndotv = saturate(dot(N, viewDir));
                float coatFres = 0.04 + 0.96 * pow(1.0 - ndotv, 4.0);
                half3 coatSpec = 0;
                {
                    Light ml = GetMainLight(inputData.shadowCoord);
                    float3 mH = normalize(ml.direction + viewDir);
                    float mSpec = pow(saturate(dot(N, mH)), 84.0) * 0.32;
                    coatSpec += ml.color * (ml.distanceAttenuation * ml.shadowAttenuation * mSpec);
                }
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light al = GetAdditionalLight(lightIndex, IN.positionWS, inputData.shadowMask);
                    float3 H = normalize(al.direction + viewDir);
                    float ndh = saturate(dot(N, H));
                    float spec = pow(ndh, 96.0) * 0.22;
                    coatSpec += al.color * (al.distanceAttenuation * al.shadowAttenuation * spec);
                LIGHT_LOOP_END
                col.rgb += coatSpec * coatFres * _ClearcoatStrength * (0.4 + 0.6 * ao);

                // Live waterline override from PoolroomsDrainTwist (outside UnityPerMaterial -> SRP Batcher safe!)
                float liveWaterY = (_PoolUseGlobalWaterLineY > 0.5) ? _PoolGlobalWaterLineY : _WaterLineY;

                // Animated water-bounce caustics on walls, curved amphitheater & columns above waterline (Calinou CC0!)
                if (_CausticsIntensity > 0.001 && abs(Ngeom.y) < 0.78)
                {
                    float hAbove = IN.positionWS.y - liveWaterY;
                    float band = smoothstep(-0.30, 0.20, hAbove) * (1.0 - smoothstep(_CausticsBandHeight * 0.42, _CausticsBandHeight, hAbove));
                    if (band > 0.005)
                    {
                        float t = _Time.y * _CausticsSpeed;
                        float2 baseCoord = (abs(Ngeom.x) > abs(Ngeom.z)) ? IN.positionWS.zy : IN.positionWS.xy;
                        float2 cp1 = baseCoord * _CausticsScale + float2(t, t * 0.58);
                        float2 cp2 = baseCoord * (_CausticsScale * 1.31) + float2(-t * 0.68, t * 0.81);
                        half c1 = SAMPLE_TEXTURE2D(_CausticsTex, sampler_CausticsTex, cp1).r;
                        half c2 = SAMPLE_TEXTURE2D(_CausticsTex, sampler_CausticsTex, cp2).r;
                        half caust = saturate(pow(saturate(max(c1, c2) * 0.88), 1.80));
                        // Stronger on side facing the low East warm sunlight (euler 11.5, -80, 0)
                        float sunSide = saturate(dot(Ngeom, normalize(float3(0.965, 0.20, -0.17))) * 0.65 + 0.35);
                        col.rgb += _CausticsColor.rgb * caust * band * sunSide * _CausticsIntensity;
                    }
                }

                // Underwater darkened-teal tint + SLOW SUNLIT CAUSTICS projected directly on submerged pool floor & inner walls!
                if (IN.positionWS.y < liveWaterY - 0.005)
                {
                    float sub = saturate((liveWaterY - IN.positionWS.y) * 2.2);
                    col.rgb *= lerp(half3(1, 1, 1), half3(0.64, 0.90, 0.85), sub);
                    if (_UnderwaterCausticsInt > 0.001)
                    {
                        float ut = _Time.y * (_CausticsSpeed * 0.72);
                        float2 uCoord = (abs(Ngeom.y) >= 0.5) ? IN.positionWS.xz : ((abs(Ngeom.x) > abs(Ngeom.z)) ? IN.positionWS.zy : IN.positionWS.xy);
                        float2 up1 = uCoord * (_CausticsScale * 1.45) + float2(ut, -ut * 0.65);
                        float2 up2 = uCoord * (_CausticsScale * 1.92) + float2(-ut * 0.58, ut * 0.78);
                        half uc1 = SAMPLE_TEXTURE2D(_CausticsTex, sampler_CausticsTex, up1).r;
                        half uc2 = SAMPLE_TEXTURE2D(_CausticsTex, sampler_CausticsTex, up2).r;
                        half uCaust = saturate(pow(saturate(max(uc1, uc2) * 0.94), 2.55));
                        col.rgb += _CausticsColor.rgb * uCaust * _UnderwaterCausticsInt * saturate(sub * 1.8);
                    }
                }

                col.rgb = MixFog(col.rgb, IN.fogFactor);
                return col;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}

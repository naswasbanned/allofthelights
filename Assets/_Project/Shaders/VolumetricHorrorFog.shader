Shader "AllOfTheLights/VolumetricHorrorFog"
{
    Properties
    {
        _DarkCoreColor ("Dark Absorptive Core", Color) = (0.014, 0.020, 0.026, 1.0)
        _RimScatterColor ("Ambient Smoke Rim", Color) = (0.065, 0.088, 0.105, 1.0)
        _DensityScale ("Density Scale", Range(0.5, 8.0)) = 3.5
        _NoiseScale ("Billow Scale", Range(0.2, 2.5)) = 0.82
        _DriftSpeed ("Swirl Speed", Range(0.0, 1.5)) = 0.22
        _FlashlightScatter ("Flashlight Scatter Strength", Range(0.0, 2.0)) = 0.34
        _PointLightScatter ("Point Light Scatter Strength", Range(0.0, 2.0)) = 0.42
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+20"
        }

        Pass
        {
            Name "VolumetricHorrorFog"
            Cull Front
            ZTest Always
            ZWrite Off
            // True Beer-Lambert light absorption: final = accumLight + sceneColor * transmittance
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_DensityTex);
            SAMPLER(sampler_DensityTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _DarkCoreColor;
                half4 _RimScatterColor;
                float _DensityScale;
                float _NoiseScale;
                float _DriftSpeed;
                float _FlashlightScatter;
                float _PointLightScatter;
            CBUFFER_END

            float3 _VolumeMin;
            float3 _VolumeMax;

            float4 _FlashlightPos;
            float4 _FlashlightDir;
            float4 _FlashlightCone;
            float4 _FlashlightColor;

            int _FogLightCount;
            float4 _FogLightPosRange[12];
            float4 _FogLightColors[12];

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            float2 RayAABB(float3 ro, float3 invDir, float3 bMin, float3 bMax)
            {
                float3 t0 = (bMin - ro) * invDir;
                float3 t1 = (bMax - ro) * invDir;
                float3 tmin = min(t0, t1);
                float3 tmax = max(t0, t1);
                float tNear = max(max(tmin.x, tmin.y), tmin.z);
                float tFar = min(min(tmax.x, tmax.y), tmax.z);
                return float2(tNear, tFar);
            }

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

            // Smooth 2-octave volumetric puffs (soft rounded clouds, zero sharp ridged creases!)
            float BillowFBM(float3 p, float t)
            {
                float3 drift1 = float3(t * 0.42, -t * 0.14, -t * 0.28);
                float3 drift2 = float3(-t * 0.30, t * 0.22, t * 0.38);

                float n1 = Noise3D(p * _NoiseScale + drift1);
                float n2 = Noise3D(p * (_NoiseScale * 2.15) + drift2);

                float puff1 = smoothstep(0.12, 0.88, n1);
                float puff2 = smoothstep(0.15, 0.85, n2);
                return saturate(puff1 * 0.64 + puff2 * 0.36);
            }

            // Wall-safe domain-warped density sample: checks unwarped cell first so smoke NEVER crosses into walls!
            float SampleBaseFill(float3 pos, float3 invVolSize)
            {
                float2 uv = (pos.xz - _VolumeMin.xz) * invVolSize.xz;
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                    return 0.0;
                return SAMPLE_TEXTURE2D_LOD(_DensityTex, sampler_DensityTex, uv, 0).r;
            }

            float SampleWarpedFill(float3 pos, float3 invVolSize, float t)
            {
                float raw = SampleBaseFill(pos, invVolSize);
                if (raw <= 0.012)
                    return 0.0;

                float wx = Noise3D(pos * 0.62 + float3(t * 0.28, 0.0, -t * 0.22)) - 0.5;
                float wz = Noise3D(pos * 0.62 + float3(-t * 0.22 + 17.3, 4.1, t * 0.30)) - 0.5;
                float3 warpedPos = pos + float3(wx, 0.0, wz) * 0.72;
                float warped = SampleBaseFill(warpedPos, invVolSize);

                // Blend warped billowing front strictly inside valid open space (raw acts as hard wall mask!)
                return lerp(raw, min(warped, raw * 1.35), smoothstep(0.02, 0.26, raw));
            }

            // Ultra-cheap 1-octave shadow proxy matched to warped puffs (zero sharp crease seams!)
            float SampleSmokeShadowFast(float3 pos, float3 invVolSize, float t)
            {
                float baseFill = SampleWarpedFill(pos, invVolSize, t);
                if (baseFill <= 0.02) return 0.0;
                float hNorm = saturate((pos.y - _VolumeMin.y) * invVolSize.y);
                float maxHeight = lerp(0.24, 0.94, pow(smoothstep(0.04, 0.94, baseFill), 0.75));
                if (hNorm > maxHeight + 0.16) return 0.0;
                float n1 = Noise3D(pos * _NoiseScale + float3(t * 0.42, -t * 0.14, -t * 0.28));
                float puff = smoothstep(0.12, 0.88, n1);
                return baseFill * puff * _DensityScale * 0.68;
            }

            float SampleSmokeDensity(float3 pos, float3 invVolSize, float t, out float outBillow)
            {
                outBillow = 0.0;
                float baseFill = SampleWarpedFill(pos, invVolSize, t);
                if (baseFill <= 0.012)
                    return 0.0;

                float hNorm = saturate((pos.y - _VolumeMin.y) * invVolSize.y);
                // Floor-hugging billowing profile: swells outward low and rises into rounded cloud domes (never a flat ceiling box!)
                float fillCurve = smoothstep(0.02, 0.96, baseFill);
                float maxHeight = lerp(0.22, 0.94, pow(fillCurve, 0.74));
                if (hNorm > maxHeight + 0.24)
                    return 0.0;

                float billow = BillowFBM(pos, t);
                outBillow = billow;

                // Soft sculptural vertical erosion + gentle ceiling fade
                float heightMask = smoothstep(maxHeight + 0.18, maxHeight - 0.30, hNorm - (billow - 0.48) * 0.56);
                float ceilingSoft = smoothstep(1.00, 0.80, hNorm);
                float floorWeight = lerp(1.38, 0.76, smoothstep(0.0, 0.85, hNorm));

                // Wider soft leading-edge transition removes blocky cliffs!
                float frontErode = smoothstep(0.04, 0.92, baseFill);
                float threshold = lerp(0.54, 0.08, frontErode);
                float puffMask = smoothstep(threshold, threshold + 0.46, billow + frontErode * 0.34);

                float softBase = fillCurve * fillCurve * (3.0 - 2.0 * fillCurve);
                return softBase * heightMask * ceilingSoft * puffMask * floorWeight * _DensityScale;
            }

            float InterleavedGradientNoise(float2 pixelPos)
            {
                // High-frequency uncorrelated hash avoids both concentric slice rings AND diagonal Moire stripes!
                float h = dot(pixelPos, float2(127.1, 311.7));
                return frac(sin(h) * 43758.5453123);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionHCS);
                float rawDepth = SampleSceneDepth(screenUV);

                #if !UNITY_REVERSED_Z
                    rawDepth = rawDepth * 2.0 - 1.0;
                #endif

                float3 sceneWorldPos = ComputeWorldSpacePosition(screenUV, rawDepth, UNITY_MATRIX_I_VP);
                float3 camPos = _WorldSpaceCameraPos;
                float3 toScene = sceneWorldPos - camPos;
                float sceneDist = length(toScene);
                float3 rayDir = toScene / max(sceneDist, 1e-5);

                float3 invDir = 1.0 / (abs(rayDir) < 1e-5 ? float3(1e-5, 1e-5, 1e-5) : rayDir);
                float2 boxHit = RayAABB(camPos, invDir, _VolumeMin, _VolumeMax);

                float tStart = max(0.02, boxHit.x);
                float tEnd = min(sceneDist, min(boxHit.y, 14.5));
                if (tEnd <= tStart)
                    discard;

                float3 invVolSize = 1.0 / max(_VolumeMax - _VolumeMin, float3(0.001, 0.001, 0.001));
                float animTime = _Time.y * _DriftSpeed;

                // Adaptive near-weighted marching: ~2.5x finer steps close to camera/plume, zero extra steps!
                const int STEPS = 38;
                float marchLen = tEnd - tStart;
                float jitter = InterleavedGradientNoise(IN.positionHCS.xy);

                float transmittance = 1.0;
                float3 accumLight = float3(0.0, 0.0, 0.0);

                bool flashOn = _FlashlightPos.w > 0.5;
                float3 flashPos = _FlashlightPos.xyz;
                float3 flashDir = _FlashlightDir.xyz;
                float flashRange = _FlashlightDir.w;

                [loop]
                for (int i = 0; i < STEPS; i++)
                {
                    if (transmittance < 0.02)
                        break;

                    float u0 = i / (float)STEPS;
                    float u1 = (i + 1) / (float)STEPS;
                    // Blend linear + quadratic spacing for silky close-up clouds without diagonal stippling
                    float f0 = lerp(u0, u0 * u0, 0.55);
                    float f1 = lerp(u1, u1 * u1, 0.55);
                    float segLen = (f1 - f0) * marchLen;
                    float t = tStart + (f0 * marchLen) + (jitter * segLen);

                    float3 pos = camPos + rayDir * t;
                    float billow;
                    float dens = SampleSmokeDensity(pos, invVolSize, animTime, billow);

                    if (dens > 0.01)
                    {
                        // 1. Thick pitch-dark absorptive smoke core with fast sculpted top-down self-shadow
                        float shadowUp = SampleSmokeShadowFast(pos + float3(0.0, 0.35, 0.0), invVolSize, animTime);
                        float puffRelief = exp(-shadowUp * 1.15) * (0.25 + 0.75 * billow);
                        float3 sampleColor = lerp(_DarkCoreColor.rgb, _RimScatterColor.rgb, puffRelief);

                        // 2. Sculpted Flashlight Surface Scattering (fast 1-octave shadow proxy)
                        if (flashOn)
                        {
                            float3 toSample = pos - flashPos;
                            float dFlash = length(toSample);
                            if (dFlash < flashRange && dFlash > 0.05)
                            {
                                float3 lDir = toSample / dFlash;
                                float cosAngle = dot(lDir, flashDir);
                                float spotMask = smoothstep(_FlashlightCone.x, _FlashlightCone.y, cosAngle);
                                if (spotMask > 0.001)
                                {
                                    float atten = saturate(1.0 - dFlash / flashRange);
                                    atten = atten * atten;

                                    float s1 = SampleSmokeShadowFast(pos - lDir * 0.42, invVolSize, animTime);
                                    float lightTrans = exp(-s1 * 1.45);

                                    float surfaceSculpt = saturate(0.25 + billow * 0.95) * lightTrans;
                                    sampleColor += _FlashlightColor.rgb * (spotMask * atten * surfaceSculpt * _FlashlightScatter);
                                }
                            }
                        }

                        // 3. Dynamic Local Lights (Red Vent Strobes, Green EXIT Signs, Warm Elevator)
                        for (int li = 0; li < _FogLightCount; li++)
                        {
                            float3 lp = _FogLightPosRange[li].xyz;
                            float lr = _FogLightPosRange[li].w;
                            float3 dVec = pos - lp;
                            float distSq = dot(dVec, dVec);
                            if (distSq < lr * lr)
                            {
                                float dist = sqrt(distSq);
                                float atten = saturate(1.0 - dist / lr);
                                atten = atten * atten;
                                float lShad = exp(-dens * 0.42);
                                sampleColor += _FogLightColors[li].rgb * (atten * lShad * (0.30 + 0.70 * billow) * _PointLightScatter * 0.16);
                            }
                        }

                        float stepOptical = dens * segLen;
                        float stepAlpha = 1.0 - exp(-stepOptical);
                        accumLight += transmittance * sampleColor * stepAlpha;
                        transmittance *= (1.0 - stepAlpha);
                    }
                }

                float alpha = saturate(1.0 - transmittance);
                if (alpha <= 0.004)
                    discard;

                return half4(accumLight, alpha);
            }
            ENDHLSL
        }
    }
}

Shader "AllOfTheLights/VolumetricHorrorFogLegacy"
{
    Properties
    {
        _DarkCoreColor ("Dark Absorptive Core", Color) = (0.014, 0.020, 0.026, 1.0)
        _RimScatterColor ("Ambient Smoke Rim", Color) = (0.065, 0.088, 0.105, 1.0)
        _DensityScale ("Density Scale", Range(0.5, 8.0)) = 4.2
        _NoiseScale ("Billow Scale", Range(0.2, 2.5)) = 0.95
        _DriftSpeed ("Swirl Speed", Range(0.0, 1.5)) = 0.24
        _FlashlightScatter ("Flashlight Scatter Strength", Range(0.0, 2.0)) = 0.36
        _PointLightScatter ("Point Light Scatter Strength", Range(0.0, 2.0)) = 0.72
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
            float _FloorSpreadMode;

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

            // Optimized 2-octave sculptural billowing noise (big chunky CS2 puffs + crisp detail, 33% fewer hashes)
            float BillowFBM(float3 p, float t)
            {
                float3 drift1 = float3(t * 0.45, -t * 0.16, -t * 0.30);
                float3 drift2 = float3(-t * 0.35, t * 0.24, t * 0.42);

                float n1 = Noise3D(p * _NoiseScale + drift1);
                float n2 = Noise3D(p * (_NoiseScale * 2.25) + drift2);

                float puff1 = 1.0 - abs(n1 * 2.0 - 1.0);
                float puff2 = 1.0 - abs(n2 * 2.0 - 1.0);
                return saturate(puff1 * puff1 * 0.62 + puff2 * 0.38);
            }

            float3 SampleFillWallCeil(float3 pos, float3 invVolSize)
            {
                float2 uv = (pos.xz - _VolumeMin.xz) * invVolSize.xz;
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                    return float3(0.0, 0.0, 1.0);
                return SAMPLE_TEXTURE2D_LOD(_DensityTex, sampler_DensityTex, uv, 0).rgb;
            }

            float SampleBaseFill(float3 pos, float3 invVolSize)
            {
                return SampleFillWallCeil(pos, invVolSize).r;
            }

            // Ultra-cheap 1-octave shadow proxy (saves ~70% ALU vs full FBM on every shadow check!)
            float SampleSmokeShadowFast(float3 pos, float3 invVolSize, float t)
            {
                float baseFill = SampleBaseFill(pos, invVolSize);
                if (baseFill <= 0.02) return 0.0;
                float hNorm = saturate((pos.y - _VolumeMin.y) * invVolSize.y);
                float maxHeight = _FloorSpreadMode > 0.5
                    ? lerp(0.14, 0.68, smoothstep(0.03, 0.85, baseFill))
                    : lerp(0.36, 1.12, smoothstep(0.05, 0.80, baseFill));
                if (hNorm > maxHeight + 0.16) return 0.0;
                float n1 = Noise3D(pos * _NoiseScale + float3(t * 0.45, -t * 0.16, -t * 0.30));
                float puff = 1.0 - abs(n1 * 2.0 - 1.0);
                return baseFill * saturate(puff * 1.15) * _DensityScale * 0.85;
            }

            float SampleSmokeDensity(float3 pos, float3 invVolSize, float t, out float outBillow)
            {
                outBillow = 0.0;
                float baseFill = SampleBaseFill(pos, invVolSize);
                if (baseFill <= 0.015)
                    return 0.0;

                float hNorm = saturate((pos.y - _VolumeMin.y) * invVolSize.y);
                float maxHeight = _FloorSpreadMode > 0.5
                    ? lerp(0.16, 0.72, smoothstep(0.03, 0.85, baseFill))
                    : lerp(0.36, 1.12, smoothstep(0.05, 0.80, baseFill));
                if (hNorm > maxHeight + 0.22)
                    return 0.0;

                float billow = BillowFBM(pos, t);
                outBillow = billow;

                float heightMask = 1.0 - smoothstep(maxHeight - 0.28, maxHeight + 0.18, hNorm - (billow - 0.5) * 0.44);
                float floorWeight = _FloorSpreadMode > 0.5 ? lerp(1.75, 0.34, hNorm) : lerp(1.22, 0.85, hNorm);

                float softFill = smoothstep(0.02, 0.60, baseFill);
                float puffMask = smoothstep(0.24, 0.72, billow * 0.82 + softFill * 0.38);

                return clamp(softFill * heightMask * puffMask * floorWeight * _DensityScale * 0.78, 0.0, 3.2);
            }

            float InterleavedGradientNoise(float2 pixelPos)
            {
                float3 magic = float3(0.06711056, 0.00583715, 52.9829189);
                return frac(magic.z * frac(dot(pixelPos, magic.xy)));
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionHCS);
                // Reconstruct ray direction strictly from camera far plane (zero _CameraDepthTexture dependency!)
                #if UNITY_REVERSED_Z
                    float farDepth = 0.0;
                #else
                    float farDepth = 1.0;
                #endif
                float3 farWorldPos = ComputeWorldSpacePosition(screenUV, farDepth, UNITY_MATRIX_I_VP);
                float3 camPos = _WorldSpaceCameraPos;
                // Camera standing above the floor's ceiling slab (e.g., upper Exit Stairs landing)
                // cannot see through the concrete slab into the fog volume below!
                if (camPos.y >= _VolumeMax.y - 0.02)
                    discard;
                float3 rayDir = normalize(farWorldPos - camPos);

                float3 invDir = 1.0 / (abs(rayDir) < 1e-5 ? float3(1e-5, 1e-5, 1e-5) : rayDir);
                float2 boxHit = RayAABB(camPos, invDir, _VolumeMin, _VolumeMax);

                // Keep tEnd bounded cleanly to the fog volume box — raised to 105m so vast 84m-92m halls (F17/F18 Outer Lobby!)
                // visibly show creeping smoke all the way from the elevator entrance!
                float tStart = max(0.02, boxHit.x);
                float tEnd = min(boxHit.y, 105.0);
                if (tEnd <= tStart)
                    discard;

                float3 invVolSize = 1.0 / max(_VolumeMax - _VolumeMin, float3(0.001, 0.001, 0.001));
                float animTime = _Time.y * _DriftSpeed;

                const int STEPS = 96;
                float marchLen = tEnd - tStart;
                float stepSize = marchLen / STEPS;
                float jitter = InterleavedGradientNoise(IN.positionHCS.xy);
                float t = tStart + jitter * stepSize * 0.10;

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

                    float3 pos = camPos + rayDir * t;
                    float3 fw = SampleFillWallCeil(pos, invVolSize);
                    float effStep = stepSize;
                    bool hitWallStop = false;
                    // Smooth binary-refined wall & header contact eliminates BOTH wall side gaps
                    // AND jitter halftone dot bands while keeping zero bleed through solid 0.24m walls!
                    if (t > 0.18)
                    {
                        bool blockedAtPos = fw.g > 0.72 || (fw.b < 0.90 && pos.y > lerp(_VolumeMin.y, _VolumeMax.y, fw.b));
                        if (blockedAtPos)
                        {
                            float tLo = max(tStart, t - stepSize);
                            float tHi = t;
                            [unroll]
                            for (int bi = 0; bi < 4; bi++)
                            {
                                float tMid = (tLo + tHi) * 0.5;
                                float3 pMid = camPos + rayDir * tMid;
                                float3 fwM = SampleFillWallCeil(pMid, invVolSize);
                                bool blkM = fwM.g > 0.72 || (fwM.b < 0.90 && pMid.y > lerp(_VolumeMin.y, _VolumeMax.y, fwM.b));
                                if (blkM) tHi = tMid;
                                else tLo = tMid;
                            }
                            effStep = max(0.0, tLo - (t - stepSize));
                            pos = camPos + rayDir * tLo;
                            fw = SampleFillWallCeil(pos, invVolSize);
                            hitWallStop = true;
                            if (effStep <= 0.005)
                                break;
                        }
                    }
                    float billow;
                    float dens = fw.r > 0.015 ? SampleSmokeDensity(pos, invVolSize, animTime, billow) : 0.0;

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

                                    float s1 = SampleSmokeShadowFast(pos - lDir * 0.38, invVolSize, animTime);
                                    float lightTrans = exp(-s1 * 2.1);

                                    float surfaceSculpt = saturate(billow * 1.15) * lightTrans;
                                    sampleColor += _FlashlightColor.rgb * (spotMask * atten * surfaceSculpt * _FlashlightScatter);
                                }
                            }
                        }

                        // 3. Dynamic Local Point Lights (Red Vent Strobes, Green EXIT Signs, Warm Elevator)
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
                                float lShad = max(0.24, exp(-dens * 0.22));
                                sampleColor += _FogLightColors[li].rgb * (atten * lShad * (0.42 + 0.58 * billow) * _PointLightScatter * 0.14);
                            }
                        }

                        float stepOptical = clamp(dens * effStep, 0.0, 2.2);
                        float stepAlpha = 1.0 - exp(-stepOptical);
                        accumLight += transmittance * clamp(sampleColor, 0.0, 3.5) * stepAlpha;
                        transmittance *= (1.0 - stepAlpha);
                    }

                    if (hitWallStop)
                        break;

                    t += stepSize;
                }

                float alpha = saturate(1.0 - transmittance);
                if (alpha <= 0.004)
                    discard;

                accumLight = clamp(accumLight, 0.0, 2.6);
                return half4(accumLight, alpha);
            }
            ENDHLSL
        }
    }
}

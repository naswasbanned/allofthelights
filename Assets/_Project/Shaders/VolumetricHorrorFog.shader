Shader "AllOfTheLights/VolumetricHorrorFog"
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

                float n000 = Hash31(i + float3(0, 0, 0));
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

                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);
                return lerp(nxy0, nxy1, f.z);
            }

            // Sculptural CS2-style chunky cauliflower smoke billow (multi-octave ridged + puffy 3D FBM)
            float BillowFBM(float3 p)
            {
                float t = _Time.y * _DriftSpeed;
                float3 drift1 = float3(t * 0.45, -t * 0.16, -t * 0.30);
                float3 drift2 = float3(-t * 0.35, t * 0.24, t * 0.42);

                float n1 = Noise3D(p * _NoiseScale + drift1);
                float n2 = Noise3D(p * (_NoiseScale * 2.15) + drift2);
                float n3 = Noise3D(p * (_NoiseScale * 4.4) - drift1 * 1.4);

                // Round bulging puffs with sharp dark crevices between lumps
                float puff1 = 1.0 - abs(n1 * 2.0 - 1.0);
                float puff2 = 1.0 - abs(n2 * 2.0 - 1.0);
                float billow = puff1 * puff1 * 0.52 + puff2 * 0.32 + n3 * 0.16;
                return saturate(billow);
            }

            float SampleSmokeDensity(float3 pos, out float outBillow)
            {
                outBillow = 0.0;
                float3 volSize = max(_VolumeMax - _VolumeMin, float3(0.001, 0.001, 0.001));
                float2 uv = (pos.xz - _VolumeMin.xz) / volSize.xz;
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                    return 0.0;

                float baseFill = SAMPLE_TEXTURE2D_LOD(_DensityTex, sampler_DensityTex, uv, 0).r;
                if (baseFill <= 0.015)
                    return 0.0;

                float billow = BillowFBM(pos);
                outBillow = billow;

                // Roll in heavy & low along floor first, then swell in thick chunky clouds up to the ceiling
                float hNorm = saturate((pos.y - _VolumeMin.y) / volSize.y);
                float maxHeight = lerp(0.36, 1.12, smoothstep(0.05, 0.80, baseFill));
                float heightMask = smoothstep(maxHeight + 0.14, maxHeight - 0.24, hNorm - (billow - 0.5) * 0.40);
                float floorWeight = lerp(1.30, 0.88, hNorm);

                // Strong turbulent cloud erosion along advancing front -> zero straight grid lines!
                float frontErode = smoothstep(0.08, 0.88, baseFill);
                float threshold = lerp(0.62, 0.10, frontErode);
                float puffMask = smoothstep(threshold, threshold + 0.34, billow + frontErode * 0.28);

                return baseFill * heightMask * puffMask * floorWeight * _DensityScale;
            }

            float InterleavedGradientNoise(float2 pixelPos)
            {
                float3 magic = float3(0.06711056, 0.00583715, 52.9829189);
                return frac(magic.z * frac(dot(pixelPos, magic.xy)));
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
                float tEnd = min(sceneDist, min(boxHit.y, 18.0));
                if (tEnd <= tStart)
                    discard;

                const int STEPS = 48;
                float marchLen = tEnd - tStart;
                float stepSize = marchLen / STEPS;
                float jitter = InterleavedGradientNoise(IN.positionHCS.xy);
                float t = tStart + jitter * stepSize;

                float transmittance = 1.0;
                float3 accumLight = float3(0.0, 0.0, 0.0);

                bool flashOn = _FlashlightPos.w > 0.5;
                float3 flashPos = _FlashlightPos.xyz;
                float3 flashDir = _FlashlightDir.xyz;
                float flashRange = _FlashlightDir.w;

                [loop]
                for (int i = 0; i < STEPS; i++)
                {
                    if (transmittance < 0.012)
                        break;

                    float3 pos = camPos + rayDir * t;
                    float billow;
                    float dens = SampleSmokeDensity(pos, billow);

                    if (dens > 0.01)
                    {
                        // 1. Thick pitch-dark absorptive smoke core with subtle sculpted 3D puff crevices
                        float dummy;
                        float shadowUp = SampleSmokeDensity(pos + float3(0.0, 0.35, 0.0), dummy);
                        float puffRelief = exp(-shadowUp * 1.15) * (0.25 + 0.75 * billow);
                        float3 sampleColor = lerp(_DarkCoreColor.rgb, _RimScatterColor.rgb, puffRelief);

                        // 2. Sculpted Flashlight Surface Scattering (illuminates front rolling puffs, absorbs beam deep inside!)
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

                                    // 2-step directional self-shadow toward flashlight -> crisp CS2 3D cloud lumps & dark crevices!
                                    float s1 = SampleSmokeDensity(pos - lDir * 0.28, dummy);
                                    float s2 = SampleSmokeDensity(pos - lDir * 0.68, dummy);
                                    float lightTrans = exp(-(s1 * 1.1 + s2 * 1.4));

                                    // Powder / dark-smoke surface sheen (brightens exposed front bumps, keeps interior dark)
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
                                float3 toLight = -dVec / max(dist, 0.01);
                                float lShad = exp(-SampleSmokeDensity(pos + toLight * 0.35, dummy) * 1.25);
                                sampleColor += _FogLightColors[li].rgb * (atten * lShad * (0.35 + 0.65 * billow) * _PointLightScatter * 0.22);
                            }
                        }

                        // Heavy Beer-Lambert optical absorption (swallows light & darkens the room!)
                        float stepOptical = dens * stepSize;
                        float stepAlpha = 1.0 - exp(-stepOptical);
                        accumLight += transmittance * sampleColor * stepAlpha;
                        transmittance *= (1.0 - stepAlpha);
                    }

                    t += stepSize;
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

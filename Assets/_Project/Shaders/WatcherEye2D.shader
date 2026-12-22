Shader "AllOfTheLights/WatcherEye2D"
{
    Properties
    {
        _ScleraTex ("Sclera & Eyelid (RGBA)", 2D) = "black" {}
        _IrisTex ("Iris & Pupil (RGBA)", 2D) = "black" {}
        _PupilOffset ("Pupil Offset (XY)", Vector) = (0, 0, 0, 0)
        _IrisScale ("Iris Scale", Range(0.5, 2.0)) = 1.28
        _Blink ("Blink (0=Open, 1=Closed)", Range(0, 1)) = 0
        _Alpha ("Opacity", Range(0, 1)) = 1
        _EmissionScale ("Brightness Scale", Range(0, 3)) = 1.05
        _Tint ("Tint", Color) = (0.94, 0.96, 1.0, 1.0)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent-5"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            Name "WatcherEye2DPass"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_ScleraTex);
            SAMPLER(sampler_ScleraTex);
            TEXTURE2D(_IrisTex);
            SAMPLER(sampler_IrisTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ScleraTex_ST;
                float4 _IrisTex_ST;
                float4 _PupilOffset;
                float _IrisScale;
                float _Blink;
                float _Alpha;
                float _EmissionScale;
                float4 _Tint;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            // Almond opening curve matching generate_watcher_2d.py exactly (v in [-1 top .. +1 bottom])
            void AlmondBounds(float u, float blink, out float yTop, out float yBot, out float hwMask)
            {
                float hw = 0.66;
                float t = clamp(u / hw, -1.0, 1.0);
                hwMask = smoothstep(hw + 0.02, hw - 0.03, abs(u));
                float profile = pow(max(0.0, 1.0 - pow(abs(t), 1.92)), 0.64);
                float skew = 1.0 + 0.09 * sin(t * 1.5707963);
                float cornerY = 0.048 * (t * t * t) - 0.020 * t;

                float openTop = -0.52 * profile * skew * 1.08 + cornerY;
                float openBot = +0.45 * profile * (2.0 - skew) * 1.02 + cornerY;
                // Eyelids meet just slightly below center when blinking/shut
                float meetY = lerp(0.04, 0.02, abs(t)) + cornerY * 0.5;
                float b = saturate(blink);
                b = b * b * (3.0 - 2.0 * b);
                yTop = lerp(openTop, meetY + 0.015, b);
                yBot = lerp(openBot, meetY - 0.015, b);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Flip V so v=-1 is top matching Python generator
                float2 uvTex = float2(IN.uv.x, IN.uv.y);
                float u = uvTex.x * 2.0 - 1.0;
                float v = (1.0 - uvTex.y) * 2.0 - 1.0;

                float yTop, yBot, hwMask;
                AlmondBounds(u, _Blink, yTop, yBot, hwMask);

                float openFullTop, openFullBot, fullHw;
                AlmondBounds(u, 0.0, openFullTop, openFullBot, fullHw);

                // Real-time blinking aperture mask (smooth upper/lower lid closing)
                float topEdge = smoothstep(-0.022, 0.032, v - yTop);
                float botEdge = smoothstep(-0.022, 0.032, yBot - v);
                float blinkOpen = topEdge * botEdge * hwMask;

                // Soft dark cast shadow from upper eyelid descending during blink
                float lidAO = lerp(0.22, 1.0, saturate((v - yTop) / 0.24));
                float botAO = lerp(0.68, 1.0, saturate((yBot - v) / 0.14));

                // Sample base sclera + wet lower waterline + subtle eyelid halo
                half4 sclera = SAMPLE_TEXTURE2D(_ScleraTex, sampler_ScleraTex, uvTex);

                // Sample iris/pupil shifted cleanly by dynamic tracking offset (2:1 aspect ratio quad!)
                float2 irisCenter = float2(0.5, 0.5) + _PupilOffset.xy * float2(0.11, 0.14);
                float2 irisUV = (uvTex - irisCenter) * float2(2.0 * _IrisScale, _IrisScale) + float2(0.5, 0.5);
                half4 iris = half4(0, 0, 0, 0);
                if (irisUV.x >= 0.0 && irisUV.x <= 1.0 && irisUV.y >= 0.0 && irisUV.y <= 1.0)
                {
                    iris = SAMPLE_TEXTURE2D(_IrisTex, sampler_IrisTex, irisUV);
                }

                // Composite iris strictly INSIDE open aperture
                float irisAlpha = iris.a * blinkOpen;
                half3 eyeRgb = lerp(sclera.rgb, iris.rgb, irisAlpha) * (lidAO * botAO);

                // When blinking shut, collapse sclera smoothly into pure void darkness while keeping a whisper-thin dark lid line
                float closedFade = 1.0 - smoothstep(0.58, 0.98, _Blink);
                float lidFade = lerp(sclera.a * closedFade, sclera.a, blinkOpen);

                // Hide pixels outside the moving blinking lids except a very soft feathered shadow halo
                float halo = sclera.a * (1.0 - saturate((v - openFullTop) * 0.0)) * 0.45 * closedFade;
                float outAlpha = max(blinkOpen * sclera.a, lerp(halo * 0.30, sclera.a * 0.65, closedFade) * saturate(1.0 - abs(v) * 0.9)) * _Alpha;
                // Keep pure black outer pixels feathering cleanly (zero hard square!)
                outAlpha = saturate(lerp(outAlpha, lidFade * _Alpha, 0.65));

                // Darken outer closed-eyelid region so shutting eyes melt invisibly into hallway darkness
                eyeRgb *= lerp(0.08, 1.0, blinkOpen);
                eyeRgb *= _Tint.rgb * _EmissionScale;

                // Subtle extra fade when nearly shut so zero residue lingers
                outAlpha *= lerp(0.0, 1.0, saturate((1.0 - _Blink) * 2.2));
                return half4(eyeRgb, outAlpha);
            }
            ENDHLSL
        }
    }
}

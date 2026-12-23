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
        _EmissionScale ("Brightness Scale", Range(0, 3)) = 0.88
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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_ScleraTex);
            SAMPLER(sampler_ScleraTex);
            TEXTURE2D(_IrisTex);
            SAMPLER(sampler_IrisTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ScleraTex_ST;
                float4 _IrisTex_ST;
                float _IrisScale;
                float4 _Tint;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(WatcherEyeProps)
                UNITY_DEFINE_INSTANCED_PROP(float4, _PupilOffset)
                UNITY_DEFINE_INSTANCED_PROP(float, _Blink)
                UNITY_DEFINE_INSTANCED_PROP(float, _Alpha)
                UNITY_DEFINE_INSTANCED_PROP(float, _EmissionScale)
            UNITY_INSTANCING_BUFFER_END(WatcherEyeProps)

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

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
                float meetY = lerp(0.04, 0.02, abs(t)) + cornerY * 0.5;
                float b = saturate(blink);
                b = b * b * (3.0 - 2.0 * b);
                yTop = lerp(openTop, meetY + 0.015, b);
                yBot = lerp(openBot, meetY - 0.015, b);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                float4 pupilOffset = UNITY_ACCESS_INSTANCED_PROP(WatcherEyeProps, _PupilOffset);
                float blink = UNITY_ACCESS_INSTANCED_PROP(WatcherEyeProps, _Blink);
                float alphaMul = UNITY_ACCESS_INSTANCED_PROP(WatcherEyeProps, _Alpha);
                float emissionScale = UNITY_ACCESS_INSTANCED_PROP(WatcherEyeProps, _EmissionScale);

                if (alphaMul <= 0.002) discard;

                float2 uvTex = float2(IN.uv.x, IN.uv.y);
                float u = uvTex.x * 2.0 - 1.0;
                float v = (1.0 - uvTex.y) * 2.0 - 1.0;

                float yTop, yBot, hwMask;
                AlmondBounds(u, blink, yTop, yBot, hwMask);

                float topEdge = smoothstep(-0.022, 0.032, v - yTop);
                float botEdge = smoothstep(-0.022, 0.032, yBot - v);
                float blinkOpen = topEdge * botEdge * hwMask;

                float lidAO = lerp(0.22, 1.0, saturate((v - yTop) / 0.24));
                float botAO = lerp(0.68, 1.0, saturate((yBot - v) / 0.14));

                half4 sclera = SAMPLE_TEXTURE2D(_ScleraTex, sampler_ScleraTex, uvTex);

                float2 irisCenter = float2(0.5, 0.5) + pupilOffset.xy * float2(0.19, 0.17);
                float2 irisUV = (uvTex - irisCenter) * float2(2.0 * _IrisScale, _IrisScale) + float2(0.5, 0.5);
                half4 iris = half4(0, 0, 0, 0);
                if (irisUV.x >= 0.0 && irisUV.x <= 1.0 && irisUV.y >= 0.0 && irisUV.y <= 1.0)
                {
                    iris = SAMPLE_TEXTURE2D(_IrisTex, sampler_IrisTex, irisUV);
                }

                float irisAlpha = iris.a * blinkOpen;
                half3 eyeRgb = lerp(sclera.rgb, iris.rgb, irisAlpha) * (lidAO * botAO);

                float closedFade = 1.0 - smoothstep(0.58, 0.98, blink);
                float lidFade = lerp(sclera.a * closedFade, sclera.a, blinkOpen);

                // Keep eye aperture crisp & visible all the way as eyelids slam shut together!
                float lidEdgeFade = saturate((1.0 - blink) * 5.0 + 0.08);
                float outAlpha = max(blinkOpen * sclera.a, sclera.a * 0.65 * closedFade * saturate(1.0 - abs(v) * 0.9)) * alphaMul;
                outAlpha = saturate(lerp(outAlpha, lidFade * sclera.a * alphaMul, 0.55));

                // Draw crisp dark closed-eyelid slit briefly when blink hits ~0.85..0.98 before disappearing
                float slitBand = smoothstep(0.055, 0.0, abs(v - lerp(0.04, 0.02, abs(clamp(u / 0.66, -1.0, 1.0))))) * smoothstep(0.66, 0.50, abs(u));
                eyeRgb *= lerp(0.10, 1.0, blinkOpen);
                eyeRgb *= _Tint.rgb * emissionScale;
                outAlpha = max(outAlpha, slitBand * smoothstep(0.60, 0.90, blink) * (1.0 - smoothstep(0.92, 1.0, blink)) * 0.72 * alphaMul);

                outAlpha *= saturate((1.0 - blink) * 4.2);
                return half4(eyeRgb, outAlpha);
            }
            ENDHLSL
        }
    }
}

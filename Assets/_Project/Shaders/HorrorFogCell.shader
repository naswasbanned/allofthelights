Shader "AllOfTheLights/HorrorFogCell"
{
    Properties
    {
        _BodyColor ("Fog Body Color", Color) = (0.26, 0.36, 0.39, 0.88)
        _EdgeColor ("Fog Edge Color", Color) = (0.46, 0.62, 0.64, 0.95)
        _NoiseScale ("Noise Scale", Range(0.2, 4.0)) = 1.15
        _DriftSpeed ("Drift Speed", Range(0.0, 2.0)) = 0.45
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
        }

        Pass
        {
            Name "HorrorFogCell"
            ZTest LEqual
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BodyColor;
                half4 _EdgeColor;
                half _NoiseScale;
                half _DriftSpeed;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _Fill)
            UNITY_INSTANCING_BUFFER_END(Props)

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
                float3 worldPos : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.uv = IN.uv;
                OUT.worldPos = posInputs.positionWS;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float fill = saturate(UNITY_ACCESS_INSTANCED_PROP(Props, _Fill));

                // Soft circular / organic fade toward quad edges
                float2 centered = IN.uv * 2.0 - 1.0;
                float radial = saturate(1.0 - dot(centered, centered) * 0.85);
                float verticalFade = saturate(1.0 - pow(IN.uv.y, 1.8));

                // Animated swirling smoke noise anchored in world space so adjacent cells blend smoothly
                float t = _Time.y * _DriftSpeed;
                float2 nCoord1 = (IN.worldPos.xz + IN.worldPos.y * 0.35) * _NoiseScale + float2(t * 0.7, -t * 0.45);
                float2 nCoord2 = (IN.worldPos.xz - IN.worldPos.y * 0.25) * (_NoiseScale * 1.9) + float2(-t * 0.55, t * 0.8);
                float n = ValueNoise(nCoord1) * 0.65 + ValueNoise(nCoord2) * 0.35;

                // Crisp eerie rim on advancing low-fill front vs dense cold body
                float frontFactor = saturate(1.0 - fill * 1.15);
                half3 col = lerp(_BodyColor.rgb, _EdgeColor.rgb, saturate(frontFactor * 0.85 + n * 0.45));

                float density = radial * (0.40 + 0.60 * verticalFade) * (0.45 + 0.70 * n) * fill;
                half alpha = saturate(density * _BodyColor.a * 0.46);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}

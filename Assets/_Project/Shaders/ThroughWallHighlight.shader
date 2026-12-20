Shader "AllOfTheLights/ThroughWallHighlight"
{
    Properties
    {
        _BaseColor ("Highlight Color", Color) = (0.28, 0.96, 0.65, 0.55)
        _RimPower ("Rim Power", Range(0.5, 6.0)) = 2.0
        _PulseSpeed ("Pulse Speed", Range(0.0, 10.0)) = 3.2
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Overlay"
        }

        Pass
        {
            Name "ThroughWallHighlight"
            ZTest Always
            ZWrite Off
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _RimPower;
                half _PulseSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceNormalizeViewDir(posInputs.positionWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 n = normalize(IN.normalWS);
                float3 v = normalize(IN.viewDirWS);
                float ndv = saturate(abs(dot(n, v)));
                float rim = pow(saturate(1.0 - ndv), _RimPower);
                float pulse = 0.72 + 0.28 * sin(_Time.y * _PulseSpeed);
                half alpha = saturate((0.18 + rim * 0.82) * _BaseColor.a * pulse);
                return half4(_BaseColor.rgb * (1.0 + rim * 0.5), alpha);
            }
            ENDHLSL
        }
    }
}

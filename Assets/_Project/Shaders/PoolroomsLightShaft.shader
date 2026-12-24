Shader "AllOfTheLights/PoolroomsLightShaft"
{
    Properties
    {
        _ShaftColor ("Warm Shaft Color", Color) = (1.0, 0.93, 0.76, 1.0)
        _Intensity ("Shaft Intensity", Range(0.0, 0.4)) = 0.085
        _FadePower ("Edge Softness Power", Range(0.5, 4.0)) = 2.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "VolumetricShaft"
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShaftColor;
                float _Intensity;
                float _FadePower;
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
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS;
                OUT.positionWS = p.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Soft longitudinal fade (bright near giant window uv.y=1, smoothly dissolves into air uv.y=0)
                float along = smoothstep(0.0, 0.45, IN.uv.y) * smoothstep(1.0, 0.78, IN.uv.y);
                // Soft lateral edge fade so zero hard quad border
                float across = sin(saturate(IN.uv.x) * 3.14159265);
                across = pow(saturate(across), _FadePower);

                // View-angle Fresnel fade: dissolves cleanly at grazing angles so rays NEVER show a hard quad edge!
                float3 viewDir = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                float ndotv = abs(dot(normalize(IN.normalWS), viewDir));
                float viewFade = pow(smoothstep(0.12, 0.75, ndotv), 1.4);

                // Subtle atmospheric air shimmer (zero strobe)
                float dust = 0.92 + 0.08 * sin(IN.uv.x * 8.0 + _Time.y * 0.18) * cos(IN.uv.y * 6.0 - _Time.y * 0.14);

                half3 col = _ShaftColor.rgb * (_Intensity * along * across * viewFade * dust);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

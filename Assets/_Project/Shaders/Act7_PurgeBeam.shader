Shader "AllOfTheLights/Act7_PurgeBeam"
{
    Properties
    {
        _CoreColor("Beam Core Color", Color) = (1.0, 0.995, 0.985, 1)
        _OuterColor("Beam Halo Color", Color) = (0.14, 0.62, 0.98, 1)
        _RimTint("Outer Refraction Edge Color", Color) = (0.05, 0.28, 0.62, 1)
        _BeamIntensity("Beam Intensity", Range(0, 4)) = 2.6
        _PulseSpeed("Vertical Flow Speed", Float) = 7.0
        _FresnelPower("Core Sharpness Power", Range(0.5, 6.0)) = 2.4
        _EndFade("Top/Bottom Soft Fade", Range(0.01, 0.35)) = 0.06
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "PurgeBeamForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _OuterColor;
                half4 _RimTint;
                half _BeamIntensity;
                float _PulseSpeed;
                half _FresnelPower;
                half _EndFade;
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
                float2 uv         : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS   = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv         = IN.uv;
                OUT.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 nWS = normalize(IN.normalWS);
                float3 vWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                half facing = saturate(abs(dot(nWS, vWS)));
                half coreMask = pow(facing, _FresnelPower);
                half haloMask = smoothstep(0.08, 0.72, facing);
                half rimMask  = saturate((1.0 - coreMask) * haloMask);

                // Downward streaming high-energy clinical plasma streaks (zero NaN!)
                float t = _Time.y * _PulseSpeed;
                float streakA = sin(IN.uv.x * 37.699 + sin(IN.uv.y * 8.0 + t) * 1.1) * 0.5 + 0.5;
                float streakB = sin(IN.uv.y * 26.0 + t * 2.4) * 0.5 + 0.5;
                half energy = lerp(0.82, 1.18, streakA * 0.65 + streakB * 0.35);

                half vFade = smoothstep(0.0, _EndFade, IN.uv.y) * smoothstep(1.0, 1.0 - _EndFade, IN.uv.y);
                half inten = clamp(_BeamIntensity, 0.0, 4.0);
                half onFactor = saturate(inten * 0.85);

                // Deep clinical refraction blue-cyan outer edge framing a blinding pure-white hot core
                // Reads crisply EVEN against a 100% pure-white Realm of The Light room!
                half3 outerCol = lerp(_RimTint.rgb, _OuterColor.rgb, saturate(facing * 1.4));
                half3 beamCol  = lerp(outerCol, _CoreColor.rgb * min(1.8, 0.9 + inten * 0.45), saturate(coreMask * 1.45));
                beamCol = clamp(beamCol * energy, half3(0,0,0), half3(2.8, 2.8, 2.8));

                half alpha = saturate((coreMask * 0.96 + rimMask * 0.78) * vFade * onFactor);
                return half4(beamCol, alpha);
            }
            ENDHLSL
        }
    }
}

Shader "AllOfTheLights/AbyssAtriumLiminal"
{
    Properties
    {
        _TopColor ("Horizon Ochre Color", Color) = (0.69, 0.65, 0.42, 1)
        _MidColor ("Mid Olive Color", Color) = (0.24, 0.23, 0.13, 1)
        _VoidColor ("Deep Void Color", Color) = (0.010, 0.010, 0.008, 1)
        _TopY ("Horizon Center Y", Float) = 1.6
        _BottomY ("Half Void Distance", Float) = 42.0
        _FadePower ("Depth Fade Power", Range(0.5, 4.0)) = 1.45
        _RoomSeed ("Bay Variation Strength", Range(0.0, 1.0)) = 0.42
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            Name "AbyssUnlit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor;
                float4 _MidColor;
                float4 _VoidColor;
                float _TopY;
                float _BottomY;
                float _FadePower;
                float _RoomSeed;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.posWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 n = normalize(IN.normalWS);

                // Symmetrical depth fade: fades identically DOWNWARD (-Y) AND UPWARD (+Y) from eye horizon into pitch void!
                float distFromHorizon = abs(IN.posWS.y - _TopY);
                float depthT = saturate(distFromHorizon / max(1.0, abs(_BottomY)));
                float curvedT = pow(depthT, _FadePower);

                // Two-stop liminal yellow-ochre -> murky olive -> pitch black void gradient
                float3 baseCol = depthT < 0.42
                    ? lerp(_TopColor.rgb, _MidColor.rgb, depthT / 0.42)
                    : lerp(_MidColor.rgb, _VoidColor.rgb, saturate((depthT - 0.42) / 0.58));

                // Subtle directional faux-GI separation matching the reference corner photo:
                // Balcony floor tops catch bounce light; soffit undersides sit dark;
                // Perpendicular X vs Z atrium walls separate sharply at the vertical corner!
                float faceShade = 0.72;
                if (n.y > 0.55)
                    faceShade = 1.14;
                else if (n.y < -0.55)
                    faceShade = 0.36;
                else if (abs(n.x) > abs(n.z))
                    faceShade = 0.88;
                else
                    faceShade = 0.56;

                // Subtle contact darkening inside each floor tier (just beneath slab soffit)
                float floorPhase = frac((IN.posWS.y + 100.0) / 3.0);
                float soffitAO = lerp(0.50, 1.05, smoothstep(0.0, 0.28, 1.0 - floorPhase));
                float slabLipDark = smoothstep(0.0, 0.08, floorPhase);

                // Deterministic per-tier, per-bay subtle room lighting variation (occasional lit ochre bay / dark abandoned bay)
                float bayY = floor((IN.posWS.y + 100.0) / 3.0);
                float bayXZ = floor((IN.posWS.x + IN.posWS.z + 100.0) / 1.85);
                float h = Hash21(float2(bayXZ, bayY));
                float bayBoost = 1.0;
                if (h > 0.90)
                    bayBoost = 1.0 + _RoomSeed * 1.15;
                else if (h < 0.16)
                    bayBoost = 1.0 - _RoomSeed * 0.65;

                // Fine matte plaster grain (no blocky texels up close!)
                float grain = Hash21(floor(IN.posWS.xz * 36.0 + IN.posWS.y * 36.0)) * 0.026 - 0.013;

                float3 col = baseCol * faceShade * lerp(0.72, 1.0, soffitAO) * lerp(0.76, 1.0, slabLipDark) * bayBoost;
                col += grain * (1.0 - depthT);

                // Final fade guarantee straight into pitch void near bottom
                col = lerp(col, _VoidColor.rgb, smoothstep(0.45, 0.94, curvedT));
                return half4(max(col, _VoidColor.rgb), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

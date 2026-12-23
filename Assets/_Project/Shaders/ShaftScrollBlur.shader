Shader "AllOfTheLights/ShaftScrollBlur"
{
    Properties
    {
        _StripA ("HD Strip A (Slices 0-7)", 2D) = "black" {}
        _StripB ("HD Strip B (Slices 8-15)", 2D) = "black" {}
        _ParallaxTex ("Parallax Depth Strip", 2D) = "black" {}
        _ScrollOffset ("Main Scroll Offset (0..1)", Float) = 0
        _ParallaxOffset ("Parallax Scroll Offset Y", Float) = 0
        _BlurAmount ("Vertical Motion Blur (0-1)", Range(0, 1)) = 0
        _ParallaxAmount ("Parallax Blend (0-1)", Range(0, 1)) = 0.22
        _Exposure ("Exposure Multiplier", Range(0, 2.5)) = 1.05
        _ContrastLimit ("Contrast Clamp (0-1)", Range(0, 1)) = 0.0
        _FadeBlack ("Fade To Black (0-1)", Range(0, 1)) = 0.0
        _StreakBoost ("Vertical Streak Stretch", Range(0, 1)) = 0.0
        _BaseTint ("Base Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 100
        Cull Back
        ZWrite On

        Pass
        {
            Name "ShaftScrollUnlitHD"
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
                float3 posOS : TEXCOORD1;
            };

            TEXTURE2D(_StripA);
            SAMPLER(sampler_StripA);
            TEXTURE2D(_StripB);
            SAMPLER(sampler_StripB);
            TEXTURE2D(_ParallaxTex);
            SAMPLER(sampler_ParallaxTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseTint;
                float _ScrollOffset;
                float _ParallaxOffset;
                float _BlurAmount;
                float _ParallaxAmount;
                float _Exposure;
                float _ContrastLimit;
                float _FadeBlack;
                float _StreakBoost;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.posOS = IN.positionOS.xyz;
                return OUT;
            }

            float3 SampleDualStrip(float u, float vGlobal01)
            {
                // vGlobal01 wrapped [0..1): top half [0.5..1.0) = StripA (Act4->3), bottom half [0..0.5) = StripB (Act2->1)
                float vg = frac(vGlobal01);
                if (vg >= 0.5)
                {
                    float va = (vg - 0.5) * 2.0;
                    return SAMPLE_TEXTURE2D(_StripA, sampler_StripA, float2(u, va)).rgb;
                }
                else
                {
                    float vb = vg * 2.0;
                    return SAMPLE_TEXTURE2D(_StripB, sampler_StripB, float2(u, vb)).rgb;
                }
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Crisp near-1:1 aspect framing across the wide shaft quad (NO heavy horizontal zoom pixelation!)
                float uBase = saturate(0.5 + (IN.uv.x - 0.5) * 1.65);

                // Show ~1.15 floors vertically across the 5.2m tall shaft so concrete doorway bands read physically!
                float sliceSpan = (1.15 / 16.0) * lerp(1.0, 2.0, _StreakBoost);
                float vBase = _ScrollOffset + (IN.uv.y - 0.5) * sliceSpan;

                // Silky continuous 33-tap vertical motion blur (ZERO discrete ghost copies of bright lights!)
                float spread = _BlurAmount * lerp(0.002, 0.024, _BlurAmount * _BlurAmount);
                float3 acc = 0.0;
                float wSum = 0.0;

                [unroll]
                for (int i = -16; i <= 16; i++)
                {
                    float fi = i / 16.0;
                    float w = exp(-fi * fi * 2.1);
                    acc += SampleDualStrip(uBase, vBase + fi * spread) * w;
                    wSum += w;
                }
                float3 mainCol = acc / max(wSum, 1e-4);

                // Subtle slower atmospheric parallax layer giving depth behind concrete doorways
                float2 pUv = float2(saturate(IN.uv.x), frac(_ParallaxOffset + (IN.uv.y - 0.5) * 0.25));
                float3 pCol = SAMPLE_TEXTURE2D(_ParallaxTex, sampler_ParallaxTex, pUv).rgb;
                float3 col = mainCol + pCol * (_ParallaxAmount * (0.28 + 0.72 * _BlurAmount));

                // Physical dark shaft depth occlusion: deeper shadows near top/bottom lintel & left/right jambs
                float vVig = smoothstep(0.0, 0.16, IN.uv.y) * smoothstep(1.0, 0.84, IN.uv.y);
                float hVig = smoothstep(0.0, 0.18, IN.uv.x) * smoothstep(1.0, 0.82, IN.uv.x);
                float shaftFog = lerp(0.32, 1.0, vVig * hVig);
                // Cool dark elevator-shaft haze tinting deep distance slightly so it feels recessed, never flat!
                float3 shaftAir = float3(0.025, 0.030, 0.038);
                col = lerp(shaftAir, col * _Exposure * _BaseTint.rgb, shaftFog * 0.92 + 0.08);

                // Subtle steel floor-slab divider shadow line moving synchronously with slice index
                float fracSlice = frac(vBase * 16.0);
                float slabEdge = smoothstep(0.0, 0.045, fracSlice) * smoothstep(1.0, 0.955, fracSlice);
                float slabMask = lerp(1.0, lerp(0.18, 1.0, slabEdge), 1.0 - _BlurAmount * 0.82);
                col *= slabMask;

                // Clamp contrast & peak luminance (zero harsh flash or pure white!)
                float avgLum = dot(col, float3(0.2126, 0.7152, 0.0722));
                float3 compressed = lerp(col, float3(avgLum, avgLum, avgLum) * 0.85 + 0.05, _ContrastLimit * 0.65);
                col = min(compressed, float3(0.90, 0.89, 0.86));

                // Fade to pitch-black shaft void during final drop
                col *= saturate(1.0 - _FadeBlack);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

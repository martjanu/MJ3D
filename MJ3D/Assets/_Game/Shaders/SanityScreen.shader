// Chapter IV sanity: a full-screen pass after post-processing (URP Full Screen Pass renderer feature).
// _SanityDark: the dark closes in (by distance from the hero: far things go black first, then the frame edges).
// _SanityWarp: everything flows — slow liquid ripples, a breathing zoom and a faint double image (no camera spin).
// _SanityBlur: a broken mind — heavy blur. All 0 = the picture untouched.
Shader "Ashvale/SanityScreen"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off
        Pass
        {
            Name "Sanity"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float _SanityDark, _SanityWarp, _SanityBlur, _SanityNear, _SanityFar, _SanityClock;
            float4 _SanityHero;   // xyz: the hero's position (distances are measured from there, not from the camera)

            half3 Sample(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb; }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float t = _SanityClock;
                float warp = _SanityWarp;
                if (warp > 0.001)
                {
                    float2 w;
                    w.x = sin(uv.y * 8.0 + t * 1.6) + 0.55 * sin(uv.y * 21.0 - t * 2.2 + uv.x * 5.0) + 0.3 * sin((uv.x + uv.y) * 13.0 + t * 0.9);
                    w.y = sin(uv.x * 7.0 - t * 1.25) + 0.55 * sin(uv.x * 18.0 + t * 2.7 + uv.y * 4.0) + 0.3 * sin((uv.x - uv.y) * 11.0 - t * 1.1);
                    uv += w * 0.0055 * warp;
                    float2 c = uv - 0.5;
                    uv = 0.5 + c * (1.0 - 0.016 * warp * (0.5 + 0.5 * sin(t * 0.8)));
                }
                half3 col = Sample(uv);
                if (warp > 0.001)
                {
                    float2 off = float2(sin(t * 0.7), cos(t * 0.53)) * 0.008 * warp;
                    col = lerp(col, Sample(uv + off), 0.38 * warp);
                }
                float blur = _SanityBlur;
                if (blur > 0.001)
                {
                    half3 acc = col;
                    float r = 0.0065 * blur;
                    [unroll] for (int k = 0; k < 12; k++)
                    {
                        float a = k * 0.5235988 + t * 0.3;
                        float2 o = float2(cos(a), sin(a)) * r;
                        acc += Sample(uv + o);
                        acc += Sample(uv + o * 2.3);
                    }
                    col = lerp(col, acc / 25.0, saturate(blur));
                }
                float dark = _SanityDark;
                if (dark > 0.001)
                {
                    float raw = SampleSceneDepth(uv);
                    float3 wpos = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                    float dist = length(wpos.xz - _SanityHero.xz);
                    float far = saturate((dist - _SanityNear) / max(0.01, _SanityFar - _SanityNear));
                    float2 c = uv - 0.5;
                    c.x *= _ScreenParams.x / _ScreenParams.y;
                    float edge = saturate((length(c) - (0.66 - 0.3 * dark)) / 0.32);
                    float k = saturate(max(far * far * (3.0 - 2.0 * far), edge)) * dark;
                    col *= 1.0 - k;
                }
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}

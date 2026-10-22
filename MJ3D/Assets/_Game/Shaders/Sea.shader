// Ashvale's sea: a transparent URP surface that moves. Rolling swell (vertex), a finer chop drawn into the normals,
// sun glints, a pale fresnel sheen and foam on the crests. _Flow slides the whole pattern past (a ship under way).
Shader "Ashvale/Sea"
{
    Properties
    {
        _DeepColor ("Deep", Color) = (0.05, 0.16, 0.21, 0.9)
        _CrestColor ("Crest", Color) = (0.15, 0.33, 0.37, 0.9)
        _FoamColor ("Foam", Color) = (0.78, 0.86, 0.88, 1)
        _SheenColor ("Sheen", Color) = (0.55, 0.65, 0.72, 1)
        _WaveHeight ("Swell Height (m)", Float) = 0.22
        _WaveLength ("Swell Length (m)", Float) = 14
        _ChopScale ("Chop Scale", Float) = 0.55
        _Speed ("Speed", Float) = 1
        _Flow ("Flow (x, z) m/s", Vector) = (0, 0, 0, 0)
        _Gloss ("Gloss", Range(0, 1)) = 0.9
        _Foam ("Foam", Range(0, 1)) = 0.4
        _Alpha ("Alpha", Range(0, 1)) = 0.9
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "SeaForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor, _CrestColor, _FoamColor, _SheenColor;
                float _WaveHeight, _WaveLength, _ChopScale, _Speed, _Gloss, _Foam, _Alpha;
                float4 _Flow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float swell : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            // one directional wave: height and its slope (d/dx, d/dz)
            float3 Wave(float2 p, float2 dir, float len, float amp, float t)
            {
                float k = 6.2831853 / len;
                float c = sqrt(9.8 / k);   // deep-water speed
                float ph = k * (dot(dir, p) - c * t);
                float s, co; sincos(ph, s, co);
                return float3(amp * s, amp * k * co * dir.x, amp * k * co * dir.y);
            }

            float2 Moving(float2 xz) { return xz - _Flow.xy * _Time.y; }

            float3 Swell(float2 p, float t)
            {
                float L = max(1.0, _WaveLength), A = _WaveHeight;
                float3 h = Wave(p, normalize(float2(1.0, 0.35)), L, A, t);
                h += Wave(p, normalize(float2(-0.4, 1.0)), L * 0.63, A * 0.55, t);
                h += Wave(p, normalize(float2(0.8, -0.6)), L * 0.41, A * 0.3, t);
                return h;
            }

            float3 Chop(float2 p, float t)
            {
                float s = max(0.05, _ChopScale);
                float3 h = Wave(p, normalize(float2(0.9, 0.45)), 3.1 * s, 0.05 * s, t);
                h += Wave(p, normalize(float2(-0.7, 0.7)), 2.3 * s, 0.04 * s, t * 1.1);
                h += Wave(p, normalize(float2(0.2, -1.0)), 1.6 * s, 0.03 * s, t * 1.2);
                h += Wave(p, normalize(float2(-1.0, -0.2)), 1.1 * s, 0.02 * s, t * 1.3);
                return h;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y * _Speed;
                float3 sw = Swell(Moving(ws.xz), t);
                ws.y += sw.x;
                o.positionWS = ws;
                o.swell = sw.x / max(0.001, _WaveHeight);
                o.positionCS = TransformWorldToHClip(ws);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 p = Moving(i.positionWS.xz);
                float3 sw = Swell(p, t);
                float3 ch = Chop(p, t);
                float3 n = normalize(float3(-(sw.y + ch.y), 1.0, -(sw.z + ch.z)));
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));

                Light sun = GetMainLight();
                half3 amb = SampleSH(n);
                half ndl = saturate(dot(n, sun.direction));
                float3 h = normalize(sun.direction + v);
                half spec = pow(saturate(dot(n, h)), lerp(16.0, 512.0, _Gloss)) * _Gloss * 3.0;
                half fres = pow(1.0 - saturate(dot(n, v)), 4.0);

                float crest = saturate(i.swell * 0.5 + 0.5);
                half3 water = lerp(_DeepColor.rgb, _CrestColor.rgb, crest * 0.8 + ch.x * 4.0);
                half3 lit = water * (amb * 1.6 + sun.color * ndl * 0.55);
                lit += sun.color * spec;
                lit += _SheenColor.rgb * amb * fres * 1.2;

                // foam: broken white where the swell peaks and the chop agrees
                float f = smoothstep(1.0 - _Foam * 0.3, 1.0, crest) * smoothstep(0.004, 0.035, ch.x) * 0.85;
                lit = lerp(lit, _FoamColor.rgb * (amb * 1.4 + sun.color * 0.6), f);

                half a = saturate(_Alpha + fres * 0.08 + f * 0.3);
                lit = MixFog(lit, i.fog);
                return half4(lit, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

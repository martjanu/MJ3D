// Ashvale's sky (2026-11-01): three Poly Haven pure-sky HDRIs (CC0) — the chapter's day, the dawn or dusk, the night —
// blended by the clock (World.SkyDome), tinted and dimmed for clouds and the black hours, and faded into the fog's
// colour at the horizon so the land's fog meets the sky without a seam.
Shader "Ashvale/Sky Blend"
{
    Properties
    {
        [NoScaleOffset] _Day ("Day", Cube) = "grey" {}
        [NoScaleOffset] _Dusk ("Dawn / dusk", Cube) = "grey" {}
        [NoScaleOffset] _Night ("Night", Cube) = "black" {}
        _Weights ("Weights (day, dusk, night)", Vector) = (1, 0, 0, 0)
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _NightTint ("Night tint", Color) = (0.55, 0.65, 1, 1)
        _Exposure ("Exposure", Range(0, 4)) = 1
        _Rotation ("Rotation", Range(0, 360)) = 0
        _Horizon ("Horizon (the fog's colour)", Color) = (0.6, 0.7, 0.8, 1)
        _Band ("Horizon band", Range(0.01, 1)) = 0.12
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            samplerCUBE _Day, _Dusk, _Night;
            half4 _Day_HDR, _Dusk_HDR, _Night_HDR;
            float4 _Weights;
            half4 _Tint, _NightTint, _Horizon;
            half _Exposure, _Band;
            float _Rotation;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; float3 view : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float a = _Rotation * UNITY_PI / 180.0, s = sin(a), c = cos(a);
                float3 p = v.vertex.xyz;
                o.dir = float3(c * p.x - s * p.z, p.y, s * p.x + c * p.z);
                o.view = p;
                o.pos = UnityObjectToClipPos(v.vertex);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 d = DecodeHDR(texCUBE(_Day, i.dir), _Day_HDR);
                half3 k = DecodeHDR(texCUBE(_Dusk, i.dir), _Dusk_HDR);
                half3 n = DecodeHDR(texCUBE(_Night, i.dir), _Night_HDR);
                half3 col = (d * _Weights.x + k * _Weights.y + n * _NightTint.rgb * _Weights.z) * _Tint.rgb * _Exposure;
                float y = normalize(i.view).y;
                col = lerp(_Horizon.rgb, col, smoothstep(0.0, 1.0, saturate(y / _Band)));
                return half4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}

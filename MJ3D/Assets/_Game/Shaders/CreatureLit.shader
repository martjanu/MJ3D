// URP Lit for the creatures (Blender metaball / skin builds with no UVs): the surface detail (fur, chitin, stone, scales,
// hide) is projected from the model's own space on three axes (triplanar), so it sticks to the creature as it moves.
// The same inputs and passes as "Universal Render Pipeline/Lit" (shadows, fog, depth), with three of them used differently:
//   _BaseMap      the detail albedo (grey around 0.5; multiplies _BaseColor ×2, so the authored colour stays its mean)
//   _BaseMap_ST.x tiles per model unit
//   _OcclusionStrength how strong the albedo detail is; _BumpMap / _BumpScale the detail normal.
// The textures come from Editor/CreatureTextureBaker; the materials from Editor/CreatureSkins.
Shader "Ashvale/Creature Lit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Detail albedo (grey)", 2D) = "grey" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        _Smoothness ("Smoothness", Range(0, 1)) = 0.3
        _Metallic ("Metallic", Range(0, 1)) = 0
        _SpecColor ("Specular", Color) = (0.2, 0.2, 0.2)
        [Normal] _BumpMap ("Detail normal", 2D) = "bump" {}
        _BumpScale ("Normal strength", Float) = 1
        _OcclusionStrength ("Albedo detail strength", Range(0, 1)) = 1
        _EmissionColor ("Emission", Color) = (0, 0, 0)
        _Parallax ("Height Scale", Range(0.005, 0.08)) = 0.005
        [HideInInspector] _Surface ("__surface", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex CreatureVertex
            #pragma fragment CreatureFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct CreatureAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct CreatureVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                half3 normalOS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half3 vertexLight : TEXCOORD4;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CreatureVaryings CreatureVertex(CreatureAttributes input)
            {
                CreatureVaryings o = (CreatureVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.positionOS = input.positionOS.xyz;
                o.normalOS = input.normalOS;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                o.vertexLight = VertexLighting(p.positionWS, TransformObjectToWorldNormal(input.normalOS));
                #endif
                return o;
            }

            half4 CreatureFragment(CreatureVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // triplanar in the model's own space: each axis projects the tile, weighted by how much the surface faces it
                half3 n = normalize(input.normalOS);
                half3 w = pow(abs(n), 4);
                w /= max(dot(w, 1), 1e-4);
                float tiles = _BaseMap_ST.x;
                float2 uvX = input.positionOS.zy * tiles, uvY = input.positionOS.xz * tiles, uvZ = input.positionOS.xy * tiles;
                half detail = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvX).r * w.x
                            + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvY).r * w.y
                            + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvZ).r * w.z;
                // the normals: whiteout blend of the three tangent-space samples onto the model's normal
                half3 tX = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvX), _BumpScale);
                half3 tY = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvY), _BumpScale);
                half3 tZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvZ), _BumpScale);
                tX = half3(tX.xy + n.zy, abs(tX.z) * n.x);
                tY = half3(tY.xy + n.xz, abs(tY.z) * n.y);
                tZ = half3(tZ.xy + n.xy, abs(tZ.z) * n.z);
                half3 nOS = normalize(tX.zyx * w.x + tY.xzy * w.y + tZ.xyz * w.z);

                SurfaceData s = (SurfaceData)0;
                s.albedo = _BaseColor.rgb * lerp(1.0h, detail * 2.0h, _OcclusionStrength);
                s.alpha = 1.0h;
                s.metallic = _Metallic;
                s.specular = half3(0.0h, 0.0h, 0.0h);
                // the crevices of the detail are a little less shiny than the ridges
                s.smoothness = _Smoothness * saturate(0.55h + detail);
                s.normalTS = half3(0.0h, 0.0h, 1.0h);
                s.occlusion = 1.0h;
                s.emission = _EmissionColor.rgb;

                InputData d = (InputData)0;
                d.positionWS = input.positionWS;
                d.positionCS = input.positionCS;
                d.normalWS = NormalizeNormalPerPixel(TransformObjectToWorldNormal(nOS));
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                d.shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                d.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #else
                d.shadowCoord = float4(0, 0, 0, 0);
                #endif
                d.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                d.vertexLighting = input.vertexLight;
                #endif
                d.bakedGI = SampleSH(d.normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                d.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(d, s);
                color.rgb = MixFog(color.rgb, d.fogCoord);
                color.a = 1.0h;
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}

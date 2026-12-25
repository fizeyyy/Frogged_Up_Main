// A soap bubble: clear in the middle, coloured at the rim. Drawn instanced.
Shader "Frogged Up/Bubble"
{
    Properties { _Color ("Color", Color) = (0.6, 0.9, 1, 1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 normal : TEXCOORD0;
                half3 view : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = TransformObjectToWorld(input.position);
                output.position = TransformWorldToHClip(world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.view = GetWorldSpaceNormalizeViewDir(world);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                half facing = saturate(dot(normal, normalize(input.view)));
                half rim = smoothstep(0.62, 0.15, facing);
                half shine = smoothstep(0.985, 0.992, dot(normal, normalize(half3(-0.45, 0.75, -0.2))));
                half3 color = lerp(_Color.rgb, half3(1, 1, 1), max(shine, rim * 0.25));
                return half4(color, max(lerp(0.1, 0.85, rim), shine * 0.75));
            }
            ENDHLSL
        }
    }
}

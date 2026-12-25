// A flat wave that runs outwards to the edge of a quad and fades.
Shader "Frogged Up/Ground Ring"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.6, 0.2, 1)
        _Progress ("Progress", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Progress;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vertex(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.uv = uv * 2 - 1;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float distance = length(input.uv);
                float front = 1 - pow(1 - saturate(_Progress * 1.6), 3);
                float inside = 1 - smoothstep(front - 0.03, front, distance);
                float edge = smoothstep(front - 0.2, front - 0.06, distance);
                float fade = 1 - smoothstep(0.4, 1, _Progress);
                half3 color = lerp(_Color.rgb, half3(1, 1, 1), edge * 0.6);
                return half4(color, inside * lerp(0.42, 0.95, edge) * fade * _Color.a);
            }
            ENDHLSL
        }
    }
}

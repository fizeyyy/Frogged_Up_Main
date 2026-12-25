// The arc of a sword swing. _Progress sweeps a bright edge along u and then fades everything out.
Shader "Frogged Up/Slash"
{
    Properties
    {
        _Color ("Color", Color) = (0.75, 0.95, 1, 1)
        _Progress ("Progress", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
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
                output.uv = uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // The edge crosses the arc in the first half; the tail follows it.
                float head = saturate(_Progress * 2.2) * 1.05;
                float swept = step(input.uv.x, head);
                float tail = smoothstep(head - 0.95, head, input.uv.x);
                // A crescent: thin at both ends, thick in the middle.
                float inner = 1 - sin(input.uv.x * PI) * 0.95;
                float shape = smoothstep(inner, inner + 0.25, input.uv.y);
                float bright = smoothstep(0.78, 0.9, input.uv.y);
                float fade = 1 - smoothstep(0.45, 1, _Progress);
                half3 color = lerp(_Color.rgb, half3(1, 1, 1), bright);
                return half4(color, swept * shape * lerp(0.35, 1, tail) * lerp(0.6, 1, bright) * fade * _Color.a);
            }
            ENDHLSL
        }
    }
}

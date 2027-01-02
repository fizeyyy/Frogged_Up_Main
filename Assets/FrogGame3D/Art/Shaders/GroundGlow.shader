// A soft light on the ground around the feet, for the highest ranks of the main frog. Drawn on a quad.
Shader "Frogged Up/Ground Glow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.3, 0.8, 1, 1)
        _PulseSpeed ("Pulse Speed", Float) = 2.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-31" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _PulseSpeed;
            CBUFFER_END

            struct Attributes
            {
                float3 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position);
                output.uv = input.uv * 2 - 1;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half away = saturate(1 - length(input.uv));
                half ring = smoothstep(0.12, 0, abs(away - 0.3)) * 0.35;
                return half4(_Color.rgb * (away * away + ring) * (0.85 + 0.15 * sin(_Time.y * _PulseSpeed)), 0);
            }
            ENDHLSL
        }
    }
}

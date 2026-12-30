// Danger area on the ground: a circle or a strip that fills up until the hit.
Shader "Frogged Up/Telegraph"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.2, 0.15, 1)
        _Progress ("Progress", Range(0, 1)) = 0.5
        _Strip ("Strip (0 = circle)", Float) = 0
        _Aspect ("Length / Width", Float) = 1
        _Inner ("Safe middle of a circle", Range(0, 1)) = 0
        _Cone ("Part of a circle", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-20" }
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
                float _Progress, _Strip, _Aspect, _Inner, _Cone;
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
                float2 centered = input.uv * 2 - 1;
                // Distance to the edge, where 0 is the edge and 1 is half the width.
                float radius = length(centered);
                float circle = min(1 - radius, _Inner > 0 ? radius - _Inner : 1);
                // How far it is to the straight sides of a slice.
                float side = _Cone * PI - abs(atan2(centered.x, centered.y));
                circle = min(circle, _Cone < 1 ? (abs(side) < HALF_PI ? sin(side) : sign(side)) * radius : 1);
                float strip = min(1 - abs(centered.x), (1 - abs(centered.y)) * _Aspect);
                float inside = lerp(circle, strip, _Strip);
                float position = lerp((radius - _Inner) / (1 - _Inner), input.uv.y, _Strip);
                float filled = step(position, _Progress);
                float edge = 1 - smoothstep(0.05, 0.09, inside);
                float alpha = max(lerp(0.4, 0.72, filled), edge * 0.95) * step(0, inside);
                return half4(lerp(_Color.rgb, half3(1, 0.9, 0.8), edge * 0.35), alpha * _Color.a);
            }
            ENDHLSL
        }
    }
}

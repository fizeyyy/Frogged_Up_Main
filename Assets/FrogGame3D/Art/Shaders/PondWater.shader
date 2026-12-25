// Shallow cartoon water with slowly moving light lines, darker beyond the shore. Made from sine waves only, for phones.
Shader "Frogged Up/Pond Water"
{
    Properties
    {
        _ShallowColor ("Shallow", Color) = (0.45, 0.8, 0.74, 1)
        _DeepColor ("Deep", Color) = (0.13, 0.42, 0.5, 1)
        _LineColor ("Light Lines", Color) = (0.72, 0.95, 0.88, 1)
        _ShadeColor ("Shadow Tint", Color) = (0.55, 0.62, 0.8, 1)
        _Radius ("Shore Radius", Float) = 32
        _Fade ("Shore Width", Float) = 5
        _Scale ("Line Scale", Float) = 0.55
        _Speed ("Line Speed", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor, _LineColor, _ShadeColor;
                float _Radius, _Fade, _Scale, _Speed;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            Varyings Vertex(float3 position : POSITION)
            {
                Varyings output;
                output.world = TransformObjectToWorld(position);
                output.position = TransformWorldToHClip(output.world);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.world.xz * _Scale;
                float time = _Time.y * _Speed;
                // Each wave bends the next one, which turns stripes into a loose net.
                p += float2(sin(p.y * 1.7 + time), cos(p.x * 1.5 - time * 0.8)) * 0.7;
                p += float2(sin(p.y * 2.3 - time * 0.6), cos(p.x * 2.1 + time * 0.7)) * 0.35;
                float net = abs(sin(p.x * 1.6) * cos(p.y * 1.6));
                half lines = 1 - smoothstep(0.02, 0.09, net);

                float shore = smoothstep(_Radius - _Fade * 0.3, _Radius + _Fade, length(input.world.xz));
                half3 color = lerp(_ShallowColor.rgb, _DeepColor.rgb, shore);
                color = lerp(color, _LineColor.rgb, lines * 0.35 * (1 - shore * 0.8));
                half shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(input.world));
                return half4(color * lerp(_ShadeColor.rgb, half3(1, 1, 1), shadow), 1);
            }
            ENDHLSL
        }
    }
}

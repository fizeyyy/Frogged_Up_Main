// Soft painted shading like a hand-coloured figure, coloured by the mesh's vertices. The outline is a thin, darker version of the same colour.
// Vertex alpha below 1 marks wings: the lower it is, the further the vertex flaps.
Shader "Frogged Up/Toon Character"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _ShadeColor ("Shade Tint", Color) = (0.5, 0.47, 0.66, 1)
        _OutlineColor ("Outline (multiplies the colour)", Color) = (0.3, 0.26, 0.36, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.1)) = 0.012
        _FlashColor ("Flash (alpha = strength)", Color) = (1, 1, 1, 0)
        _StateColor ("State Tint (alpha = strength)", Color) = (1, 1, 1, 0)
        _FlapScale ("Flap Scale", Float) = 1
        _FlapSpeed ("Flap Speed", Float) = 55
        _FlapHeight ("Flap Height", Float) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _ShadeColor, _OutlineColor, _FlashColor, _StateColor;
            float _FlapScale, _OutlineWidth, _FlapSpeed, _FlapHeight;
        CBUFFER_END

        struct Attributes
        {
            float3 position : POSITION;
            float3 normal : NORMAL;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float3 Flap(float3 position, half mask)
        {
            // Neighbouring bugs flap out of step.
            float offset = dot(UNITY_MATRIX_M._m03_m23, float2(0.9, 1.3));
            position.y += sin(_Time.y * _FlapSpeed + offset) * (1 - mask) * _FlapHeight * _FlapScale;
            return position;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 color : TEXCOORD2;
                half height : TEXCOORD3;
            };

            Varyings Vertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.world = TransformObjectToWorld(Flap(input.position, input.color.a));
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.color = input.color.rgb;
                output.height = output.world.y;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                Light light = GetMainLight(TransformWorldToShadowCoord(input.world));
                half3 view = GetWorldSpaceNormalizeViewDir(input.world);
                // The light wraps around the shape, so there is no hard edge between light and shade.
                half lit = smoothstep(-0.45, 0.75, dot(normal, light.direction)) * lerp(0.35, 1, light.shadowAttenuation);
                half3 color = input.color * _BaseColor.rgb;
                // Keeps light and dark parts apart, so eyes stay visible on a gold or frozen bug.
                half brightness = dot(color, half3(0.3, 0.6, 0.1));
                color = lerp(color, _StateColor.rgb * (0.35 + brightness * 1.1), _StateColor.a);
                color *= lerp(_ShadeColor.rgb, half3(1.1, 1.07, 1), lit);
                // Darker towards the feet, brighter where a surface looks up.
                color *= lerp(0.78, 1, saturate(input.height * 1.6)) * (0.95 + 0.1 * normal.y);
                half3 halfway = normalize(light.direction + view);
                color += pow(saturate(dot(normal, halfway)), 24) * 0.12;
                color += pow(1 - saturate(dot(normal, view)), 3) * saturate(normal.y + 0.3) * half3(0.16, 0.17, 0.12);
                return half4(lerp(color, _FlashColor.rgb, _FlashColor.a), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 color : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = TransformObjectToWorld(Flap(input.position, input.color.a));
                Varyings output;
                output.position = TransformWorldToHClip(world + TransformObjectToWorldNormal(input.normal) * _OutlineWidth);
                half3 color = lerp(input.color.rgb * _BaseColor.rgb, _StateColor.rgb * 0.6, _StateColor.a);
                output.color = lerp(color * _OutlineColor.rgb, _FlashColor.rgb, _FlashColor.a);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target { return half4(input.color, 1); }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            float4 Vertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = TransformObjectToWorld(Flap(input.position, input.color.a));
                float4 clip = TransformWorldToHClip(ApplyShadowBias(world, TransformObjectToWorldNormal(input.normal), _LightDirection));
                return ApplyShadowClamping(clip);
            }

            half4 Fragment() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}

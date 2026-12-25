// The painted garden floor: a chequered lawn with a few stone slabs, round ponds with a stone rim, and dark earth
// under the hedges. Drawn without textures; ponds are placed with the _Pond vectors (x, z, radius).
Shader "Frogged Up/Garden Ground"
{
    Properties
    {
        _GrassA ("Grass, dark tiles", Color) = (0.54, 0.67, 0.29, 1)
        _GrassB ("Grass, light tiles", Color) = (0.62, 0.74, 0.33, 1)
        _GrassSun ("Sunny Grass", Color) = (0.76, 0.8, 0.4, 1)
        _Stone ("Stone", Color) = (0.68, 0.72, 0.6, 1)
        _Earth ("Earth beyond", Color) = (0.07, 0.12, 0.14, 1)
        _Water ("Water", Color) = (0.24, 0.55, 0.66, 1)
        _WaterDeep ("Water, deep", Color) = (0.13, 0.36, 0.5, 1)
        _ShadeColor ("Shadow Tint", Color) = (0.42, 0.55, 0.55, 1)
        _Tile ("Tile Size", Float) = 2
        _Radius ("Lawn Radius", Float) = 33
        _Slabs ("Share of Slabs", Range(0, 0.4)) = 0.07
        _Pond0 ("Pond 1", Vector) = (0, 0, 0, 0)
        _Pond1 ("Pond 2", Vector) = (0, 0, 0, 0)
        _Pond2 ("Pond 3", Vector) = (0, 0, 0, 0)
        _Pond3 ("Pond 4", Vector) = (0, 0, 0, 0)
        _Pond4 ("Pond 5", Vector) = (0, 0, 0, 0)
        _Pond5 ("Pond 6", Vector) = (0, 0, 0, 0)
        _Pond6 ("Pond 7", Vector) = (0, 0, 0, 0)
        _Pond7 ("Pond 8", Vector) = (0, 0, 0, 0)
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
                half4 _GrassA, _GrassB, _GrassSun, _Stone, _Earth, _Water, _WaterDeep, _ShadeColor;
                float4 _Pond0, _Pond1, _Pond2, _Pond3, _Pond4, _Pond5, _Pond6, _Pond7;
                float _Tile, _Radius, _Slabs;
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

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x), lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }

            // Distance to the shore of the nearest pond, negative in the water. An unused pond needs a negative radius.
            float PondDistance(float2 p)
            {
                float a = min(length(p - _Pond0.xy) - _Pond0.z, length(p - _Pond1.xy) - _Pond1.z);
                float b = min(length(p - _Pond2.xy) - _Pond2.z, length(p - _Pond3.xy) - _Pond3.z);
                float c = min(length(p - _Pond4.xy) - _Pond4.z, length(p - _Pond5.xy) - _Pond5.z);
                float d = min(length(p - _Pond6.xy) - _Pond6.z, length(p - _Pond7.xy) - _Pond7.z);
                return min(min(a, b), min(c, d));
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.world.xz;
                float rough = Noise(p * 5) - 0.5, patches = Noise(p * float2(0.22, 0.3)), strokes = Noise(p * float2(1.1, 3.6) + 7) - 0.5;

                // Tiles with frayed edges.
                float2 frayed = (p + float2(rough, Noise(p * 5 + 31) - 0.5) * 0.2) / _Tile;
                float2 cell = floor(frayed), inside = abs(frac(frayed) - 0.5);
                float checker = frac((cell.x + cell.y) * 0.5) * 2;
                half3 color = lerp(_GrassA.rgb, _GrassB.rgb, checker) * (0.94 + 0.12 * Hash(cell + 3));
                color = lerp(color, _GrassSun.rgb, smoothstep(0.5, 0.95, patches) * 0.45);
                color *= 1 + strokes * 0.13;

                // Some tiles are worn stone slabs with moss on them.
                float edge = max(inside.x, inside.y);
                float slab = step(Hash(cell + 17), _Slabs) * (1 - smoothstep(0.44, 0.46, edge));
                half3 stone = _Stone.rgb * (0.9 + 0.2 * Hash(cell + 5) + strokes * 0.12);
                stone = lerp(stone, stone * 1.12, smoothstep(0.36, 0.4, frac(frayed.y) - 0.5));
                stone = lerp(stone, _GrassA.rgb, smoothstep(0.62, 0.7, Noise(p * 1.3 + 50)) * 0.75);
                color = lerp(color, stone, slab);
                // Joints of a slab are a little darker.
                color *= 1 - step(Hash(cell + 17), _Slabs) * smoothstep(0.44, 0.46, edge) * 0.22;

                // Ponds: a ring of flat stones around the water.
                float shore = PondDistance(p + rough * 0.12);
                if (shore < 0.7)
                {
                    float2 block = p * 1.15 + float2(0, floor(p.x * 1.15) * 0.5);
                    float2 joint = abs(frac(block + rough * 0.12) - 0.5);
                    half3 rim = _Stone.rgb * (0.86 + 0.26 * Hash(floor(block))) * (1 - 0.35 * smoothstep(0.42, 0.47, max(joint.x, joint.y)));
                    float2 q = p * 0.8;
                    q += float2(sin(q.y * 1.7 + _Time.y * 0.5), cos(q.x * 1.5 - _Time.y * 0.4)) * 0.7;
                    half glints = 1 - smoothstep(0.02, 0.1, abs(sin(q.x * 1.6) * cos(q.y * 1.6)));
                    half3 water = lerp(_Water.rgb, _WaterDeep.rgb, smoothstep(-0.2, -1.8, shore)) + glints * 0.1;
                    // The far shore shades the water, which makes it look sunken.
                    water *= lerp(0.55, 1, smoothstep(0, 0.35, -PondDistance(p + float2(0.1, 0.4) + rough * 0.12)));
                    half3 pond = lerp(water, rim, smoothstep(-0.03, 0.03, shore));
                    color = lerp(pond, color * lerp(0.72, 1, smoothstep(0.5, 0.7, shore)), smoothstep(0.47, 0.53, shore));
                }

                float outside = length(p) + rough * 1.2;
                color *= lerp(1, 0.7, smoothstep(_Radius - 7, _Radius, outside));
                color = lerp(color, _Earth.rgb * (0.8 + patches * 0.6), smoothstep(_Radius - 0.3, _Radius + 0.6, outside));
                half shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(input.world));
                return half4(color * lerp(_ShadeColor.rgb, half3(1, 1, 1), shadow), 1);
            }
            ENDHLSL
        }
    }
}

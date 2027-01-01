// Strand hair (docs/specs/28-hair-at-scale.md rule 3.3): HairField draws every simulated strand in
// one procedural draw, reading HairStrands.compute's points. Each segment is a ribbon facing the
// camera, tapering to the tip and never thinner than a pixel. Kajiya-Kay shading gives the soft
// diffuse and the sheen along the strand that reads as hair; roots are shaded, tips catch light.
Shader "Golden/HairStrand"
{
    Properties
    {
        _RootColor ("Root Color", Color) = (0.48, 0.3, 0.12, 1)
        _TipColor ("Tip Color", Color) = (0.96, 0.78, 0.48, 1)
        _SheenColor ("Sheen Color", Color) = (1.0, 0.9, 0.7, 1)
        _ShadeColor ("Shade Color", Color) = (0.6, 0.34, 0.16, 1)
        _Width ("Width at the Root (m)", Float) = 0.0016
        _Sheen ("Sheen", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "HairHeap.hlsl"

        #define STRAND_POINTS 8
        #define STATE_ATTACHED 0u
        #define STATE_FREE 1u
        #define NO_PILE 0xffffffffu

        CBUFFER_START(UnityPerMaterial)
            half4 _RootColor;
            half4 _TipColor;
            half4 _SheenColor;
            half4 _ShadeColor;
            float _Width;
            half _Sheen;
        CBUFFER_END

        struct Strand
        {
            uint pile;
            uint state;
            uint generation;
            float timer;
        };

        StructuredBuffer<Strand> _Strands;
        StructuredBuffer<float4> _Positions;
        uint _StrandOffset;

        struct StrandPoint
        {
            float3 positionWS;
            float3 tangentWS;
            float along;
            float shade;
            float coverage;
            bool drawn;
        };

        float3 StrandNormalize(float3 v, float3 fallback)
        {
            float len = length(v);
            return len > 1e-6 ? v / len : fallback;
        }

        // Vertex vertexID of the strand ribbons: six per segment, two triangles.
        StrandPoint StrandVertex(uint vertexID)
        {
            StrandPoint o = (StrandPoint)0;
            const uint perStrand = (STRAND_POINTS - 1) * 6;
            uint index = _StrandOffset + vertexID / perStrand;
            uint corner = vertexID % perStrand;
            uint segment = corner / 6;
            corner = corner % 6;
            // Triangles (root-left, root-right, tip-right) and (root-left, tip-right, tip-left).
            uint tipEnd = (corner == 2 || corner == 4 || corner == 5) ? 1u : 0u;
            float sideSign = (corner == 1 || corner == 2 || corner == 4) ? 1.0 : -1.0;
            uint k = segment + tipEnd;

            Strand strand = _Strands[index];
            o.drawn = strand.pile != NO_PILE && (strand.state == STATE_ATTACHED || strand.state == STATE_FREE);
            uint base = index * STRAND_POINTS;
            float3 p = _Positions[base + k].xyz;
            float3 prev = _Positions[base + (k > 0 ? k - 1 : 0)].xyz;
            float3 next = _Positions[base + min(k + 1, STRAND_POINTS - 1)].xyz;
            float3 tangent = StrandNormalize(next - prev, float3(0, 1, 0));
            float3 toCamera = _WorldSpaceCameraPos - p;
            float distance = length(toCamera);
            float3 side = StrandNormalize(cross(tangent, toCamera / max(distance, 1e-4)), float3(1, 0, 0));
            o.along = k / (float)(STRAND_POINTS - 1);
            // Growing back in after a refill, shrinking away as a free strand's time runs out.
            float grow = strand.state == STATE_ATTACHED ? saturate(strand.timer * 2.0 + 0.3) : saturate((4.0 - strand.timer) * 2.0);
            float width = _Width * lerp(1.0, 0.3, o.along) * grow;
            float pixel = distance * 2.0 / (_ScreenParams.y * max(abs(UNITY_MATRIX_P._m11), 1e-3));
            // How much of its ribbon a strand truly fills: a strand widened to a pixel must not catch a full highlight.
            o.coverage = saturate(width / max(pixel * 0.75, 1e-6));
            width = max(width, pixel * 0.75 * grow);
            o.positionWS = p + side * (width * 0.5 * sideSign);
            o.tangentWS = tangent;
            o.shade = 0.78 + 0.4 * HeapRand(HeapHash(index), 9u);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 tangentWS : TEXCOORD1;
                half3 shade : TEXCOORD2;   // x: along the strand, y: the strand's own shade, z: coverage
                half fogFactor : TEXCOORD3;
            };

            Varyings Vertex(uint vertexID : SV_VertexID)
            {
                Varyings output = (Varyings)0;
                StrandPoint sp = StrandVertex(vertexID);
                if (!sp.drawn)
                {
                    // Collapsed to one point: nothing rasterizes.
                    output.positionCS = float4(0, 0, 0, 1);
                    return output;
                }

                output.positionCS = TransformWorldToHClip(sp.positionWS);
                output.positionWS = sp.positionWS;
                output.tangentWS = sp.tangentWS;
                output.shade = half3(sp.along, sp.shade, sp.coverage);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half3 t = StrandNormalize(input.tangentWS, half3(0, 1, 0));
                half3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half along = input.shade.x;
                half3 albedo = lerp(_RootColor.rgb, _TipColor.rgb, pow(along, 0.7h)) * input.shade.y;
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light light = GetMainLight(shadowCoord);
                // Kajiya-Kay: light falls on a thin cylinder by the sine of its angle to the strand.
                half tl = dot(t, light.direction);
                half diffuse = lerp(0.3h, 1.0h, sqrt(saturate(1.0h - tl * tl))) * light.shadowAttenuation;
                // In shade the fur keeps the shell fur's warm floor, so strands and coat read as one.
                half3 lit = albedo * lerp(_ShadeColor.rgb * 0.4h, 1.0h, diffuse) * light.color;
                half3 h = StrandNormalize(light.direction + viewWS, half3(0, 1, 0));
                half th = dot(t, h);
                // A soft sheen, faded on strands thinner than a pixel: a sharp one sparkled as the view turned and bloomed into white blobs.
                half coverage = input.shade.z;
                half sheen = pow(sqrt(saturate(1.0h - th * th)), 24.0h) * _Sheen * light.shadowAttenuation * coverage * coverage;
                // Roots sit in the heap's shade; tips stand in the open.
                half occlusion = lerp(0.42h, 1.0h, pow(along, 0.6h));
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(screenUV);
                half3 ambient = SampleSH(half3(0, 1, 0)) * albedo * ao.indirectAmbientOcclusion;
                half3 color = (ambient + lit) * occlusion + _SheenColor.rgb * albedo * sheen * light.color * along;
                // Hair is never a light: past this it would only feed the bloom.
                color = min(color, half3(1.1h, 1.1h, 1.1h));
                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment

            float4 Vertex(uint vertexID : SV_VertexID) : SV_POSITION
            {
                StrandPoint sp = StrandVertex(vertexID);
                return sp.drawn ? TransformWorldToHClip(sp.positionWS) : float4(0, 0, 0, 1);
            }

            half Fragment(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
            };

            Varyings Vertex(uint vertexID : SV_VertexID)
            {
                Varyings output = (Varyings)0;
                StrandPoint sp = StrandVertex(vertexID);
                output.positionCS = sp.drawn ? TransformWorldToHClip(sp.positionWS) : float4(0, 0, 0, 1);
                float3 toCamera = StrandNormalize(_WorldSpaceCameraPos - sp.positionWS, float3(0, 1, 0));
                output.normalWS = StrandNormalize(toCamera - sp.tangentWS * dot(toCamera, sp.tangentWS), float3(0, 1, 0));
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

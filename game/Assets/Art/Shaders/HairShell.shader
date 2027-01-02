// Shell fur for the hair piles (docs/specs/28-hair-at-scale.md rule 3.2). HairField draws a
// pile's envelope once per shell layer, each instance's data.x its height 0 (root) to 1 (tip).
// A strand grows from each cell of a 3D grid over the envelope, tapering to its own random
// length, so the shells read as thousands of fine strands; occlusion darkens the roots, the
// tips let light through, and the coat sags, sways, leans to suction and thins in bites.
// Vertex color R is the envelope's baked occlusion. A pile's body is a flat disc lifted into its
// heap (HairHeap.hlsl), its occlusion from the heap's height. Outside the field, a renderer lists one shell
// material per layer after its own (Unity draws the last submesh again for each extra material), each
// material's _ShellLayer its layer: the dog bed's fleece and Goldie's coat grow fur this way.
Shader "Golden/HairShell"
{
    Properties
    {
        _RootColor ("Root Color", Color) = (0.55, 0.32, 0.12, 1)
        _TipColor ("Tip Color", Color) = (0.98, 0.78, 0.42, 1)
        _ShadeColor ("Shade Color", Color) = (0.6, 0.34, 0.16, 1)
        _TranslucencyColor ("Translucency Color", Color) = (1.0, 0.8, 0.4, 1)
        _ShellHeight ("Shell Height (object units)", Float) = 0.09
        _Density ("Strands per object unit", Float) = 160
        _Droop ("Droop", Float) = 0.02
        _Curl ("Curl", Float) = 0.35
        _WindStrength ("Wind Sway", Float) = 0.02
        _SuctionResponse ("Suction Response", Range(0, 1)) = 1
        _ShellLayer ("Shell Layer (renderer stacks)", Range(0, 1)) = 0
        _UseVertexOcclusion ("Use Vertex Occlusion", Range(0, 1)) = 1
        _UseVertexMask ("Use Vertex Mask (B shortens the fur)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Cull Back

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _RootColor;
            half4 _TipColor;
            half4 _ShadeColor;
            half4 _TranslucencyColor;
            float _ShellHeight;
            float _Density;
            float _Droop;
            float _Curl;
            float _WindStrength;
            half _SuctionResponse;
            float _ShellLayer;
            float _UseVertexOcclusion;
            float _UseVertexMask;
        CBUFFER_END

        #include "HairField.hlsl"

        struct ShellAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float Hash31(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        float3 Hash33(float3 p)
        {
            return float3(Hash31(p), Hash31(p + 17.1), Hash31(p + 41.7));
        }

        // The shell vertex: the envelope point pushed out along its normal by this layer's height,
        // sagging and swaying more toward the tip, thinner where a bite took the hair.
        float3 ShellPositionWS(ShellAttributes input, out float3 rootOS, out float layer, out float eaten, out float3 normalOS, out float occlusion)
        {
            float4 data = HairInstanceData();
            layer = data.x;
#if !defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
            // Outside the hair field a renderer draws its fur as a stack of materials, one per layer: the layer is the material's.
            layer = _ShellLayer;
#endif
            float thickness = data.w > 0 ? data.w : 1.0;
            if (HairInstanceHeap().x > 0)
            {
                // A pile: the body is a disc the heap lifts; fur thins to nothing at its edge.
                float heightFrac;
                rootOS = HairHeapSurface(input.positionOS.xz, normalOS, eaten, heightFrac);
                occlusion = 0.35 + 0.65 * sqrt(heightFrac);
                thickness *= saturate(rootOS.y / 0.05);
            }
            else
            {
                rootOS = HairBite(input.positionOS.xyz, eaten);
                normalOS = normalize(input.normalOS);
                occlusion = lerp(1.0, input.color.r, _UseVertexOcclusion);
            }

            float height = _ShellHeight * (0.55 + 0.45 * occlusion) * (1.0 - eaten) * thickness;
            // A mask baked into vertex color B keeps fur short where a face must read: eyes, nose, mouth.
            height *= 1.0 - saturate(input.color.b * _UseVertexMask) * 0.9;
            // Wet fur (docs/specs/30-room-hair.md rule 3.12.1) lies flatter: a pile's data.y is its wetness, 0 on a drape.
            height *= 1.0 - 0.35 * saturate(data.y);
            // Fur lies down: each strand rises off the surface, then is combed along it by gravity and sags at the tip.
            float3 down = float3(0, -1, 0);
            float3 comb = down - normalOS * dot(down, normalOS);
            comb = length(comb) > 1e-4 ? normalize(comb) : float3(1, 0, 0);
            // The fur swirls: the comb turns about the normal by a slow noise over the pile.
            float swirl = sin(dot(rootOS, float3(5.3, 3.1, 4.7))) * 1.2 + sin(dot(rootOS, float3(-2.9, 6.1, 1.7))) * 0.8;
            float3 side = cross(normalOS, comb);
            comb = normalize(comb * cos(swirl) + side * sin(swirl));
            float3 positionOS = rootOS + normalOS * height * pow(layer, 0.7) + comb * height * 1.4 * pow(layer, 1.6);
            positionOS.y -= _Droop * layer * layer;
            float3 positionWS = TransformObjectToWorld(positionOS);
            float t = _Time.y * 1.6;
            float sway = sin(t + dot(positionWS.xz, float2(1.7, 1.3)) * 1.5) * _WindStrength * layer * layer;
            positionWS += float3(sway, 0, sway * 0.35);
            positionWS += HairSuctionLean(positionWS, layer, _SuctionResponse);
            return positionWS;
        }

        // 1 inside a strand at this layer, 0 between strands: each grid cell holds one strand
        // with a jittered root, a curl, its own length, tapering to its tip.
        half StrandMask(float3 rootOS, float layer)
        {
            // The grid is turned off every axis and warped, so the strands never line up in rows.
            float3x3 turn = float3x3(0.80, -0.36, 0.48, 0.60, 0.48, -0.64, 0.0, 0.80, 0.60);
            float3 warped = mul(turn, rootOS);
            warped += sin(warped.yzx * 37.0 + warped.zxy * 23.0) * (0.55 / _Density);
            float3 cellPos = warped * _Density;
            float3 cell = floor(cellPos);
            float3 jitter = Hash33(cell);
            float3 curl = float3(sin(layer * 6.0 + jitter.x * 6.28), 0, cos(layer * 6.0 + jitter.y * 6.28)) * _Curl * layer;
            float3 local = frac(cellPos) - (0.2 + jitter * 0.6) - curl * 0.2;
            float length01 = 0.45 + 0.55 * jitter.z;
            float radius = 0.5 * pow(saturate(1.0 - layer / length01), 0.55);
            // A strand thinner than a pixel would sparkle: far away, strands fatten into a soft coat.
            float pixel = saturate(length(fwidth(cellPos)) * 0.6);
            radius = lerp(radius, 0.72 * saturate(1.0 - layer * 0.8), pixel);
            return length(local.xz) < radius && layer < lerp(length01, 0.9, pixel) ? 1.0h : 0.0h;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShellVertex
            #pragma fragment ShellFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:HairFieldSetup
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 rootOS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half2 shade : TEXCOORD3;   // x: layer, y: baked occlusion
                half fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShellVertex(ShellAttributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 rootOS;
                float layer, eaten;
                float3 normalOS;
                float occlusion;
                float3 positionWS = ShellPositionWS(input, rootOS, layer, eaten, normalOS, occlusion);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.rootOS = rootOS;
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.shade = half2(layer, occlusion);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 ShellFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half layer = input.shade.x;
                if (layer > 0.001h)
                {
                    clip(StrandMask(input.rootOS, layer) - 0.5h);
                }

                half3 normalWS = normalize(input.normalWS);
                half3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                // Occlusion: deep at the roots, open at the tips, with the envelope's baked creases.
                half occlusion = lerp(0.32h, 1.0h, pow(layer, 0.6h)) * lerp(0.55h, 1.0h, input.shade.y);
                half3 albedo = lerp(_RootColor.rgb, _TipColor.rgb, pow(layer, 0.8h));
                // Patches: each tuft of a coat is a little lighter or darker than the next.
                float3 patch = input.rootOS * 3.1;
                half tone = 0.5h + 0.5h * sin(patch.x * 2.3 + sin(patch.z * 1.7) * 2.0) * sin(patch.z * 2.9 + patch.y * 1.3);
                albedo *= lerp(0.78h, 1.14h, tone);
                // Wet fur is darker (docs/specs/30-room-hair.md rule 3.12.1).
                half wet = (half)saturate(HairInstanceData().y);
                albedo *= 1.0h - 0.55h * wet;

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light light = GetMainLight(shadowCoord);
                half ndl = dot(normalWS, light.direction);
                half wrapped = saturate((ndl + 0.5h) / 1.5h);
                half ramp = smoothstep(0.32h, 0.68h, wrapped) * light.shadowAttenuation;
                half3 diffuse = albedo * lerp(_ShadeColor.rgb * 0.4h, 1.0h, ramp) * light.color;
                half back = pow(saturate(dot(viewWS, -light.direction)), 4.0h) * layer * layer;
                // Wet fur lets little light through.
                half3 transmitted = albedo * _TranslucencyColor.rgb * back * 1.4h * light.color * (1.0h - 0.8h * wet);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(screenUV);
                half3 ambient = SampleSH(normalWS) * albedo * ao.indirectAmbientOcclusion;
                half rim = pow(1.0h - saturate(dot(normalWS, viewWS)), 3.0h) * 0.35h * layer;
                half3 color = (ambient + diffuse + transmitted) * occlusion + albedo * rim * SampleSH(normalWS);
                // Wet fur glints: a tight highlight on the outer shells, as strong as the heap is wet.
                half3 halfway = normalize(light.direction + viewWS);
                half glint = pow(saturate(dot(normalWS, halfway)), 32.0h) * wet * 0.9h * layer;
                color += glint * light.color * light.shadowAttenuation;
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
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:HairFieldSetup

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 rootOS : TEXCOORD0;
                half layer : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthVertex(ShellAttributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 rootOS, normalOS;
                float layer, eaten, occlusion;
                output.positionCS = TransformWorldToHClip(ShellPositionWS(input, rootOS, layer, eaten, normalOS, occlusion));
                output.rootOS = rootOS;
                output.layer = layer;
                return output;
            }

            half DepthFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                if (input.layer > 0.001h)
                {
                    clip(StrandMask(input.rootOS, input.layer) - 0.5h);
                }

                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:HairFieldSetup

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 rootOS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half layer : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthNormalsVertex(ShellAttributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 rootOS, normalOS;
                float layer, eaten, occlusion;
                output.positionCS = TransformWorldToHClip(ShellPositionWS(input, rootOS, layer, eaten, normalOS, occlusion));
                output.rootOS = rootOS;
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.layer = layer;
                return output;
            }

            half4 DepthNormalsFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                if (input.layer > 0.001h)
                {
                    clip(StrandMask(input.rootOS, input.layer) - 0.5h);
                }

                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

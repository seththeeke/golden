// Cartoon fur for the hair pile models (docs/specs/25-art-pipeline.md section 4.5).
// Vertex color R is baked occlusion (1 open, 0 buried); G is thinness (1 lets light through);
// B is how freely the fur sways in the wind (0 held, 1 loose).
// HairField draws the piles with procedural instancing (HairField.hlsl): bites dent the fur where
// hair was taken, and materials with _SuctionResponse lean toward a tool pulling them.
// Lighting: a toon ramp with wrap, warm shade color, light passing through thin fur from behind,
// a soft rim, baked and screen-space ambient occlusion, cast and received shadows, alpha-cut tufts.
Shader "Golden/CartoonFur"
{
    Properties
    {
        _BaseMap ("Tuft Map (alpha cuts the tuft)", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.851, 0.643, 0.255, 1)
        _ShadeColor ("Shade Color", Color) = (0.72, 0.42, 0.20, 1)
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.4
        _Wrap ("Wrap Lighting", Range(0, 1)) = 0.45
        _RampSoftness ("Ramp Softness", Range(0.01, 0.5)) = 0.18
        _TranslucencyColor ("Translucency Color", Color) = (1.0, 0.78, 0.38, 1)
        _Translucency ("Translucency", Range(0, 4)) = 1.6
        _TranslucencyPower ("Translucency Focus", Range(1, 16)) = 4
        _TranslucencyDistortion ("Translucency Distortion", Range(0, 1)) = 0.35
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.45
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        _BakedOcclusion ("Baked Occlusion", Range(0, 1)) = 0.85
        _WindStrength ("Wind Sway (m at B = 1)", Range(0, 0.2)) = 0
        _WindSpeed ("Wind Speed", Range(0, 8)) = 1.6
        _WindScale ("Wind Gust Scale (1/m)", Range(0, 8)) = 1.5
        _WindDirection ("Wind Direction", Vector) = (1, 0, 0.35, 0)
        _EdgeFade ("Edge-on Card Fade", Range(0, 1)) = 0
        _SuctionResponse ("Suction Response", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        LOD 300
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadeColor;
            half _Cutoff;
            half _Wrap;
            half _RampSoftness;
            half4 _TranslucencyColor;
            half _Translucency;
            half _TranslucencyPower;
            half _TranslucencyDistortion;
            half _RimStrength;
            half _RimPower;
            half _BakedOcclusion;
            half _WindStrength;
            half _WindSpeed;
            half _WindScale;
            float4 _WindDirection;
            half _EdgeFade;
            half _SuctionResponse;
        CBUFFER_END

        #include "HairField.hlsl"

        // Fades a card seen edge-on, where its strands would squash into a solid sliver;
        // the card's own facing comes from screen-space derivatives of its world position.
        half EdgeFade(float3 positionWS)
        {
            float3 cardNormal = normalize(cross(ddy(positionWS), ddx(positionWS)));
            half facing = abs(dot(cardNormal, GetWorldSpaceNormalizeViewDir(positionWS)));
            return lerp(1.0h, smoothstep(0.08h, 0.4h, facing), _EdgeFade);
        }

        // A breeze in world space: two crossing waves under a slow gust, carrying loose fur
        // downwind and lifting it a little. `weight` is vertex color B.
        float3 FurWind(float3 positionWS, half weight)
        {
            float t = _Time.y * _WindSpeed;
            float phase = dot(positionWS.xz, float2(1.7, 1.3)) * _WindScale + positionWS.y * 2.1;
            float gust = 0.55 + 0.45 * sin(t * 0.31 + positionWS.x * 0.23 + positionWS.z * 0.17);
            float wave = sin(t + phase) * 0.6 + sin(t * 2.3 + phase * 1.9) * 0.3;
            float3 downwind = normalize(float3(_WindDirection.x, 0, _WindDirection.z) + 1e-4);
            float3 across = float3(-downwind.z, 0, downwind.x);
            float flutter = sin(t * 3.7 + phase * 2.9);
            float3 offset = downwind * (wave + 0.6) * gust + across * flutter * 0.35 + float3(0, 0.4 * abs(wave) * gust, 0);
            return offset * (_WindStrength * weight);
        }

        // Bites collapse the fur where hair was taken; the suction point leans it toward the tool.
        float3 FurPositionWS(float3 positionOS, half weight)
        {
            float eaten;
            positionOS = HairBite(positionOS, eaten);
            float3 positionWS = TransformObjectToWorld(positionOS);
            return positionWS + FurWind(positionWS, weight) + HairSuctionLean(positionWS, max(weight, 0.35h), _SuctionResponse);
        }

        half TuftAlpha(float2 uv)
        {
            return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FurVertex
            #pragma fragment FurFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:HairFieldSetup

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 color : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings FurVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 positionWS = FurPositionWS(input.positionOS.xyz, input.color.b);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            // Toon-ramped wrap diffuse and light passing through thin fur, for one light.
            half3 FurLight(Light light, half3 albedo, half3 normalWS, half3 viewWS, half thinness, half buried)
            {
                half ndl = dot(normalWS, light.direction);
                half wrapped = saturate((ndl + _Wrap) / (1.0h + _Wrap));
                half ramp = smoothstep(0.5h - _RampSoftness, 0.5h + _RampSoftness, wrapped);
                half shadow = light.shadowAttenuation;
                half lit = ramp * shadow;
                half3 diffuse = albedo * lerp(_ShadeColor.rgb * 0.35h, 1.0h, lit) * buried;

                half3 through = normalize(light.direction + normalWS * _TranslucencyDistortion);
                half back = pow(saturate(dot(viewWS, -through)), _TranslucencyPower);
                half3 transmitted = albedo * _TranslucencyColor.rgb * back * _Translucency * thinness * lerp(0.5h, 1.0h, shadow);

                return (diffuse + transmitted) * light.color * light.distanceAttenuation;
            }

            half4 FurFragment(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half alpha = TuftAlpha(input.uv) * EdgeFade(input.positionWS);
                clip(alpha - _Cutoff);

                half3 normalWS = normalize(input.normalWS);
                normalWS = IS_FRONT_VFACE(face, true, false) ? normalWS : -normalWS;
                half3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half baked = lerp(1.0h, input.color.r, _BakedOcclusion);
                half thinness = input.color.g;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                half4 shadowMask = half4(1, 1, 1, 1);
                AmbientOcclusionFactor aoFactor = CreateAmbientOcclusionFactor(inputData.normalizedScreenSpaceUV, baked, false);

                half3 ambient = SampleSH(normalWS) * albedo * lerp(_ShadeColor.rgb * 1.6h, 1.0h, 0.5h) * aoFactor.indirectAmbientOcclusion;
                half buriedDirect = lerp(0.55h, 1.0h, baked);

                Light mainLight = GetMainLight(inputData, shadowMask, aoFactor, true, false);
                half3 color = ambient + FurLight(mainLight, albedo, normalWS, viewWS, thinness, buriedDirect);

                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                    Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor, true, false);
                    color += FurLight(light, albedo, normalWS, viewWS, thinness, buriedDirect);
                }
                #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor, true, false);
                    color += FurLight(light, albedo, normalWS, viewWS, thinness, buriedDirect);
                LIGHT_LOOP_END
                #endif

                half rim = pow(1.0h - saturate(abs(dot(normalWS, viewWS))), _RimPower) * _RimStrength * (0.4h + 0.6h * thinness) * baked;
                color += albedo * rim * (SampleSH(normalWS) + mainLight.color * mainLight.shadowAttenuation * 0.5h);

                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:HairFieldSetup

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings ShadowVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = FurPositionWS(input.positionOS.xyz, input.color.b);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                float3 lightDirectionWS = _LightDirection;
                #endif
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS)));
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 ShadowFragment(Varyings input) : SV_Target
            {
                clip(TuftAlpha(input.uv) - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:HairFieldSetup

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings DepthVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = FurPositionWS(input.positionOS.xyz, input.color.b);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half DepthFragment(Varyings input) : SV_Target
            {
                clip(TuftAlpha(input.uv) * EdgeFade(input.positionWS) - _Cutoff);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:HairFieldSetup

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = FurPositionWS(input.positionOS.xyz, input.color.b);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 DepthNormalsFragment(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                clip(TuftAlpha(input.uv) * EdgeFade(input.positionWS) - _Cutoff);
                half3 normalWS = normalize(input.normalWS);
                normalWS = IS_FRONT_VFACE(face, true, false) ? normalWS : -normalWS;
                return half4(PackNormalWSToTexture(normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

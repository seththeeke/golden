// Flowing water for the garden fountain (docs/specs/26-house-art.md section 4.13).
// Two layers of procedural ripples scroll along the surface's v, so a falling sheet whose UVs
// run down it pours, and a flat pool shimmers. Lit by the main light with a soft highlight,
// see-through, with brighter foam where the ripples crest.
Shader "Golden/FlowingWater"
{
    Properties
    {
        _BaseColor ("Water", Color) = (0.55, 0.78, 0.82, 0.6)
        _FoamColor ("Foam", Color) = (0.95, 0.98, 1.0, 0.9)
        _FlowSpeed ("Flow speed (UV per second)", Float) = 1.2
        _RippleScale ("Ripple scale", Float) = 6
        _Shine ("Highlight", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _FoamColor;
                float _FlowSpeed;
                float _RippleScale;
                half _Shine;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float t = _Time.y * _FlowSpeed;
                float2 uv = input.uv * _RippleScale;
                // Streaks stretched along the flow, plus a slower cross ripple, both moving with it.
                float streak = Noise(float2(uv.x * 3.0, uv.y * 0.6 + t * 2.0));
                float ripple = Noise(float2(uv.x + t * 0.35, uv.y + t));
                float crest = saturate((streak * 0.6 + ripple * 0.4 - 0.55) * 4.0);

                float3 n = normalize(input.normalWS) * (front ? 1.0 : -1.0);
                n = normalize(n + float3(ripple - 0.5, 0.0, streak - 0.5) * 0.35);
                Light light = GetMainLight();
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float diffuse = saturate(dot(n, light.direction)) * 0.6 + 0.4;
                float3 h = normalize(light.direction + view);
                float highlight = pow(saturate(dot(n, h)), 48.0) * _Shine;
                float rim = pow(1.0 - saturate(dot(n, view)), 3.0) * 0.35;

                half3 color = lerp(_BaseColor.rgb, _FoamColor.rgb, crest) * diffuse * light.color + highlight * light.color + rim;
                half alpha = saturate(lerp(_BaseColor.a, _FoamColor.a, crest) + highlight + rim * 0.5);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

// A shaft of sunlight through a window (docs/specs/29-goldie-art.md rule 3.1.5): additive, brightest at the
// window (vertex color alpha 1) and fading to the floor (alpha 0), soft at its edges (uv.x 0 and 1) and
// thinner where the view runs along it, with a slow drift of brighter bands like dust in the beam.
Shader "Golden/LightShaft"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 0.85, 0.55, 1)
        _Intensity ("Intensity", Float) = 0.12
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fade : TEXCOORD1;
                half facing : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.fade = input.color.a;
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.facing = abs(dot(normalize(normalWS), GetWorldSpaceNormalizeViewDir(output.positionWS)));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half edge = smoothstep(0.0h, 0.3h, input.uv.x) * smoothstep(1.0h, 0.7h, input.uv.x);
                half bands = 0.75h + 0.25h * sin(input.positionWS.x * 1.3 + input.positionWS.y * 0.7 + _Time.y * 0.4);
                half glow = input.fade * input.fade * edge * input.facing * bands * _Intensity;
                return half4(_Color.rgb * glow, 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

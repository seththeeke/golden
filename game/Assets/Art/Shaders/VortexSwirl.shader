// The suction vortex and the black hole's accretion disk (docs/specs/27-tool-art.md section 4.1).
// Additive spiral bands on a cone or disk whose UVs run round it (u) and along it (v): the
// bands twist by _Twist, scroll with _Phase (driven by the rig), brighten toward the mouth
// (v = 0) and fade at both ends; _ColorA is the mouth's color and _ColorB the far end's.
Shader "Golden/VortexSwirl"
{
    Properties
    {
        [HDR] _ColorA ("Mouth color", Color) = (1, 1, 1, 1)
        [HDR] _ColorB ("Far color", Color) = (0.4, 0.8, 1, 1)
        _Bands ("Bands", Float) = 5
        _Twist ("Twist", Float) = 2.5
        _Phase ("Phase", Float) = 0
        _Intensity ("Intensity", Range(0, 4)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+5" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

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
                half4 _ColorA;
                half4 _ColorB;
                float _Bands;
                float _Twist;
                float _Phase;
                float _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float u = input.uv.x;
                float v = input.uv.y;
                float spiral = frac(u * _Bands + v * _Twist + _Phase);
                float band = smoothstep(0.0, 0.18, spiral) * (1.0 - smoothstep(0.35, 0.75, spiral));
                float fine = 0.5 + 0.5 * sin((u * _Bands * 3.0 - v * _Twist * 2.0 + _Phase * 2.3) * 6.2831853);
                float ends = smoothstep(0.0, 0.08, v) * (1.0 - smoothstep(0.7, 1.0, v));
                float mouth = lerp(1.6, 0.5, v);
                half3 color = lerp(_ColorA.rgb, _ColorB.rgb, v);
                float a = (band * 0.85 + fine * 0.2) * ends * mouth * _Intensity;
                return half4(color * a, 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

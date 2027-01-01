// Additive glow particles for the utensils' effects (docs/specs/27-tool-art.md section 4.1).
// One shader draws four procedural shapes from the quad's UVs, chosen by _Shape: 0 a soft
// dot, 1 a thin ring, 2 a four-point sparkle, 3 a streak soft at both ends. Particle and
// line colors multiply _Color, which may be HDR, so effects bloom.
Shader "Golden/FxGlow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 1, 1, 1)
        _Shape ("Shape (0 dot, 1 ring, 2 sparkle, 3 streak)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Shape;
            CBUFFER_END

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
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float r = length(p);
                float a;
                if (_Shape < 0.5)
                {
                    a = saturate(1.0 - r);
                    a = a * a;
                }
                else if (_Shape < 1.5)
                {
                    a = saturate(1.0 - abs(r - 0.78) / 0.12) * saturate((1.0 - r) * 8.0 + 1.0);
                }
                else if (_Shape < 2.5)
                {
                    float cross = saturate(1.0 - abs(p.x) * 9.0) * saturate(1.0 - abs(p.y)) + saturate(1.0 - abs(p.y) * 9.0) * saturate(1.0 - abs(p.x));
                    a = saturate(cross * 1.2 + saturate(1.0 - r * 2.2));
                }
                else
                {
                    a = saturate(1.0 - abs(p.y)) * saturate(1.0 - abs(p.x) * abs(p.x));
                }

                half4 c = _Color * input.color;
                return half4(c.rgb * a * c.a, 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}

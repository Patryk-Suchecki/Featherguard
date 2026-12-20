Shader "Featherguard/Ground Haze"
{
    Properties
    {
        [MainColor] _BaseColor("Color", Color) = (0.83, 0.82, 0.7, 0.6)
        _Peak("Densest Height", Range(0.05, 0.95)) = 0.3
        _Waves("Waves Along", Float) = 9
        _WaveHeight("Wave Height", Range(0, 0.5)) = 0.16
        _Speed("Drift Speed", Float) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Peak;
                float _Waves;
                half _WaveHeight;
                float _Speed;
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
                float along = input.uv.x * _Waves * TWO_PI;
                float time = _Time.y * _Speed;
                half wave = sin(along + time) * 0.6h + sin(along * 2.3 - time * 1.7) * 0.4h;
                half height = input.uv.y - wave * _WaveHeight * input.uv.y;
                half rise = smoothstep(0.0h, _Peak, height);
                half fall = 1.0h - smoothstep(_Peak, 1.0h, height);
                return half4(_BaseColor.rgb, _BaseColor.a * rise * fall * (0.85h + 0.15h * wave));
            }
            ENDHLSL
        }
    }
}

Shader "Featherguard/Toon Shimmer"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1, 1, 1, 1)

        [Header(Shading)]
        [IntRange] _Bands("Bands", Range(2, 4)) = 3
        _ShadowColor("Shadow Color", Color) = (0.42, 0.46, 0.62, 1)

        [Header(Heat)]
        _Shimmer("Shimmer (metres)", Range(0, 0.5)) = 0.14
        _ShimmerSpeed("Shimmer Speed", Float) = 3
        _ShimmerFrom("Starts At Distance", Float) = 30
        _ShimmerFull("Full At Distance", Float) = 60
        _ShimmerUV("Texture Shimmer", Range(0, 0.02)) = 0.0015
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ToonShimmer"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Bands;
                half4 _ShadowColor;
                float _Shimmer;
                float _ShimmerSpeed;
                float _ShimmerFrom;
                float _ShimmerFull;
                float _ShimmerUV;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            float Heat(float3 positionWS)
            {
                return saturate((distance(positionWS, _WorldSpaceCameraPos) - _ShimmerFrom) / max(0.01, _ShimmerFull - _ShimmerFrom));
            }

            float Waver(float along, float time)
            {
                return sin(along * 2.1 - time) * 0.6 + sin(along * 4.7 - time * 1.6) * 0.4;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float time = _Time.y * _ShimmerSpeed;
                float strength = _Shimmer * Heat(positionWS);
                float2 offset = float2(Waver(positionWS.y + positionWS.x * 0.15, time), Waver(positionWS.x * 0.7, time * 0.8));
                positionWS.xy += offset * strength;
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                uv.x += Waver(input.positionWS.z * 0.5, _Time.y * _ShimmerSpeed) * _ShimmerUV * Heat(input.positionWS);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half lit = saturate((dot(normalize(input.normalWS), light.direction) * 0.5h + 0.5h) * light.shadowAttenuation);
                half steps = max(2.0h, round(_Bands));
                half band = saturate(floor(lit * steps) / (steps - 1.0h));
                return half4(MixFog(albedo * lerp(_ShadowColor.rgb, light.color, band), input.fogFactor), 1.0h);
            }
            ENDHLSL
        }
    }
}

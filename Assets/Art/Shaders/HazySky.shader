Shader "Featherguard/Hazy Sky"
{
    Properties
    {
        _HorizonColor("Horizon", Color) = (0.8, 0.79, 0.66, 1)
        _TopColor("Top", Color) = (0.62, 0.68, 0.655, 1)
        _TopHeight("Top Height", Range(0.02, 1)) = 0.1

        [Header(Sun)]
        _SunDirection("Sun Direction", Vector) = (0, 0.06, 1, 0)
        [HDR] _SunColor("Sun Color", Color) = (1, 0.95, 0.78, 1)
        _SunRadius("Sun Radius (radians)", Range(0, 0.2)) = 0.024
        [NoScaleOffset] _DiscMap("Disc", 2D) = "white" {}
        _GlowRadius("Glow Radius (radians)", Range(0.01, 1)) = 0.26
        _GlowStrength("Glow Strength", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_DiscMap);
            SAMPLER(sampler_DiscMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _HorizonColor;
                half4 _TopColor;
                half _TopHeight;
                float4 _SunDirection;
                half4 _SunColor;
                float _SunRadius;
                float _GlowRadius;
                half _GlowStrength;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 directionWS : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.directionWS = positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.directionWS);
                half3 color = lerp(_HorizonColor.rgb, _TopColor.rgb, saturate(direction.y / _TopHeight));
                float3 toSun = normalize(_SunDirection.xyz);
                float3 offset = direction - toSun;
                float angle = length(offset);
                half glow = saturate(1.0 - angle / _GlowRadius);
                half edge = max(fwidth(angle), 0.0001);
                half disc = 1.0h - smoothstep(_SunRadius - edge, _SunRadius + edge, angle);
                color = lerp(color, _SunColor.rgb, glow * glow * glow * _GlowStrength);
                float3 right = normalize(cross(float3(0.0, 1.0, 0.001), toSun));
                float2 discUV = float2(dot(offset, right), dot(offset, cross(toSun, right))) / max(_SunRadius, 0.0001) * 0.5 + 0.5;
                half3 face = SAMPLE_TEXTURE2D_LOD(_DiscMap, sampler_DiscMap, discUV, 0).rgb * _SunColor.rgb;
                return half4(lerp(color, face, disc), 1.0h);
            }
            ENDHLSL
        }
    }
}

Shader "Featherguard/Storm Sky"
{
    Properties
    {
        _Deep("Deep Cloud", Color) = (0.07, 0.1, 0.22, 1)
        _Dark("Dark Cloud", Color) = (0.15, 0.2, 0.33, 1)
        _Mid("Middle Cloud", Color) = (0.25, 0.31, 0.45, 1)
        _Light("Light Cloud", Color) = (0.37, 0.43, 0.58, 1)
        _Rim("Cloud Rim", Color) = (0.48, 0.56, 0.68, 1)
        _Horizon("Horizon", Color) = (0.44, 0.54, 0.68, 1)
        _FlashColor("Flash", Color) = (0.63, 0.8, 1, 1)
        _FlashPower("Flash Power", Range(0, 4)) = 1.6
        _CloudScale("Cloud Scale", Float) = 1.15
        _Drift("Drift Speed", Float) = 0.14
        [HideInInspector] _Age("Age", Float) = 0
        [HideInInspector] _Gathered("Gathered", Range(0, 1)) = 1
        [HideInInspector] _Aspect("Aspect", Float) = 6
        [HideInInspector] _FlashX("Flash Position", Float) = 0.5
        [HideInInspector] _Flash("Flash Strength", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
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
                half4 _Deep;
                half4 _Dark;
                half4 _Mid;
                half4 _Light;
                half4 _Rim;
                half4 _Horizon;
                half4 _FlashColor;
                half _FlashPower;
                float _CloudScale;
                float _Drift;
                float _Age;
                half _Gathered;
                float _Aspect;
                float _FlashX;
                half _Flash;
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

            float2 Hash(float2 p)
            {
                return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 t = p - cell;
                t = t * t * (3.0 - 2.0 * t);
                float low = lerp(Hash(cell).x, Hash(cell + float2(1, 0)).x, t.x);
                float high = lerp(Hash(cell + float2(0, 1)).x, Hash(cell + float2(1, 1)).x, t.x);
                return lerp(low, high, t.y);
            }

            float2 Turn(float2 p)
            {
                return float2(p.x * 1.6 + p.y * 1.2 + 7.3, p.y * 1.6 - p.x * 1.2 + 3.1);
            }

            float SoftNoise(float2 p)
            {
                return Noise(p) * 0.5 + Noise(Turn(p)) * 0.25;
            }

            float Puffs(float2 p)
            {
                float2 cell = floor(p);
                float nearest = 9.0;
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                    {
                        float2 at = cell + float2(x, y);
                        float2 away = at + 0.15 + 0.7 * Hash(at) - p;
                        nearest = min(nearest, dot(away, away));
                    }
                return 1.0 - sqrt(nearest);
            }

            float Billow(float2 p)
            {
                p += float2(SoftNoise(p * 0.9) * 0.9, SoftNoise(p * 0.9 + float2(5, 9)) * 0.7);
                return 0.66 * Puffs(p) + 0.25 * Puffs(p * 2.1 + float2(3, 0)) + 0.09 * Puffs(p * 4.3 + float2(0, 8));
            }

            float Clouds(float2 p)
            {
                return Billow(p * float2(1.0, 1.65) * _CloudScale + float2(_Age * _Drift, _Age * _Drift * 0.25));
            }

            half3 Paint(half body)
            {
                half tone = 4.0h * saturate(body);
                half4 steps = smoothstep(half4(0.7h, 1.7h, 2.7h, 3.7h), half4(1.0h, 2.0h, 3.0h, 4.0h), tone.xxxx);
                half3 color = lerp(_Deep.rgb, _Dark.rgb, steps.x);
                color = lerp(color, _Mid.rgb, steps.y);
                color = lerp(color, _Light.rgb, steps.z);
                return lerp(color, _Rim.rgb, steps.w);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float height = input.uv.y;
                float scale = 1.0 / (0.5 + 0.55 * height);
                float2 p = float2((input.uv.x - 0.5) * _Aspect, -1.55) * scale;

                float puff = Clouds(p);
                float lit = (puff - Clouds(p + float2(0.055, -0.11))) / 0.11;
                float mass = SoftNoise(p * float2(0.55, 0.9) + float2(_Age * 0.05 + 2.0, 0)) * 1.15;
                half body = smoothstep(-0.9, 1.1, lit) * 0.62 + smoothstep(0.35, 0.85, puff) * 0.38;
                body = body * (1.12 - 0.6 * height) + 0.55 * (mass - 0.45);

                half3 color = Paint(body);
                color = lerp(color, _Horizon.rgb * (0.7 + 0.6 * mass), (1.0 - smoothstep(0.02, 0.42, height)) * 0.85);

                float2 away = float2((input.uv.x - _FlashX) * 3.2, (height - 0.55) * 1.5);
                color += _FlashColor.rgb * (_FlashPower * _Flash * exp(-dot(away, away)) * (0.25 + 0.9 * saturate(body)));

                half front = _Gathered * 2.0 - (1.0 - height) - mass * 0.5;
                half alpha = smoothstep(0.0, 0.25, front) * smoothstep(0.0, 0.3, height);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}

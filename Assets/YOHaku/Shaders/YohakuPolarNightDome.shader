Shader "YOHaku/PolarNightDome"
{
    Properties
    {
        _ZenithColor ("Zenith", Color) = (0.002, 0.005, 0.014, 1)
        _HorizonColor ("Horizon", Color) = (0.012, 0.025, 0.045, 1)
        _StarStrength ("Star Strength", Range(0, 1)) = 0.28
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Opaque" }
        Pass
        {
            Name "PolarNight"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                half _StarStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = normalize(input.positionOS.xyz);
                return output;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                float h = saturate(d.y * 0.5 + 0.5);
                float horizon = smoothstep(0.02, 0.72, h);
                half3 color = lerp(_HorizonColor.rgb, _ZenithColor.rgb, horizon);

                float2 uv = float2(atan2(d.x, d.z) * 0.15915494 + 0.5,
                                   asin(clamp(d.y, -1.0, 1.0)) * 0.31830989 + 0.5);
                float2 cell = uv * float2(480.0, 220.0);
                float2 id = floor(cell);
                float2 local = frac(cell) - 0.5;
                float randomValue = Hash21(id);
                float starShape = 1.0 - smoothstep(0.018, 0.055, length(local));
                float stars = step(0.9988, randomValue) * starShape * step(0.12, h);
                color += stars * _StarStrength * half3(0.65, 0.78, 1.0);

                float horizonGlow = exp(-abs(d.y + 0.015) * 36.0) * 0.025;
                color += horizonGlow * half3(0.20, 0.38, 0.62);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
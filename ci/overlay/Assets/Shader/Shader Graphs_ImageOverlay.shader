Shader "Shader Graphs/ImageOverlay"
{
    Properties
    {
        _Secondary ("Secondary", 2D) = "white" {}
        _Base ("Base", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _WaveIntensity ("WaveIntensity", Float) = 0
        _WaveSpeed ("WaveSpeed", Float) = 0
        [HideInInspector] _Cull ("_Cull", Float) = 2
        [HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
        [HideInInspector] _QueueControl ("_QueueControl", Float) = -1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            ZWrite On
            ZTest LEqual
            Blend One Zero
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Base_ST;
                float4 _Secondary_ST;
                half4 _Color;
                half _WaveIntensity;
                half _WaveSpeed;
            CBUFFER_END
            TEXTURE2D(_Base); SAMPLER(sampler_Base);
            TEXTURE2D(_Secondary); SAMPLER(sampler_Secondary);
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uvBase : TEXCOORD0;
                float2 uvSec : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uvBase = TRANSFORM_TEX(IN.uv, _Base);
                OUT.uvSec = TRANSFORM_TEX(IN.uv, _Secondary);
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float amp = 0.022 * _WaveIntensity;
                float2 waveUV = float2(
                    sin(IN.uvBase.y * 10.0 + t * 2.0) + sin(IN.uvBase.x * 6.0 - t * 1.2),
                    cos(IN.uvBase.x * 8.0 + t * 1.6) + cos(IN.uvBase.y * 5.0 - t * 1.4)) * amp;
                half4 baseCol = SAMPLE_TEXTURE2D(_Base, sampler_Base, IN.uvBase + waveUV);
                half4 secCol = SAMPLE_TEXTURE2D(_Secondary, sampler_Secondary, IN.uvSec + waveUV);
                half secA = saturate(secCol.a);
                half3 col = lerp(baseCol.rgb, secCol.rgb, secA) * _Color.rgb;
                half3 n = normalize(IN.normalWS);
                half ndl = saturate(dot(n, _MainLightPosition.xyz) * 0.5 + 0.5);
                half3 lighting = lerp(half3(0.80, 0.80, 0.80), half3(1.04, 1.04, 1.04), ndl);
                return half4(col * lighting, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

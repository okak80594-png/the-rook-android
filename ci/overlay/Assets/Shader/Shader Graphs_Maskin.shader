Shader "Shader Graphs/Maskin"
{
    Properties
    {
        _Secondary ("Secondary", 2D) = "black" {}
        _Base ("Base", 2D) = "white" {}
        _Mask ("Mask", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _WaveIntensity ("WaveIntensity", Float) = 0
        _WaveSpeed ("WaveSpeed", Float) = 0
        _Clipping ("Clip Threshold", Range(0,1)) = 0.5
        [HideInInspector] _Surface ("_Surface", Float) = 0
        [HideInInspector] _Blend ("_Blend", Float) = 0
        [HideInInspector] _AlphaClip ("_AlphaClip", Float) = 1
        [HideInInspector] _SrcBlend ("_SrcBlend", Float) = 1
        [HideInInspector] _DstBlend ("_DstBlend", Float) = 0
        [ToggleUI] [HideInInspector] _ZWrite ("_ZWrite", Float) = 1
        [HideInInspector] _ZTest ("_ZTest", Float) = 4
        [HideInInspector] _Cull ("_Cull", Float) = 2
        [HideInInspector] _AlphaToMask ("_AlphaToMask", Float) = 1
        [HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
        [HideInInspector] _QueueControl ("_QueueControl", Float) = -1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            Cull [_Cull]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Base_ST;
                float4 _Secondary_ST;
                float4 _Mask_ST;
                half4 _Color;
                half _Clipping;
                half _Surface;
                half _AlphaClip;
                half _WaveIntensity;
                half _WaveSpeed;
            CBUFFER_END
            TEXTURE2D(_Base); SAMPLER(sampler_Base);
            TEXTURE2D(_Secondary); SAMPLER(sampler_Secondary);
            TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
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
                float2 uvMask : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
            };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uvBase = TRANSFORM_TEX(IN.uv, _Base);
                OUT.uvSec = TRANSFORM_TEX(IN.uv, _Secondary);
                OUT.uvMask = TRANSFORM_TEX(IN.uv, _Mask);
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
                half4 maskCol = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, IN.uvMask + waveUV);

                half3 tint = _Color.rgb;
                half3 baseRGB = baseCol.rgb * tint;
                half3 secRGB = secCol.rgb * tint;

                // The mask uses RGB luminance: white = show wall/base, black = opening.
                half wallA = saturate(maskCol.r);
                half secA = saturate(secCol.a);
                half alpha = max(wallA, secA);
                half3 col = lerp(baseRGB, secRGB, secA);

                if (_AlphaClip > 0.5)
                {
                    clip(alpha - max(0.001, _Clipping));
                }

                half3 n = normalize(IN.normalWS);
                half ndl = saturate(dot(n, _MainLightPosition.xyz) * 0.5 + 0.5);
                half3 lighting = lerp(half3(0.80, 0.80, 0.80), half3(1.04, 1.04, 1.04), ndl);
                half3 lit = col * lighting;

                if (_Surface > 0.5)
                {
                    // Premultiplied transparent path (Blend One OneMinusSrcAlpha).
                    return half4(lit * alpha, alpha);
                }
                return half4(lit, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

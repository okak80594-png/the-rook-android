Shader "Shader Graphs/WaveShaderTEST"
{
    Properties
    {
        _Texture ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _waveSpeed ("waveSpeed", Float) = 1
        _waveIntensity ("waveIntensity", Float) = 1
        _test ("test", Range(0,2)) = 0
        [HideInInspector] _Surface ("_Surface", Float) = 0
        [HideInInspector] _AlphaClip ("_AlphaClip", Float) = 0
        [HideInInspector] _SrcBlend ("_SrcBlend", Float) = 1
        [HideInInspector] _DstBlend ("_DstBlend", Float) = 0
        [ToggleUI] [HideInInspector] _ZWrite ("_ZWrite", Float) = 1
        [HideInInspector] _ZTest ("_ZTest", Float) = 4
        [HideInInspector] _Cull ("_Cull", Float) = 2
        [HideInInspector] _AlphaToMask ("_AlphaToMask", Float) = 0
        [HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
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
                float4 _Texture_ST;
                half4 _Color;
                half _waveSpeed;
                half _waveIntensity;
                half _test;
                half _Surface;
                half _AlphaClip;
            CBUFFER_END
            TEXTURE2D(_Texture); SAMPLER(sampler_Texture);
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
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _Texture);
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _waveSpeed;
                float amp = 0.03 * _waveIntensity;
                float2 waveUV = IN.uv + float2(
                    sin(IN.uv.y * 11.0 + t * 2.1) + sin(IN.uv.x * 5.0 - t * 1.3),
                    cos(IN.uv.x * 9.0 + t * 1.7) + cos(IN.uv.y * 4.0 - t * 1.1)) * amp;
                half4 texCol = SAMPLE_TEXTURE2D(_Texture, sampler_Texture, waveUV);
                half3 col = texCol.rgb * _Color.rgb;
                if (_AlphaClip > 0.5)
                {
                    clip(texCol.a - 0.5);
                }
                half3 n = normalize(IN.normalWS);
                half ndl = saturate(dot(n, _MainLightPosition.xyz) * 0.5 + 0.5);
                half3 lighting = lerp(half3(0.80, 0.80, 0.80), half3(1.04, 1.04, 1.04), ndl);
                half3 lit = col * lighting;
                if (_Surface > 0.5)
                {
                    half alpha = saturate(texCol.a * _Color.a);
                    return half4(lit * alpha, alpha);
                }
                return half4(lit, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

Shader "Shader Graphs/ImageOverlay"
{
    Properties
    {
        _Secondary ("Secondary", 2D) = "white" {}
        _Base ("Base", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _WaveIntensity ("WaveIntensity", Float) = 0
        _WaveSpeed ("WaveSpeed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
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
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _Base);
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_Base, sampler_Base, IN.uv) * _Color;
                c.a = 1;
                return c;
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}

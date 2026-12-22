Shader "Shader Graphs/WaveShaderTEST"
{
    Properties
    {
        _Texture ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _waveSpeed ("waveSpeed", Float) = 1
        _waveIntensity ("waveIntensity", Float) = 1
        _test ("test", Range(0,2)) = 0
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
            float4 _Texture_ST;
            half4 _Color;
            half _waveSpeed;
            half _waveIntensity;
            half _test;
            CBUFFER_END
            TEXTURE2D(_Texture); SAMPLER(sampler_Texture);
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _Texture);
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_Texture, sampler_Texture, IN.uv) * _Color;
                c.a = 1;
                return c;
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}

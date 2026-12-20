Shader "Shader Graphs/ImageOverlay"
{
    Properties
    {
        _Secondary ("Secondary", 2D) = "transparent" {}
        _Base ("Base", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _WaveIntensity ("WaveIntensity", Float) = 0
        _WaveSpeed ("WaveSpeed", Float) = 0
        _Surface ("_Surface", Float) = 0
        _Blend ("_Blend", Float) = 0
        _AlphaClip ("_AlphaClip", Float) = 0
        _ZWrite ("_ZWrite", Float) = 1
        _Cull ("_Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Cull Off
        ZWrite On
        ZTest LEqual
        Blend One Zero
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Base_ST;
            float4 _Secondary_ST;
            half4 _Color;
        CBUFFER_END
        TEXTURE2D(_Base); SAMPLER(sampler_Base);
        TEXTURE2D(_Secondary); SAMPLER(sampler_Secondary);
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                half4 baseCol = SAMPLE_TEXTURE2D(_Base, sampler_Base, TRANSFORM_TEX(IN.uv, _Base));
                half4 secCol = SAMPLE_TEXTURE2D(_Secondary, sampler_Secondary, TRANSFORM_TEX(IN.uv, _Secondary));
                half3 col = baseCol.rgb * _Color.rgb;
                col = lerp(col, secCol.rgb * _Color.rgb, saturate(secCol.a));
                half3 n = normalize(IN.normalWS);
                Light mainLight = GetMainLight();
                half ndl = saturate(dot(n, mainLight.direction) * 0.5 + 0.5);
                half3 lighting = lerp(half3(0.78,0.78,0.78), half3(1.05,1.05,1.05), ndl);
                return half4(col * lighting, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

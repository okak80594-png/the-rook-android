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
        _Surface ("_Surface", Float) = 0
        _Blend ("_Blend", Float) = 0
        _AlphaClip ("_AlphaClip", Float) = 1
        _SrcBlend ("_SrcBlend", Float) = 1
        _DstBlend ("_DstBlend", Float) = 0
        _ZWrite ("_ZWrite", Float) = 1
        _ZTest ("_ZTest", Float) = 4
        _Cull ("_Cull", Float) = 0
        _AlphaToMask ("_AlphaToMask", Float) = 0
        _QueueOffset ("_QueueOffset", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Cull Off
        ZWrite On
        ZTest LEqual
        Blend One Zero
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Base_ST;
            float4 _Secondary_ST;
            float4 _Mask_ST;
            half4 _Color;
            half _Clipping;
        CBUFFER_END
        TEXTURE2D(_Base); SAMPLER(sampler_Base);
        TEXTURE2D(_Secondary); SAMPLER(sampler_Secondary);
        TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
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
                half4 maskCol = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, TRANSFORM_TEX(IN.uv, _Mask));
                half3 col = baseCol.rgb * _Color.rgb;
                half a = maskCol.a;
                col = lerp(col, secCol.rgb * _Color.rgb, saturate(secCol.a));
                a = max(a, secCol.a);
                half threshold = max(0.05, _Clipping - 0.15);
                clip(a - threshold);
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

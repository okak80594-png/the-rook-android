Shader "Shader Graphs/Decal"
{
    Properties
    {
        Base_Map ("Base Map", 2D) = "white" {}
        _MainTex ("Main Tex", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        Normal_Blend ("Normal Blend", Float) = 0.5
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.05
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
            float4 Base_Map_ST;
            float4 _MainTex_ST;
            half4 _Color;
            half _Cutoff;
        CBUFFER_END
        TEXTURE2D(Base_Map); SAMPLER(samplerBase_Map);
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
                OUT.uv = TRANSFORM_TEX(IN.uv, Base_Map);
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                half4 texCol = SAMPLE_TEXTURE2D(Base_Map, samplerBase_Map, IN.uv);
                half4 col = texCol * _Color;
                clip(col.a - 0.05);
                half3 n = normalize(IN.normalWS);
                Light mainLight = GetMainLight();
                half ndl = saturate(dot(n, mainLight.direction) * 0.5 + 0.5);
                half3 lighting = lerp(half3(0.80,0.80,0.80), half3(1.05,1.05,1.05), ndl);
                return half4(col.rgb * lighting, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

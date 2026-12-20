Shader "Shader Graphs/WaveShaderTEST"
{
    Properties
    {
        _Texture ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _waveSpeed ("waveSpeed", Float) = 1
        _waveIntensity ("waveIntensity", Float) = 1
        _test ("test", Range(0,2)) = 0
        _Surface ("_Surface", Float) = 0
        _AlphaClip ("_AlphaClip", Float) = 0
        _ZWrite ("_ZWrite", Float) = 1
        _Cull ("_Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Cull Back
        ZWrite On
        ZTest LEqual
        Blend One Zero
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Texture_ST;
            half4 _Color;
        CBUFFER_END
        TEXTURE2D(_Texture); SAMPLER(sampler_Texture);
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
                OUT.uv = TRANSFORM_TEX(IN.uv, _Texture);
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                half4 texCol = SAMPLE_TEXTURE2D(_Texture, sampler_Texture, IN.uv);
                half3 col = texCol.rgb * _Color.rgb;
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

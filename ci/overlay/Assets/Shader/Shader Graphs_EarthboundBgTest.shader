Shader "Shader Graphs/EarthboundBgTest"
{
    Properties
    {
        _Main ("_Main", 2D) = "white" {}
        _UnScaledTime ("UnScaledTime", Float) = 0
        _Speed ("Speed", Float) = 0.5
        _Color ("Color", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Color) = (1,1,1,1)
        [HideInInspector] _EnableExternalAlpha ("EnableExternalAlpha", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest LEqual
        Pass
        {
            Name "Unlit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Main_ST;
                float _UnScaledTime;
                half _Speed;
                half4 _Color;
                half4 _RendererColor;
                half4 _Flip;
            CBUFFER_END
            TEXTURE2D(_Main); SAMPLER(sampler_Main);
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _Main);
                OUT.color = IN.color;
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                float t = _UnScaledTime * _Speed;
                float2 uv = IN.uv + float2(t * 0.5, t * 0.5);
                half4 texCol = SAMPLE_TEXTURE2D(_Main, sampler_Main, uv);
                half4 tint = _Color * _RendererColor * IN.color;
                return half4(texCol.rgb * tint.rgb, texCol.a * tint.a);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

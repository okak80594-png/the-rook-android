Shader "Custom/ExactColorSwap"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _OriginalColor ("Original Color", Color) = (1,1,1,1)
        _TargetColor ("Target Color", Color) = (1,1,1,1)
        _Tolerance ("Tolerance", Range(0,0.01)) = 0.001
        _Color ("Color", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Color) = (1,1,1,1)
        [HideInInspector] _Speed ("Speed", Float) = 0.5
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest LEqual
        Pass
        {
            Name "SpriteColorSwap"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _OriginalColor;
                half4 _TargetColor;
                half _Tolerance;
                half4 _Color;
                half4 _RendererColor;
                half4 _Flip;
                half _Speed;
                half _EnableExternalAlpha;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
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
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color;
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half4 tint = _Color * _RendererColor * IN.color;
                half3 col = texCol.rgb;
                half d = distance(col, _OriginalColor.rgb);
                half tol = max(_Tolerance, 0.00001) + 0.0005;
                half mask = step(d, tol);
                col = lerp(col, _TargetColor.rgb, mask);
                half alpha = texCol.a * tint.a;
                clip(alpha - 0.003);
                return half4(col * tint.rgb, alpha);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

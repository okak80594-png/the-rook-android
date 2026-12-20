Shader "Shader Graphs/PixelOutline"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Main Texture", 2D) = "white" {}
        _OutlineThickness ("Outline Thickness", Float) = 1
        _OutlineColor ("Outline Color", Color) = (0,0,0,1)
        [Toggle] CORNERS ("Sample Corners", Float) = 0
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
        float4 _MainTex_TexelSize;
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _OutlineColor;
            half _OutlineThickness;
            half CORNERS;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                half4 mainCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half outlineAlpha = 0.0;
                half th = max(_OutlineThickness, 0.0);
                if (th > 0.0001)
                {
                    float2 off = _MainTex_TexelSize.xy * (0.5 + th * 1.25);
                    float2 o1 = float2(off.x, 0.0);
                    float2 o2 = float2(0.0, off.y);
                    float2 o3 = float2(off.x, off.y);
                    float2 o4 = float2(off.x, -off.y);
                    outlineAlpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + o1).a;
                    outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - o1).a);
                    outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + o2).a);
                    outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - o2).a);
                    outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + o3).a);
                    outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - o3).a);
                    outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + o4).a);
                    outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - o4).a);
                }
                half alpha = max(mainCol.a, outlineAlpha);
                clip(alpha - 0.05);
                half useMain = step(0.05, mainCol.a);
                half3 col = lerp(_OutlineColor.rgb, mainCol.rgb, useMain);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

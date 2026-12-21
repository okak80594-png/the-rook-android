Shader "Shader Graphs/PixelOutline"
{
    Properties
    {
        [PerRendererData] [NoScaleOffset] _MainTex ("Main Texture", 2D) = "white" {}
        _OutlineThickness ("Outline Thickness", Float) = 1
        _OutlineColor ("Outline Color", Color) = (1,1,1,1)
        [Toggle] CORNERS ("Sample Corners", Float) = 0
        _Color ("Color", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Color) = (1,1,1,1)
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
            Name "SpriteOutline"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                half _OutlineThickness;
                half CORNERS;
                half4 _Color;
                half4 _RendererColor;
                half4 _Flip;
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
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                half4 mainCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half4 tint = _Color * _RendererColor * IN.color;
                half mainA = mainCol.a;

                half outlineAlpha = 0.0;
                half th = _OutlineThickness;
                if (th > 0.0001)
                {
                    float widthPx = clamp(th * 100.0, 1.0, 8.0);
                    float2 off = _MainTex_TexelSize.xy * widthPx;
                    float2 o1 = float2(off.x, 0.0);
                    float2 o2 = float2(0.0, off.y);
                    outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + o1).a);
                    outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - o1).a);
                    outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + o2).a);
                    outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - o2).a);
                    if (CORNERS > 0.5)
                    {
                        float2 o3 = float2(off.x, off.y);
                        float2 o4 = float2(off.x, -off.y);
                        outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + o3).a);
                        outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - o3).a);
                        outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + o4).a);
                        outlineAlpha = max(outlineAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - o4).a);
                    }
                }

                half mainMask = step(0.01, mainA);
                half outlineMask = step(0.01, outlineAlpha) * (1.0 - mainMask);
                half alpha = max(mainA * tint.a, outlineMask * _OutlineColor.a);
                clip(alpha - 0.003);
                half3 mainRGB = mainCol.rgb * tint.rgb;
                half3 outRGB = _OutlineColor.rgb * tint.rgb;
                half3 rgb = lerp(outRGB, mainRGB, mainMask);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

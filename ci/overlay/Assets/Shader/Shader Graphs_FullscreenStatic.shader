Shader "Shader Graphs/FullscreenStatic"
{
    Properties
    {
        _Blending ("Static Blending", Range(0,1)) = 1
        _Speed ("Static Speed", Float) = 0.001
        _Resolution ("Fog Resolution Scale", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "FullscreenStatic"
            ZWrite Off
            ZTest Always
            Cull Off
            Blend Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Blending;
                half _Speed;
                half _Resolution;
            CBUFFER_END
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord.xy;
                half4 screenCol = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                half blending = saturate(_Blending);
                if (blending <= 0.0001)
                {
                    return half4(screenCol.rgb, 1.0);
                }
                float resScale = max(_Resolution, 0.05);
                float2 grid = floor(uv * _ScreenParams.xy * resScale * 0.5);
                float t = _Time.y * max(_Speed, 0.001);
                float n1 = frac(sin(dot(grid + float2(t, -t), float2(12.9898, 78.233))) * 43758.5453);
                float n2 = frac(sin(dot(grid * 0.5 + float2(-t, t * 1.7), float2(39.346, 11.135))) * 24634.6345);
                half noise = saturate(n1 + n2) * 0.5 + n1 * 0.5;
                half3 staticCol = half3(noise, noise, noise);
                return half4(lerp(screenCol.rgb, staticCol, blending), 1.0);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

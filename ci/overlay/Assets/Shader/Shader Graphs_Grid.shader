Shader "Shader Graphs/Grid"
{
    Properties
    {
        _ColorA ("Checker Color A", Color) = (1,1,1,1)
        _ColorB ("Checker Color B", Color) = (0,0,0,1)
        _Checker_Frequency ("Checker Frequency", Vector) = (1,1,0,0)
        _Clipping ("Clipping", Range(0,1)) = 0.5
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
            half4 _ColorA;
            half4 _ColorB;
            float4 _Checker_Frequency;
            half _Clipping;
        CBUFFER_END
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
                float2 cell = floor(IN.uv * _Checker_Frequency.xy);
                float parity = fmod(abs(cell.x + cell.y), 2.0);
                half3 col = lerp(_ColorA.rgb, _ColorB.rgb, step(0.5, parity));
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

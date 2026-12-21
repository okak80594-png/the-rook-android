Shader "Shader Graphs/Decal"
{
    Properties
    {
        [NoScaleOffset] Base_Map ("Base Map", 2D) = "white" {}
        [NoScaleOffset] [Normal] Normal_Map ("Normal Map", 2D) = "bump" {}
        Normal_Blend ("Normal Blend", Float) = 0.5
        [HideInInspector] _DrawOrder ("Draw Order", Range(-50,50)) = 0
        [HideInInspector] _DecalMeshBiasType ("DecalMesh BiasType", Float) = 0
        [HideInInspector] _DecalMeshDepthBias ("DecalMesh DepthBias", Float) = 0
        [HideInInspector] _DecalMeshViewBias ("DecalMesh ViewBias", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "DecalProjectorForwardEmissive"
            Tags { "LightMode"="DecalProjectorForwardEmissive" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half Normal_Blend;
            CBUFFER_END
            TEXTURE2D(Base_Map); SAMPLER(samplerBase_Map);
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(Base_Map, samplerBase_Map, IN.uv);
                clip(c.a - 0.01);
                return half4(c.rgb, c.a);
            }
            ENDHLSL
        }
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}

Shader "Custom/Masked and Layered Diffuse" {
	Properties {
		_Color ("Main Color", Color) = (1,1,1,1)
		_SecondTex ("Secondary (RGB) Trans (A)", 2D) = "black" {}
		_MainTex ("Base (RGB) Trans (A)", 2D) = "white" {}
		_Mask ("Mask (RGB) Trans (A)", 2D) = "white" {}
		_Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
	}
	SubShader {
		Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
		LOD 200
		Cull Off

		CGPROGRAM
		#pragma surface surf Lambert alphatest:_Cutoff addshadow
		#pragma target 3.0

		sampler2D _MainTex;
		sampler2D _SecondTex;
		sampler2D _Mask;
		fixed4 _Color;

		struct Input {
			float2 uv_MainTex;
		};

		void surf (Input IN, inout SurfaceOutput o) {
			fixed4 main = tex2D(_MainTex, IN.uv_MainTex);
			fixed4 second = tex2D(_SecondTex, IN.uv_MainTex);
			fixed4 mask = tex2D(_Mask, IN.uv_MainTex);
			fixed3 c = main.rgb * _Color.rgb + second.rgb;
			o.Albedo = c;
			o.Alpha = main.a * mask.a * _Color.a;
		}
		ENDCG
	}
	Fallback "Legacy Shaders/Transparent/Cutout/VertexLit"
}

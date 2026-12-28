Shader "Custom/Masked and Layered Diffuse" {
	Properties {
		_Color ("Main Color", Color) = (1,1,1,1)
		_MainTex ("Base (RGB)", 2D) = "white" {}
		_SecondTex ("Secondary (RGBA)", 2D) = "white" {}
		_Mask ("Mask (A)", 2D) = "white" {}
		_Cutoff ("Alpha cutoff", Range(0,1)) = 0.5
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		LOD 200
		Cull Back
		ZWrite On
		CGPROGRAM
		#pragma surface surf Lambert
		#pragma target 3.0
		sampler2D _MainTex;
		sampler2D _SecondTex;
		sampler2D _Mask;
		fixed4 _Color;
		float _Cutoff;
		struct Input {
			float2 uv_MainTex;
			float2 uv_SecondTex;
			float2 uv_Mask;
		};
		void surf (Input IN, inout SurfaceOutput o) {
			fixed4 mainCol = tex2D(_MainTex, IN.uv_MainTex);
			fixed4 secondCol = tex2D(_SecondTex, IN.uv_SecondTex);
			fixed4 maskCol = tex2D(_Mask, IN.uv_Mask);
			// Mask alpha 1 -> wall (_MainTex), mask alpha 0 -> door/window layer (_SecondTex).
			fixed4 c = lerp(secondCol, mainCol, maskCol.a) * _Color;
			// Door/window textures use their alpha channel as a cutout shape.
			clip(c.a - _Cutoff);
			o.Albedo = c.rgb;
			o.Alpha = 1.0;
		}
		ENDCG
	}
	Fallback "Diffuse"
}

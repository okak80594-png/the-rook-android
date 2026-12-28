Shader "Custom/TransparentVertexShader" {
	Properties {
		_MainColor ("Main Color", Vector) = (1,1,1,1)
		_Base ("Base (RGB)", 2D) = "white" {}
		_DeformAmount ("Deform Amount", Range(0, 5)) = 0.01
		_RandomSeed ("Random Seed", Float) = 0
		_TimeScale ("Time Scale", Float) = 1
		_Speed ("Color Change Speed", Float) = 1
		_Intensity ("Color Intensity", Range(0, 1)) = 1
		_TimeOffset ("Time Offset", Float) = 0
		_Color ("Tint Color", Vector) = (1,1,1,1)
		_ColorImpact ("Color Impact", Range(0, 1)) = 0.01
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
		LOD 200
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
		Cull Off
		Pass {
			Tags { "LightMode"="ForwardBase" }
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_fog
			#include "UnityCG.cginc"
			sampler2D _Base;
			float4 _Base_ST;
			float4 _MainColor;
			float4 _Color;
			float _DeformAmount;
			float _RandomSeed;
			float _TimeScale;
			float _Speed;
			float _Intensity;
			float _TimeOffset;
			float _ColorImpact;
			struct appdata {
				float4 vertex : POSITION;
				float3 normal : NORMAL;
				float2 texcoord : TEXCOORD0;
			};
			struct v2f {
				float4 pos : SV_POSITION;
				float2 uv : TEXCOORD0;
				float3 worldPos : TEXCOORD1;
				UNITY_FOG_COORDS(2)
			};
			v2f vert (appdata v) {
				v2f o;
				float4 wp = mul(unity_ObjectToWorld, v.vertex);
				float t = _Time.y * _TimeScale * _Speed + _TimeOffset + _RandomSeed;
				float wave = (sin(wp.x * 1.7 + t) + cos(wp.z * 1.3 + t * 0.8)) * 0.5 * _DeformAmount;
				float3 wn = UnityObjectToWorldNormal(v.normal);
				wp.xyz += wn * wave;
				o.worldPos = wp.xyz;
				o.pos = mul(UNITY_MATRIX_VP, wp);
				o.uv = TRANSFORM_TEX(v.texcoord, _Base);
				UNITY_TRANSFER_FOG(o, o.pos);
				return o;
			}
			fixed4 frag (v2f i) : SV_Target {
				fixed4 tex = tex2D(_Base, i.uv);
				fixed3 tint = _Color.rgb * _MainColor.rgb;
				float pulse = 0.75 + 0.25 * sin(_Time.y * _Speed + _TimeOffset);
				float glow = 1.0 + _ColorImpact * _Intensity * 2.0 * pulse;
				fixed4 col = fixed4(tex.rgb * tint * glow + _Color.rgb * _ColorImpact * _Intensity * pulse, tex.a * _Color.a * _MainColor.a + _ColorImpact * _Intensity);
				col.rgb = lerp(col.rgb, _Color.rgb, _ColorImpact * _Intensity * 0.35);
				UNITY_APPLY_FOG(i.fogCoord, col);
				return col;
			}
			ENDCG
		}
	}
	Fallback "Transparent/Diffuse"
}

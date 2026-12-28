Shader "UI/WaveThingy" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_Speed ("Wave Speed", Float) = 1
		_Frequency ("Wave Frequency", Float) = 10
		_Amplitude ("Wave Amplitude", Float) = 0.02
	}
	SubShader {
		Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
		Cull Off
		Lighting Off
		ZWrite Off
		ZTest [unity_GUIZTestMode]
		Blend SrcAlpha OneMinusSrcAlpha
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			#include "UnityUI.cginc"
			sampler2D _MainTex;
			float4 _MainTex_ST;
			float _Speed;
			float _Frequency;
			float _Amplitude;
			struct appdata_t {
				float4 vertex : POSITION;
				float4 color : COLOR;
				float2 texcoord : TEXCOORD0;
			};
			struct v2f {
				float4 vertex : SV_POSITION;
				fixed4 color : COLOR;
				float2 texcoord : TEXCOORD0;
				float4 worldPosition : TEXCOORD1;
			};
			v2f vert (appdata_t v) {
				v2f o;
				o.worldPosition = mul(unity_ObjectToWorld, v.vertex);
				o.vertex = UnityObjectToClipPos(v.vertex);
				float wave = sin(v.texcoord.x * _Frequency + _Time.y * _Speed) * _Amplitude;
				o.vertex.y += wave * o.vertex.w;
				o.color = v.color;
				o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
				return o;
			}
			fixed4 frag (v2f i) : SV_Target {
				fixed4 col = tex2D(_MainTex, i.texcoord) * i.color;
				col.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
				return col;
			}
			ENDCG
		}
	}
}

Shader "LastLord/Cutout" {
Properties { _MainTex ("Sheet",2D)="white"{} _Tint ("Tint",Color)=(1,1,1,1) _Mode ("Shape",Float)=0 }
SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
 sampler2D _MainTex;
 float4 _Tint; float _Mode;
 v2f vert(appdata_base v){ v2f o; o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o; }
 float4 frag(v2f i):SV_Target {
   float r=length(i.uv-.5)*2;
   if(_Mode>2.5)return float4(_Tint.rgb,_Tint.a*pow(saturate(1-r),2));
   if(_Mode>1.5)return float4(_Tint.rgb,_Tint.a*smoothstep(.72,.88,r)*(1-smoothstep(.88,1,r)));
   if(_Mode>.5)return float4(_Tint.rgb,_Tint.a*(1-smoothstep(.35,1,r)));
   return tex2D(_MainTex,i.uv)*_Tint;
 }
 ENDCG
 }
}
}

Shader "LastLord/Facets" {
 Properties { _Tint ("Tint",Color) = (1,1,1,1) }
 SubShader { Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 fixed4 _Tint;
 struct input {float4 v:POSITION; float3 n:NORMAL; fixed4 c:COLOR;};
 struct output {float4 pos:SV_POSITION; fixed4 c:COLOR;};
 output vert(input a){
   output o; o.pos=UnityObjectToClipPos(a.v);
   float3 n=UnityObjectToWorldNormal(a.n);
   float light=saturate(dot(n,normalize(float3(-.55,.84,-.38))));
   o.c=a.c*_Tint*float4(float3(.61,.65,.76)+float3(.54,.48,.35)*light,1);
   return o;
 }
 fixed4 frag(output i):SV_Target { return i.c; }
 ENDCG
 } }
}

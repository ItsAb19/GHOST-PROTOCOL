Shader "GhostProtocol/MortuaryEvidence" {
 Properties { _Color ("Tint",Color)=(1,1,1,1) _Fill ("Fill",Float)=0.4 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct data { float4 p:SV_POSITION; float3 n:TEXCOORD0; float3 w:TEXCOORD1; };
 fixed4 _Color;float _Fill;
 data vert(appdata_base i){
  data o; o.p=UnityObjectToClipPos(i.vertex);o.n=UnityObjectToWorldNormal(i.normal);o.w=mul(unity_ObjectToWorld,i.vertex).xyz;return o;
 }
 fixed4 frag(data i):SV_Target{
  float k=saturate(dot(normalize(i.n),normalize(float3(-.42,.86,.3))));
  float weave=.963+.018*sin(i.w.x*450)+.019*sin(i.w.z*355);
  float3 col=_Color.rgb*float3(.84,.96,1)*(_Fill*(.36+.64*k))*weave;
  #ifdef UNITY_COLORSPACE_GAMMA
   col=sqrt(max(.001,col*_Color.rgb));
  #endif
  return fixed4(col,1);
 }
 ENDCG
 }
 }
}

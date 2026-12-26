Shader "GhostProtocol/WardBlood" {
 Properties {
 _MainTex("Stain",2D)="white"{}
 _Reveal("Spread",Float)=1
 _Floor("Floor",Float)=0
 _RowX("X",Vector)=(1,0,0,0)
 _RowY("Y",Vector)=(0,1,0,0)
 _Centre("Centre",Vector)=(0,0,1,1)
 }
 SubShader {
 Tags {"Queue"="Transparent+3" "RenderType"="Transparent" "DisableBatching"="True"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 Offset -2,-2
 ZWrite Off
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _RowX,_RowY,_Centre;
 float _Floor,_Reveal;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float3 world:TEXCOORD2;};
 V vert(appdata_base v){
 V o;
 o.pos=UnityObjectToClipPos(v.vertex);
 o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
 o.n=UnityObjectToWorldNormal(v.normal);
 o.uv=lerp((float2(dot(_RowX,v.vertex),dot(_RowY,v.vertex))-_Centre.xy)/_Centre.zw+.5,v.texcoord.xy,_Floor);
 return o;
 }
 half4 frag(V i):SV_Target{
 half4 b=tex2D(_MainTex,saturate(i.uv));
 clip(_Reveal*1.35-length((i.uv-float2(.48,.64))*float2(.8,1.5))-.13*(1-b.a));
 clip(b.a-.035);
 float3 N=normalize(i.n);
 float3 light=min(1.25,.82+max(0,ShadeSH9(float4(N,1))));
 float gloss=pow(saturate(dot(N,normalize(float3(.32,.38,.1)+normalize(_WorldSpaceCameraPos-i.world)))),32);
 return half4(b.rgb*light+gloss*.023*b.a,b.a);
 }
 ENDCG
 }
 }
}

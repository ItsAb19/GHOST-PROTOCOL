Shader "GhostProtocol/Severed" {
 Properties { _Brass("Antique brass",Float)=0 }
 SubShader { Tags {"RenderType"="Opaque"}
 Pass { Tags {"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Brass;
 struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0;float3 n:TEXCOORD1;float3 col:COLOR;float3 p:TEXCOORD2; };
 V vert(appdata_full i){
 V o;o.pos=UnityObjectToClipPos(i.vertex);o.world=mul(unity_ObjectToWorld,i.vertex).xyz;o.n=UnityObjectToWorldNormal(i.normal);o.col=i.color.rgb;o.p=i.vertex.xyz;return o;
 }
 float hash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
 float noise(float3 p){float3 a=floor(p),u=frac(p);u=u*u*(3-2*u);float3 x=float3(1,0,0),y=x.zxy,z=y.zxy;
 return lerp(lerp(lerp(hash(a),hash(a+x),u.x),lerp(hash(a+y),hash(a+y+x),u.x),u.y),lerp(lerp(hash(a+z),hash(a+z+x),u.x),lerp(hash(a+y+z),hash(a+y+x+z),u.x),u.y),u.z);}
 half4 frag(V i):SV_Target{
 float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.world);
 float3 l=normalize(v+float3(-.68,.92,-.2));
 float f=noise(i.p*450),d=noise(i.p*109)*.68+f*.32;
 float3 c=i.col;
 #ifndef UNITY_COLORSPACE_GAMMA
 c=GammaToLinearSpace(c);
 #endif
 if(_Brass>.5)c=lerp(float3(.063,.023,.009),float3(.66,.35,.082),smoothstep(.33,.55,d));
 float3 lit=max(0,ShadeSH9(float4(n,1)))+.14+.81*saturate(dot(n,l));
 float glint=pow(saturate(dot(normalize(v+l),n)),34);
 float rim=pow(1-saturate(dot(n,v)),3);
 return float4(c*lit*(.79+.36*f)+glint*lerp(.14,.84*d,_Brass)+rim*float3(.044,.061,.069),1);
 }
 ENDCG
 }
 }
}

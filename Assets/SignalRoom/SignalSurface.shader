Shader "Ghost/SignalSurface" {
 Properties { _MainTex("Albedo",2D)="white"{} _Color("Colour",Color)=(1,1,1,1) _Cut("Antenna",Float)=100 _Flat("Emission",Float)=0 _Skin("Porcelain",Float)=0 }
 SubShader { Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_ST,_Color;
 float _Cut,_Flat,_Skin;
 struct Out {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float2 uv:TEXCOORD1; float3 world:TEXCOORD2;};
 Out vert(appdata_base i){
 Out o; o.pos=UnityObjectToClipPos(i.vertex);o.n=UnityObjectToWorldNormal(i.normal);
 o.uv=TRANSFORM_TEX(i.texcoord,_MainTex);o.world=mul(unity_ObjectToWorld,i.vertex).xyz;return o;
 }
 float hash(float2 p){ return frac(sin(dot(p,float2(127.1,311.7)))*43758.545); }
 float grain(float2 p){
    float2 f=frac(p);p=floor(p);f=f*f*(3-2*f);
    return lerp(lerp(hash(p),hash(p+float2(1,0)),f.x),lerp(hash(p+float2(0,1)),hash(p+1),f.x),f.y);
 }
 half4 frag(Out i):SV_Target {
 clip(_Cut-i.world.y);
 float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.world);
 float3 light=normalize(float3(.4,1,-.4));
 float diffuse=.42+.61*saturate(dot(n,light))+.24*abs(dot(v,n));
 float rim=pow(1-saturate(abs(dot(v,n))),3);
 float3 rgb=tex2D(_MainTex,i.uv).rgb*_Color.rgb;
 if(_Skin>.5){
    float2 uv=i.uv*float2(40,25);
    float m=grain(uv*.3)+.46*grain(uv*2)+.21*grain(uv*6);
    float veins=smoothstep(.43,.5,abs(frac(m+.41*grain(uv*1.3))-.5));
    rgb*=lerp(float3(.21,.09,.08),float3(1.2,1.13,1.04),saturate(m))*(1-.21*veins);
    diffuse=.16+.91*saturate(dot(n,normalize(float3(-.54,.8,-.3))))+.17*rim;
 }
 return half4(lerp(rgb*diffuse+rim*.035,rgb,_Flat),1);
 }
 ENDCG
 }}
}


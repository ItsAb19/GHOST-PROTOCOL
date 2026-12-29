Shader "Ghost/SignalSurface" {
 Properties { _MainTex("Albedo",2D)="white"{} _Color("Colour",Color)=(1,1,1,1) _Cut("Antenna",Float)=100 _Flat("Emission",Float)=0 _Stain("Stain",Float)=0 _Skin("Skin",Float)=0 _Mirror("Mirror",Float)=0 _Portal("Portal",Float)=10000 _BumpMap("Normal",2D)="bump"{} }
 SubShader { Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_ST,_Color;
 sampler2D _BumpMap;
 float _Stain,_Cut,_Flat,_Skin,_Mirror,_Portal;
 struct Out {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float2 uv:TEXCOORD1; float3 world:TEXCOORD2;float4 tangent:TEXCOORD3;};
 Out vert(appdata_full i){
 Out o; o.pos=UnityObjectToClipPos(i.vertex);o.n=UnityObjectToWorldNormal(i.normal);
 o.tangent=float4(UnityObjectToWorldDir(i.tangent.xyz),i.tangent.w*unity_WorldTransformParams.w);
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
 if(_Stain>.5){
    float2 q=i.uv-.5;
    q.x+=.11*q.y;
    float grit=grain(q*14)*.7+grain(q*49)*.3;
    float jaw=length(q*float2(1.3-.65*q.y,1));
    float socket=length(float2(abs(q.x)-.135,q.y-.07-.18*abs(q.x))*float2(1,1.64));
    float mouth=length((q+float2(.023,.18))*float2(1.65,1));
    float hollow=min(socket-.088,mouth-.14);
    clip(.285-jaw+.36*(grit-.36));
    return half4(rgb*(.10+smoothstep(-.03,.025,hollow+.047*(grit-.5))*(.62+1.55*grit)),1);
 }
 if(_Skin>.5){
    clip(_Portal-i.world.z);
    float3 t=i.tangent.xyz;
    float3 normal=UnpackNormal(tex2D(_BumpMap,i.uv));
    n=normalize(n*normal.z+t*normal.x+cross(n,t)*i.tangent.w*normal.y);
    float3 key=normalize(float3(-.53,.72,-.62));
    float3 cold=float3(.72,.94,1.05);
    float value=dot(rgb,float3(.30,.59,.11));
    rgb=lerp(rgb,value*cold,.38);
    float gloss=pow(saturate(dot(n,normalize(key+v))),36);
    rgb*=.32+1.18*saturate(dot(n,key));
    rgb+=cold*(rim*.065+gloss*(_Skin>2.5?.7:.07));
    return half4(rgb,1);
 }
 if(_Mirror>.5){
    float3 r=reflect(-v,n);
    float strip=smoothstep(.87,.99,abs(r.y+.32*r.x));
    return half4(rgb*(.12+.72*saturate(r.y)+strip+rim*.4),1);
 }
 return half4(lerp(rgb*diffuse+rim*.035,rgb,_Flat),1);
 }
 ENDCG
 }}
}

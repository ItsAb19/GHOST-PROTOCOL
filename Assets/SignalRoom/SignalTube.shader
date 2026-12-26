Shader "Ghost/SignalTube" {
 Properties { _MainTex ("Camera",2D)="black"{} _Static("Snow",Float)=0 _Broken("Glass",Float)=0 }
 SubShader { Tags {"Queue"="Geometry+10"} Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Static,_Broken;
 float noise(float2 uv){return frac(sin(dot(uv,float2(12.9898,78.233)))*43758.545);}
 half4 frag(v2f_img i):SV_Target{
 float2 p=i.uv-.5;
 float2 d=abs(p)-.406;
 clip(.093-length(max(d,0)));
 float grain=noise(floor(i.uv*float2(475,345))+floor(_Time.y*45));
 if(_Broken>.5){
 float a=atan2(p.y,p.x),r=length(p);
 float ray=abs(frac(a*3.82+.035*sin(r*92))-.5);
 float edge=max(abs(p.x),abs(p.y));
 float jag=.404+.055*sin(floor(a*6.2)*89)+.039*cos(a*43);
 float glass=step(jag,edge);
 float crack=step(ray,.022)+step(abs(edge-jag),.006);
 return half4(lerp(float3(.003,.005,.007),float3(.09,.14,.15)*(1+sin(a*29))+crack*.55,glass),1);
 }
 float2 uv=p*(.976+.065*dot(p,p))+.5;
 float3 src=tex2D(_MainTex,uv).rgb;
 float l=dot(src,float3(.299,.587,.114));
 float3 col=lerp(src,l*float3(.80,1.04,.94),.59);
 col=lerp(col+.024*grain,grain.xxx,_Static);
 col*= (1-.48*dot(p,p))*(.93+.07*sin(i.uv.y*1120));
 return half4(col,1);
 }
 ENDCG
 }}
}

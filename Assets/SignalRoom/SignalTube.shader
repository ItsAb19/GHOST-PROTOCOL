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
 // Split the rim into irregular radial shards with branching impact lines.
 float a=atan2(p.y,p.x+.00001)*4.774648;
 float sector=floor(a), f=frac(a);
 float seed=noise(float2(sector,4));
 float edge=max(abs(p.x),abs(p.y));
 float jag=lerp(.29+.17*seed,.32+.134*noise(float2(sector+1,4)),f);
 jag+=min(f,1-f)*(.23*seed-.095);
 float depth=edge-jag;
 float main=abs(frac(a+.12*abs(depth)*sin(sector*34)+.024*sin(edge*87))-.5);
 float branch=abs(f-.54-(edge-.412)*lerp(-9,9,seed));
 float fissure=min(abs(depth),.085*min(main,branch));
 float crack=1-smoothstep(.0005,.0035,fissure);
 float3 tint=float3(.065,.113,.128)*(.45+seed+step(.47,edge)*.5);
 return half4(lerp(float3(.002,.004,.006),tint+crack*float3(.47,.63,.68),step(0,depth)),1);
 }
 float2 uv=p*(.976+.065*dot(p,p))+.5;
 float band=frac(uv.y+_Time.y*.73);
 uv.x+=_Static*.036*(noise(float2(floor(uv.y*132),floor(_Time.y*23)))-.5);
 float3 src=tex2D(_MainTex,uv).rgb;
 float l=dot(src,float3(.299,.587,.114));
 float3 col=lerp(src,l*float3(.80,1.04,.94),.59);
 col=lerp(col*1.12+.016*grain,grain.xxx*(.58+.32*smoothstep(.53,.87,band)),_Static);
 float bevel=length(max(d,0));
 col*=1-.49*smoothstep(.064,.094,bevel);
 col+=float3(.033,.044,.051)*smoothstep(.28,.49,p.y)*saturate(.65-p.x);
 col+=.012*smoothstep(.94,1,band);
 col*= (1-.48*dot(p,p))*(.93+.07*sin(i.uv.y*1120));
 return half4(col,1);
 }
 ENDCG
 }}
}

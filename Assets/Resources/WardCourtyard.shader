Shader "GhostProtocol/WardCourtyard" {
 Properties { _Opened("Reveal",Float)=0 }
 SubShader {
 Tags { "RenderType"="Opaque" "DisableBatching"="True" }
 Pass {
 Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Opened;
 struct InputVertex {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;float2 uv:TEXCOORD0;};
 struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;float kind:TEXCOORD2;};
 V vert(InputVertex v){
    V o;o.pos=UnityObjectToClipPos(v.vertex);o.p=v.vertex.xyz;o.n=v.normal;o.c=v.color;o.kind=v.uv.x;return o;
 }
 float hash(float2 q){
    float3 h=frac(q.xyx*float3(.11369,.13787,.09987));
    h+=dot(h,h.yzx+19.19);
    return frac((h.x+h.y)*h.z);
 }
 float yardNoise(float2 p){
    float2 f=frac(p),k=floor(p);
    f=f*f*(3-2*f);
    return lerp(lerp(hash(k),hash(k+float2(1,0)),f.x),
        lerp(hash(k+float2(0,1)),hash(k+1),f.x),f.y);
 }
 float mist(float2 q){
    return .56*yardNoise(q)+.28*yardNoise(q*2.19+5)+.16*yardNoise(q*5.73);
 }
 float rain(float2 q,float t){
    q.x+=q.y*.135;
    q*=float2(46,4.2);
    float column=hash(float2(floor(q.x),3.71));
    q.y+=t*(8+column*6);
    float2 f=frac(q)-.5;
    float id=hash(floor(q));
    return step(.74,id)*saturate(1-abs(f.x+.6*(id-.87))*18)*saturate(1-abs(f.y)*3.2);
 }
 float3 pavement(float3 p,float3 ray,float lamp){
    float2 q=p.xz;
    float2 uv=q*float2(1.3,1.12);
    float2 edge=abs(frac(uv)-.5);
    float seam=smoothstep(.482,.499,max(edge.x,edge.y));
    float grit=yardNoise(q*140);
    float damp=mist(q*1.2);
    float wet=smoothstep(.39,.66,damp+grit*.08);
    float pool=exp(-.26*dot(q-float2(.33,5.9),q-float2(.33,5.9)));
    float3 base=float3(.085,.104,.12)*(.49+.47*damp+.16*grit+.15*hash(floor(uv)));
    base*=1-.48*seam;
    base+=float3(.18,.215,.19)*lamp*pool*(.55+.45*grit);
    float2 wobble=float2(yardNoise(q*float2(6,67))-.5,yardNoise(q*34)-.5);
    float x=q.x+ray.x*max(0,5.9-q.y)+wobble.x*.69;
    float glare=exp(-abs(x-.33)*3.6)*saturate((6.1-q.y)*.62);
    float glint=exp(-abs(abs(q.x+ray.x*(28-q.y)+wobble.x*.53)-2.04)*5)*saturate(28-q.y)*saturate((q.y-18)*.16);
    base+=(glare*float3(.55,.72,.68)*lamp+glint*float3(.64,.11,.048))*(.19+.81*wet)*(.45+.55*grit);
    float2 cell=q*2.6;
    float a=frac(_Time.y*1.44+hash(floor(cell)));
    float ripple=abs(length(frac(cell)-.5)-.42*a);
    base+=.085*wet*(1-a)*saturate(1-38*ripple);
    float2 beacon=float2(abs(q.x)-3.7,clamp(round((q.y-8)/4.25),0,4)*4.25+8-q.y);
    base+=float3(.26,.031,.014)*exp(-1.54*length(beacon));
    float2 shadow=(q-float2(1.22,4.59))*float2(1.48,1.12);
    base*=1-.79*exp(-2*dot(shadow,shadow));
    base*=lerp(.32,1,smoothstep(0,.8,q.y));
    return base*lerp(1,.55,smoothstep(1.75,2.2,abs(q.x)));
 }
 half4 frag(V i):SV_Target{
    float3 p=i.p;
    float3 cam=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos.xyz,1)).xyz;
    float3 ray=normalize(p-cam);
    float t=_Time.y-_Opened;
    float k=floor(i.kind+.5);
    float lamp=.97+.03*sin(t*73);
    if((t>1.51 && t<1.59)||(t>3.13 && t<3.43)||frac(t*.17)>.989)lamp=.015;
    if(k==6 && t>3.24)discard;
    float3 cold=float3(.31,.425,.48);
    float3 col;
    if(k==1){
        if(p.z<.07)discard;
        float2 q=ray.xz/(.15+max(.02,ray.y));
        float clouds=mist(q*2+float2(t*.035,0));
        col=lerp(cold*.62,float3(.03,.046,.082),saturate(ray.y*1.55));
        float moon=length(ray-normalize(float3(-.31,.38,1)));
        col+=(.57*exp(-moon*11)+.69*(1-smoothstep(.047,.049,moon)))*float3(.82,.94,1);
        col*=.5+.64*clouds;
    }else if(k==2){
        col=pavement(p,ray,lamp);
    }else{
        float3 n=normalize(i.n+float3(0,.00001,0));
        float3 bulb=float3(.33,4.1,5.9)-p;
        float light=lamp*max(0,dot(n,normalize(bulb)))/(1+.28*dot(bulb,bulb));
        float rim=pow(1-saturate(abs(dot(n,ray))),3);
        float fleck=yardNoise(p.xy*46+p.z*5);
        col=i.c.rgb*(.24+.25*saturate(n.y)+light*3.3)*(.78+.32*fleck);
        col+=rim*float3(.086,.12,.13);
        if(k==5){
            float2 brick=p.xy*float2(2.9,6.7);
            brick.x+=.5*floor(brick.y);
            float2 e=frac(brick);
            col*=(.58+.54*hash(floor(brick)))*(1-.46*step(.95,max(e.x,e.y)));
        }
        if(k==6)col*=.49;
        if(k==7)col+=float3(.28,.34,.33)*lamp*pow(saturate(dot(n,normalize(normalize(bulb)-ray))),15);
        if(k==3)col=i.c.rgb;
        if(k==4)col=i.c.rgb*lamp;
    }
    float dist=min(34,length(p-cam));
    float fogBank=mist(ray.xy*float2(4,8)+float2(t*.054,0)+p.xz*.076);
    float low=exp(-max(0,p.y)*.87);
    float density=(.012+.033*low)*(.44+fogBank*1.12);
    float3 fog=cold*(.58+.45*fogBank);
    if(k!=1 && k!=3)col=lerp(col,fog,1-exp(-max(0,dist-3)*density));
    else if(k==1)col=lerp(col,fog,1-smoothstep(.015,.32,ray.y));
    // Light scattered in the damp air at the lamp and gate, masked by scene depth.
    if(ray.z>.01){
        float3 atLamp=cam+ray*((5.9-cam.z)/ray.z);
        float2 offset=atLamp.xy-float2(.33,4.1);
        float cone=saturate(1-abs(offset.x)/(.22+max(0,-offset.y)*.37));
        col+=lamp*float3(.63,.84,.78)*smoothstep(4.95,5.9,p.z)*saturate((5.9-cam.z)*2)*
            (.54*exp(-length(offset)*3.8)+.135*cone*cone*step(offset.y,0)*(.6+fogBank));
        float3 gate=cam+ray*((28-cam.z)/ray.z);
        float radius=length(float2(abs(gate.x)-2.04,gate.y-3.13));
        col+=float3(.77,.106,.04)*exp(-radius*3.1)*smoothstep(27,28,p.z);
        float2 rainUV=ray.xy/max(.35,ray.z);
        float streak=rain(rainUV,t)+rain(rainUV*1.63+17,t*.87);
        col+=streak*float3(.085,.112,.13)*smoothstep(.45,3,p.z);
    }
    #ifndef UNITY_COLORSPACE_GAMMA
    col=GammaToLinearSpace(saturate(col));
    #endif
    return half4(col,1);
 }
 ENDCG
 }
 }
}

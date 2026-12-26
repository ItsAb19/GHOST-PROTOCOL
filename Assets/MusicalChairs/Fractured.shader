Shader "Ghost/Fractured Mirror"
{
 Properties { _Tint ("Glass", Color) = (1,0.1,0.2,1) }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   float4 _Tint;
   struct v2f {
    float4 pos:SV_POSITION;
    float3 n:TEXCOORD0;
    float3 view:TEXCOORD1;
    float4 data:COLOR;
    UNITY_FOG_COORDS(2)
   };
   v2f vert(appdata_full v) {
    v2f o;
    // The feet stay planted as the body sways.
    float phase = _Time.y*1.7 + unity_ObjectToWorld._m03;
    float weight = smoothstep(.1,1.4,v.vertex.y);
    v.vertex.x += weight*.048*sin(phase);
    v.vertex.y += weight*.034*sin(phase*1.73);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.view=WorldSpaceViewDir(v.vertex);
    o.n=UnityObjectToWorldNormal(v.normal);
    o.data=v.color;
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
   }
   half4 frag(v2f i):SV_Target {
    float3 n=normalize(i.n), v=normalize(i.view);
    float3 r=reflect(-v,n);
    half4 sky=UNITY_SAMPLE_TEXCUBE(unity_SpecCube0,r);
    float3 env=DecodeHDR(sky,unity_SpecCube0_HDR);
    // Broken reflections of the high windows and ceiling lights.
    float panes=step(.42,abs(r.x))*step(.08,r.y)*step(r.y,.68)*step(.15,frac(r.z*4));
    float glint=pow(saturate(dot(r,normalize(float3(-.35,.78,.5)))),32);
    float edge=pow(1-abs(dot(v,n)),3);
    float3 glass=(_Tint.rgb+.035)*(0.24+env*.7+panes*.65+edge*.6+glint);
    float3 col=i.data.r*(glass+glint*.72+edge*.13)+i.data.g*float3(.83,.92,.92)+i.data.b*(_Tint.rgb*3+.3);
    // Zero vertex alpha marks enamel. Red carries root occlusion, green the tip gradient.
    if (i.data.a < .1) {
     float3 lightDir = normalize(float3(-.4,.75,.58));
     float diffuse = .32 + .47*saturate(dot(n,lightDir)) + .21*saturate(dot(n,v));
     float spec = pow(saturate(dot(n,normalize(lightDir+v))),27);
     float3 ivory = lerp(float3(.58,.46,.31),float3(.97,.99,1),saturate(i.data.g*1.7));
     col = i.data.r*(ivory*diffuse + spec*.43 + _Tint.rgb*(.055 + .19*edge));
    }
    half4 result=half4(col,1);
    UNITY_APPLY_FOG(i.fogCoord,result);
    return result;
   }
   ENDCG
  }
 }
 Fallback "Diffuse"
}



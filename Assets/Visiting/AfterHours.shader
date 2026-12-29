Shader "GhostProtocol/AfterHours" {
 Properties {
    _MainTex ("Cloth or skin",2D)="white"{}
    [Normal] _BumpMap ("Normal",2D)="bump"{}
    _OcclusionMap ("Cavity",2D)="white"{}
    _Tint ("Dye",Color)=(1,1,1,1)
    _Mode ("Surface",Float)=0
 }
 SubShader { Tags { "RenderType"="Opaque" }
 Pass {
    Cull Off
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma target 3.0
    #include "UnityCG.cginc"
    sampler2D _MainTex,_BumpMap,_OcclusionMap;
    float4 _Tint;
    float _Mode;
    struct Interp {
        float4 pos:SV_POSITION;
        float2 uv:TEXCOORD0;
        float3 normal:TEXCOORD1;
        float3 tangent:TEXCOORD2;
        float3 binormal:TEXCOORD3;
        float3 world:TEXCOORD4;
    };
    Interp vert(appdata_full v){
        Interp o;
        o.pos=UnityObjectToClipPos(v.vertex);
        o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
        o.uv=v.texcoord.xy;
        o.normal=UnityObjectToWorldNormal(v.normal);
        o.tangent=UnityObjectToWorldDir(v.tangent.xyz);
        o.binormal=cross(o.normal,o.tangent)*v.tangent.w*unity_WorldTransformParams.w;
        return o;
    }
    half4 frag(Interp i,half facing:VFACE):SV_Target {
        half4 tex=tex2D(_MainTex,i.uv);
        if(_Mode==1)clip(tex.a-.39);
        float3 nmap=UnpackNormal(tex2D(_BumpMap,i.uv));
        float3 n=normalize(i.normal*nmap.z+i.tangent*nmap.x+i.binormal*nmap.y);
        if(facing<0)n=-n;
        float3 v=normalize(_WorldSpaceCameraPos-i.world);
        // Cold practical over the centre aisle and a low, warm fill from the guard booth.
        float3 l=normalize(float3(11.26,3.48,-10.16)-i.world);
        float3 side=normalize(float3(-.78,.33,-.34));
        float edge=pow(1-saturate(dot(n,v)),3);
        float cavity=lerp(.23,1,tex2D(_OcclusionMap,i.uv).g);
        float3 diffuse=float3(.19,.196,.21)+float3(.69,.81,.78)*saturate(dot(n,l))
            +float3(.32,.20,.15)*saturate(dot(n,side))+.12*saturate(dot(n,v));
        float lum=dot(tex.rgb,float3(.299,.587,.114));
        float3 base=lerp(tex.rgb,lum.xxx,_Mode==1?.78:.21)*_Tint.rgb;
        float3 c=base*diffuse*cavity;
        float spec=pow(saturate(dot(n,normalize(l+v))),34);
        if(_Mode==2)c=c*.64+float3(.63,.71,.66)*pow(saturate(dot(n,v)),42)+spec*.4;
        else if(_Mode==3)c*=.58;
        else c+=float3(.84,.94,1)*(.058*edge+spec*(_Mode==1?.015:.084))*cavity;
        return half4(c,1);
    }
    ENDCG
 }
 }
}

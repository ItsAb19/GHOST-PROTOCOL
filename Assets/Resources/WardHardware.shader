Shader "GhostProtocol/WardHardware"
{
    Properties {
        _Color ("Finish", Color) = (1,1,1,1)
        _Enamel ("Enamel", Range(0,1)) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            float _Enamel;
            struct V { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 world:TEXCOORD1; };
            V vert(appdata_base i) {
                V o;
                o.pos=UnityObjectToClipPos(i.vertex);
                o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
                o.n=UnityObjectToWorldNormal(i.normal);
                return o;
            }
            half4 frag(V i):SV_Target {
                float3 n=normalize(i.n);
                float3 v=normalize(_WorldSpaceCameraPos.xyz-i.world);
                float3 l=normalize(float3(-.42,.76,.51)+v*.45);
                float facing=saturate(dot(v,n));
                float diffuse=saturate(dot(n,l));
                float highlight=pow(saturate(dot(n,normalize(l+v))),42);
                float fresnel=pow(1-facing,3);
                float gain=lerp(.23+.53*diffuse+.14*facing,.68+.32*facing,_Enamel);
                float shine=(.39*highlight+.12*fresnel)*lerp(1,.25,_Enamel);
                return half4(_Color.rgb*gain+shine,1);
            }
            ENDCG
        }
    }
    Fallback "Unlit/Color"
}

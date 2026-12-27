Shader "GhostProtocol/WardWatcherLight" {
    Properties { _Grip ("Gate pose", Float) = 0 }
    SubShader {
        Tags {"RenderType"="Opaque" "Queue"="Geometry"}
        Pass {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Grip;
            struct V {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float3 tint:COLOR;
                float3 localPos:TEXCOORD2;
            };
            V vert(appdata_full v){
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.tint=v.color.rgb;
                o.localPos=v.vertex.xyz;
                return o;
            }
            half4 frag(V i):SV_Target {
                // Only the static gate prop supplies forearms below the sleeves.
                if(_Grip>.5 && abs(i.localPos.x)>.41 && i.localPos.y<1.53)discard;
                float3 n=normalize(i.normal);
                float3 v=normalize(_WorldSpaceCameraPos.xyz-i.world);
                float key=saturate(dot(n,normalize(v+float3(.85,1.1,0))));
                float edge=pow(1-saturate(abs(dot(n,v))),3);
                float3 col=i.tint*(.37+.88*key)*float3(.82,.96,1);
                col+=edge*float3(.13,.18,.2);
                col+=saturate(-n.x)*float3(.22,.038,.016);
                #ifndef UNITY_COLORSPACE_GAMMA
                col=GammaToLinearSpace(saturate(col));
                #endif
                return half4(col,1);
            }
            ENDCG
        }
    }
}

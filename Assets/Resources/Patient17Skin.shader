Shader "GhostProtocol/Patient17" {
    Properties {
        _Grip("Grip", Range(0,1)) = 0
        _Pull("Gate pull", Float) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Grip, _Pull;
            struct Attributes {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float4 grip : TEXCOORD0;
                float3 gripNormal : TEXCOORD1;
            };
            struct V {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 localPos : TEXCOORD2;
                float4 tint : COLOR;
            };
            V vert(Attributes i) {
                V o;
                float3 p=i.vertex.xyz;
                o.localPos=p;
                float arm=i.grip.w;
                p+=i.grip.xyz*_Grip;
                // Both leaves shake towards the player, by less near the hinges.
                float hinge=1.65-abs(p.x+.0958);
                p.z+=_Pull*lerp(.23,hinge,arm);
                o.pos=UnityObjectToClipPos(float4(p,1));
                o.world=mul(unity_ObjectToWorld,float4(p,1)).xyz;
                o.normal=UnityObjectToWorldNormal(lerp(i.normal,i.gripNormal,_Grip));
                o.tint=i.color;
                return o;
            }
            half4 frag(V i) : SV_Target {
                float3 n=normalize(i.normal);
                float3 v=normalize(_WorldSpaceCameraPos.xyz-i.world);
                float3 l=normalize(v+float3(.8,1.27,.27));
                float diff=saturate(dot(n,l));
                float rim=pow(1-saturate(abs(dot(n,v))),3.0);
                float3 p=i.localPos;
                float grain=frac(sin(dot(floor(p*475),float3(91.7,33.1,17.63)))*1397.1);
                float gloss=i.tint.a;
                float catchLight=pow(saturate(dot(n,normalize(l+v))),22+48*gloss);
                float3 c=i.tint.rgb*(.46+.82*diff)*float3(.84,.935,1.06);
                c*=.9+.16*grain;
                c+=rim*float3(.106,.17,.223)+saturate(-n.x)*float3(.134,.035,.012);
                c+=catchLight*gloss*.48;
                c+=smoothstep(.9,.98,gloss)*i.tint.rgb*.67;
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(saturate(c));
                #endif
                return half4(c,1);
            }
            ENDCG
        }
    }
}

Shader "GhostProtocol/VisitInk" {
 Properties { _MainTex("Glyphs",2D)="white"{} }
 SubShader {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
        Cull Back ZWrite Off ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        struct Glyph { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
        sampler2D _MainTex;
        Glyph vert(appdata_full v){
            Glyph g; g.pos=UnityObjectToClipPos(v.vertex);
            g.uv=v.texcoord.xy;g.color=v.color;return g;
        }
        fixed4 frag(Glyph g):SV_Target{
            return fixed4(g.color.rgb,g.color.a*tex2D(_MainTex,g.uv).a);
        }
        ENDCG
    }
 }
}
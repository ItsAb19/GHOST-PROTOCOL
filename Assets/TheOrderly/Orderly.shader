Shader "GhostProtocol/Orderly" {
Properties { _Glow ("Low light visibility", Range(0,1)) = 0.18 }
SubShader {
 Tags { "RenderType"="Opaque" }
 Cull Off
 CGPROGRAM
 #pragma surface surf Standard vertex:vert addshadow
 #pragma target 3.0
 struct Input { float4 tint; };
 half _Glow;
 void vert(inout appdata_full v, out Input o) {
  UNITY_INITIALIZE_OUTPUT(Input,o);
  o.tint=v.color;
  #ifndef UNITY_COLORSPACE_GAMMA
   o.tint.rgb=GammaToLinearSpace(o.tint.rgb);
  #endif
 }
 void surf(Input IN,inout SurfaceOutputStandard o){
  o.Albedo=IN.tint.rgb;
  o.Emission=IN.tint.rgb*_Glow;
  o.Smoothness=0.15;
  o.Occlusion=saturate(dot(o.Albedo,half3(4,4,4)));
 }
 ENDCG
}
Fallback "Diffuse"
}

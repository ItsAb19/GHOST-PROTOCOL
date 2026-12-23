Shader "GhostProtocol/Mortician" {
 SubShader {
  Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
  Pass {
   Tags {"LightMode"="UniversalForwardOnly"}
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   struct InputDataGP {float4 vertex:POSITION;float3 normal:NORMAL;half4 color:COLOR;};
   struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;half4 color:COLOR;};
   V vert(InputDataGP v){
    V o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.world=TransformObjectToWorld(v.vertex.xyz);
    o.normal=TransformObjectToWorldNormal(v.normal);o.color=v.color;return o;
   }
   half3 shade(Light l,half3 n,half3 view,half4 c){
    half diff=saturate(dot(n,l.direction));
    half spec=pow(saturate(dot(n,SafeNormalize(view+l.direction))),lerp(12,80,c.a));
    return l.color*l.distanceAttenuation*diff*(c.rgb+.55*spec*c.a);
   }
   half4 frag(V i):SV_Target{
    half3 n=normalize(i.normal),v=GetWorldSpaceNormalizeViewDir(i.world);
    half4 c=i.color;
    #ifndef UNITY_COLORSPACE_GAMMA
    c.rgb=SRGBToLinear(c.rgb);
    #endif
    half3 col=c.rgb*(.23+SampleSH(n))+shade(GetMainLight(),n,v,c);
    #ifdef _ADDITIONAL_LIGHTS
    for(uint k=0;k<GetAdditionalLightsCount();k++)col+=shade(GetAdditionalLight(k,i.world),n,v,c);
    #endif
    return half4(col,1);
   }
   ENDHLSL
  }
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Cull Off
  CGPROGRAM
  #pragma surface surf Standard vertex:vert addshadow
  #pragma target 3.0
  struct Input {float4 tint;};
  void vert(inout appdata_full v,out Input o){
   UNITY_INITIALIZE_OUTPUT(Input,o);
   o.tint=v.color;
   #ifndef UNITY_COLORSPACE_GAMMA
   o.tint.rgb=GammaToLinearSpace(o.tint.rgb);
   #endif
  }
  void surf(Input IN,inout SurfaceOutputStandard o){
   o.Albedo=IN.tint.rgb;o.Smoothness=IN.tint.a;o.Emission=IN.tint.rgb*.19;o.Occlusion=1;o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}

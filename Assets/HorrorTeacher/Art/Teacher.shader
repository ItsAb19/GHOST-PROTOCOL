Shader "Ghost Protocol/Teacher"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Relief", 2D) = "bump" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Gloss ("Smoothness", Range(0,1)) = 0.3
        _Eye ("Wet cornea", Float) = 0
        _Spark ("Reflection", Float) = 0
        _Fall ("Unravel", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows addshadow
        sampler2D _MainTex, _BumpMap;
        half4 _Tint;
        half _Gloss, _Eye, _Spark, _Fall;
        struct Input
        {
            float2 uv_MainTex;
            float4 color : COLOR;
            float3 viewDir;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            half3 pigment = tex2D(_MainTex,i.uv_MainTex).rgb * _Tint.rgb * i.color.rgb;
            half3 n = UnpackNormal(tex2D(_BumpMap,i.uv_MainTex));
            half rim = 1-saturate(dot(normalize(i.viewDir),n));
            half fade = 1-saturate(_Fall*1.48);
            if (_Fall > 0.001)
            {
                float3 p = i.worldPos;
                float thread = sin(p.x*133 + 4*sin(p.y*8 + _Fall*11) + p.z*154);
                float fringe = sin(p.x*57 - p.z*42 + p.y*4);
                clip(.5 + .36*thread + .14*fringe - smoothstep(.28,.99,_Fall));
            }
            // Deep oral tissue and the pupil border share a dark pigment.
            half wet = (_Eye > .3 && _Eye < .6 && i.color.r < .18) ? 0 : 1;
            half2 v = mul((float3x3)UNITY_MATRIX_V, WorldNormalVector(i,n)).xy;
            half reflection = 1-smoothstep(.04,.125,length(v-half2(-.27,.37)));
            reflection += .65*(1-smoothstep(.02,.069,length(v-half2(-.43,.24))));
            reflection += .08*(1-smoothstep(.1,.55,length(v-half2(-.32,.54))));
            o.Normal = n;
            o.Albedo = pigment * fade;
            o.Metallic = _Eye*.3;
            o.Smoothness = _Gloss*fade*wet;
            o.Occlusion = wet;
            o.Emission = (pigment * (.045 + _Spark) + _Eye * wet *
                (half3(.11,.147,.155)*pow(rim,3) + half3(.77,.88,.95)*reflection)) * fade;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}

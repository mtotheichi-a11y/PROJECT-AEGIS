Shader "AEGIS/LevelTrimBuiltIn"
{
    Properties
    {
        _BaseMap ("Trim Albedo", 2D) = "white" {}
        _BaseColor ("Tint (nur graue Struktur)", Color) = (0.55,0.65,0.78,1)
        _BumpMap ("Trim Normal", 2D) = "bump" {}
        _Smoothness ("Smoothness", Range(0,1)) = 0.45
        _Metallic ("Metallic", Range(0,1)) = 0.25
        _EmissiveStrength ("Emissive (Statuslichter)", Range(0,4)) = 1.2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _BaseMap, _BumpMap;
        float4 _BaseColor;
        float _Smoothness, _Metallic, _EmissiveStrength;
        struct Input { float2 uv_BaseMap; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex = tex2D(_BaseMap, IN.uv_BaseMap);
            float sat = max(tex.r, max(tex.g, tex.b)) - min(tex.r, min(tex.g, tex.b));
            float grey = 1.0 - smoothstep(0.08, 0.35, sat);
            float luma = max(dot(_BaseColor.rgb, float3(0.299,0.587,0.114)), 0.001);
            o.Albedo = tex.rgb * lerp(float3(1,1,1), _BaseColor.rgb / luma, grey);
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BaseMap));
            o.Smoothness = _Smoothness;
            o.Metallic = _Metallic;
            float mask = smoothstep(0.25, 0.6, sat) * smoothstep(0.45, 0.85, max(tex.r, max(tex.g, tex.b)));
            o.Emission = tex.rgb * mask * _EmissiveStrength;
            o.Alpha = tex.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

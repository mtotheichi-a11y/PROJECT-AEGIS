Shader "AEGIS/CharacterCelBuiltIn"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _AccentColor ("Accent Color", Color) = (0.42,0.78,0.85,1)
        _ShadowTint ("Shadow Tint", Color) = (0.45,0.52,0.68,1)
        _RimColor ("Rim Color", Color) = (0.35,0.9,0.95,1)
        _RimStrength ("Rim Strength", Range(0,2)) = 0.32
        _Smoothness ("Smoothness", Range(0,1)) = 0.35
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Cel fullforwardshadows
        #pragma target 3.0
        sampler2D _BaseMap, _BumpMap;
        float4 _BaseColor, _AccentColor, _ShadowTint, _RimColor;
        float _RimStrength, _Smoothness;
        struct Input { float2 uv_BaseMap; float3 viewDir; };
        half4 LightingCel(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            float band = floor(saturate(dot(s.Normal, lightDir) * 0.5 + 0.5) * 3.0) / 2.0;
            float3 col = lerp(s.Albedo * _ShadowTint.rgb * 1.6, s.Albedo, saturate(band * atten));
            half3 h = normalize(lightDir + viewDir);
            float spec = smoothstep(0.45, 0.55, pow(saturate(dot(s.Normal, h)), lerp(8.0, 96.0, _Smoothness)));
            return half4(col * _LightColor0.rgb + _LightColor0.rgb * spec * 0.4, s.Alpha);
        }
        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 tex = tex2D(_BaseMap, IN.uv_BaseMap);
            o.Albedo = tex.rgb * _BaseColor.rgb;
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BaseMap));
            float rim = smoothstep(0.35, 0.75, pow(1.0 - saturate(dot(normalize(IN.viewDir), o.Normal)), 3.0));
            o.Emission = _RimColor.rgb * rim * _RimStrength * 0.6;
            o.Alpha = tex.a * _BaseColor.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

Shader "AEGIS/NordpassMachine" {
    Properties { _Flash ("Impact", Range(0,1)) = 0 }
    SubShader {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #include "UnityCG.cginc"
        struct Input { float4 color : COLOR; };
        half _Flash;
        void surf(Input i, inout SurfaceOutputStandard o) {
            half3 metal = i.color.rgb;
            #ifdef UNITY_COLORSPACE_GAMMA
              metal = LinearToGammaSpace(metal);
            #endif
            o.Albedo = metal;
            o.Metallic = 0.32;
            o.Smoothness = 0.57;
            o.Emission = i.color.a * metal * 1.65 + _Flash * 0.56;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

Shader "AEGIS/Archiv"
{
    Properties {
        _Color ("Farbe", Color) = (1,1,1,1)
        _MainTex ("Textur", 2D) = "white" {}
        _Glossiness ("Glanz", Range(0,1)) = .2
        _Metallic ("Metall", Range(0,1)) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        half _Metallic,_Glossiness;
        struct Input { float2 uv_MainTex; float4 color : COLOR; };
        void surf(Input i, inout SurfaceOutputStandard o) {
            fixed4 tex = tex2D(_MainTex,i.uv_MainTex);
            o.Albedo = tex.rgb * _Color.rgb * i.color.rgb;
            o.Smoothness = _Glossiness;
            o.Metallic = _Metallic;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

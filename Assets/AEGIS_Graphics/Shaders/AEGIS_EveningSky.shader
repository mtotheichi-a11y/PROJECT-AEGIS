Shader "AEGIS/EveningSky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.05,0.1,0.22,1)
        _HorizonColor ("Horizon", Color) = (0.85,0.45,0.25,1)
        _GroundColor ("Ground", Color) = (0.04,0.05,0.08,1)
        _SunColor ("Sun Glow", Color) = (1,0.6,0.3,1)
        _SunDirection ("Sun Direction", Vector) = (-0.5,0.25,-0.8,0)
        _Exposure ("Exposure", Range(0,3)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _TopColor, _HorizonColor, _GroundColor, _SunColor, _SunDirection;
            float _Exposure;
            struct A { float4 vertex : POSITION; };
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            V vert(A IN) { V OUT; OUT.pos = UnityObjectToClipPos(IN.vertex); OUT.dir = IN.vertex.xyz; return OUT; }
            half4 frag(V IN) : SV_Target
            {
                float3 d = normalize(IN.dir);
                float h = d.y;
                float3 col = h > 0 ? lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(h), 0.55))
                                   : lerp(_HorizonColor.rgb, _GroundColor.rgb, saturate(-h * 3.0));
                float sun = pow(saturate(dot(d, normalize(_SunDirection.xyz))), 220.0);
                float glow = pow(saturate(dot(d, normalize(_SunDirection.xyz))), 6.0);
                col += _SunColor.rgb * (sun * 2.2 + glow * 0.35);
                return half4(col * _Exposure, 1);
            }
            ENDCG
        }
    }
}

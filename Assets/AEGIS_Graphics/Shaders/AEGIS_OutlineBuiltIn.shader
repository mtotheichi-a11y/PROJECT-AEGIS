Shader "AEGIS/OutlineBuiltIn"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.16,0.20,0.24,1)
        _OutlineWidth ("Outline Width (m)", Range(0,0.02)) = 0.0016
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry-1" }
        Pass
        {
            Cull Front ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float4 _OutlineColor; float _OutlineWidth;
            struct A { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct V { float4 pos : SV_POSITION; UNITY_FOG_COORDS(0) };
            V vert(A IN)
            {
                V OUT;
                float3 p = IN.vertex.xyz + normalize(IN.normal) * _OutlineWidth;
                OUT.pos = UnityObjectToClipPos(float4(p, 1));
                UNITY_TRANSFER_FOG(OUT, OUT.pos);
                return OUT;
            }
            half4 frag(V IN) : SV_Target
            {
                half4 col = _OutlineColor;
                UNITY_APPLY_FOG(IN.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}

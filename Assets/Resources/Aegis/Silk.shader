Shader "AEGIS/Silk"
{
    Properties {
        _MainTex ("Haut", 2D) = "white" {}
        _Fabric ("Gewebe", Float) = 0
        _Occlusion ("Kontaktschatten", Float) = 0
        _Color ("Farbe", Color) = (1,1,1,1)
        _Shine ("Glanz", Range(0,1)) = .3
        _Face ("Make-up", Float) = 0
        _Skin ("Haut", Float) = 0
        _Hair ("Strähnen", Float) = 0
        _Glow ("Leuchten", Float) = 0
        _Alloy ("Metall", Float) = 0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.0
        #include "UnityCG.cginc"
        struct Input { float2 makeup; float2 strand; float ao; float3 worldPos; float3 worldNormal; };
        void vert(inout appdata_full v, out Input o) {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.makeup = float2(abs(v.texcoord1.x-.5),v.texcoord1.y-.5);
            o.strand = v.texcoord.xy;
            o.ao = v.color.r;
        }
        sampler2D _MainTex;
        half _Fabric, _Occlusion;
        fixed4 _Color;
        half _Shine,_Face,_Skin,_Hair,_Glow,_Alloy;
        float spot(float2 p, float2 c, float2 s) {
            float2 q=(p-c)/s;
            return 1-smoothstep(0,1,dot(q,q));
        }
        void surf(Input i, inout SurfaceOutputStandard o) {
            half3 c = _Color.rgb * tex2D(_MainTex,i.strand).rgb;
            half ao=lerp(1,clamp(i.ao,.24,1),_Occlusion);
            if (_Fabric>.5) {
                float2 strands=i.strand*float2(1450,1820);
                float detail=1.-smoothstep(.75,3.,max(fwidth(strands.x),fwidth(strands.y)));
                c*=1.+.069*sin(strands.x)*sin(strands.y)*detail;
            }
            if (_Face>.5) {
                float2 p=i.makeup;
                c *= 1-half3(.004,.13,.09)*spot(p,float2(.20,.24),float2(.155,.114))
                     -half3(.13,.25,.19)*spot(p,float2(.18,.38),float2(.14,.08));
                float x=p.x/.13;
                float crease=.002+.01*x*x-.003*cos(6.283*x);
                float top=.032+.009*sin(6.283*x)-.024*x*x;
                float bottom=-.041+.05*x*x;
                float mask=(1-smoothstep(.92,1.04,x))*smoothstep(bottom-.006,bottom+.006,p.y)
                          *(1-smoothstep(top-.006,top+.006,p.y));
                half3 lip=c*lerp(half3(.63,.14,.22),half3(.98,.31,.38),smoothstep(.0,.018,crease-p.y));
                lip *= .6+.4*smoothstep(.001,.008,abs(p.y-crease));
                c=lerp(c,lip+.13*spot(p,float2(.038,-.019),float2(.05,.009)),mask);
            }
            half3 n=normalize(i.worldNormal);
            half3 v=normalize(UnityWorldSpaceViewDir(i.worldPos));
            half edge=pow(1-saturate(abs(dot(n,v))),3);
            if (_Hair>.5) {
                float u=i.strand.x*145;
                c *= .86+.12*sin(u)*(1-smoothstep(.25,2.,fwidth(u)))+.13*i.strand.y;
            }
            // Preserve the diffuse texture in direct light and reduce ambient light in folds.
            c*=sqrt(ao);
            o.Occlusion=ao;
            o.Albedo=c;
            o.Emission=c*(_Glow+.11*_Skin)+half3(.11,.23,.35)*edge*(.44+.4*_Hair);
            float2 deriv=fwidth(i.strand);
            float micro=(1.-smoothstep(.0004,.002,max(deriv.x,deriv.y)))*sin(6391.*i.strand.x)*sin(5922.*i.strand.y);
            o.Smoothness=saturate(lerp(_Shine,.31+.085*micro,_Skin));
            o.Metallic=_Alloy*.68;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

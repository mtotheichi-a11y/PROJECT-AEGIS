Shader "AEGIS/EveningSky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.05,0.1,0.22,1)
        _HorizonColor ("Horizon", Color) = (0.85,0.45,0.25,1)
        _GroundColor ("Ground", Color) = (0.04,0.05,0.08,1)
        _SunColor ("Sun Glow", Color) = (1,0.6,0.3,1)
        _SunDirection ("Sun Direction", Vector) = (-0.5,0.25,-0.8,0)
        _Cover ("Cloud Cover", Range(0,1)) = .3
        _Exposure ("Exposure", Range(0,3)) = 1
    }
    // URP-SubShader zuerst: Der reine CG/UnityCG-Shader unten ist Built-in;
    // unter URP 17 rendert ein Pass ohne LightMode nicht zuverlaessig.
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            Name "EveningSkyURP"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor, _HorizonColor, _GroundColor, _SunColor, _SunDirection;
                float _Exposure, _Cover;
            CBUFFER_END
            float hashSky(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.103,.0973));
                q += dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noiseSky(float2 p)
            {
                float2 i=floor(p), tt=frac(p);
                tt=tt*tt*(3.-2.*tt);
                return lerp(lerp(hashSky(i),hashSky(i+float2(1,0)),tt.x),
                    lerp(hashSky(i+float2(0,1)),hashSky(i+1.),tt.x),tt.y);
            }
            struct A { float4 vertex : POSITION; };
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            V vert(A IN) { V OUT; OUT.pos = TransformObjectToHClip(IN.vertex.xyz); OUT.dir = IN.vertex.xyz; return OUT; }
            half4 frag(V IN) : SV_Target
            {
                float3 d = normalize(IN.dir);
                float h = d.y;
                float3 col = h > 0 ? lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(h), 0.55))
                                   : lerp(_HorizonColor.rgb, _GroundColor.rgb, saturate(-h * 3.0));
                float sun = pow(saturate(dot(d, normalize(_SunDirection.xyz))), 220.0);
                float glow = pow(saturate(dot(d, normalize(_SunDirection.xyz))), 6.0);
                col += _SunColor.rgb * (sun * 2.2 + glow * 0.35);
                float2 uv=d.xz / (max(0.,h)+.13) * float2(1.7,2.4) + _Time.y*float2(.008,.002);
                float billow=noiseSky(uv)*.56 + noiseSky(uv*2.15)*.27 + noiseSky(uv*5.7)*.12 + noiseSky(uv*12.)*.05;
                float coverage=smoothstep(.64-.46*_Cover,.86-.46*_Cover,billow)*smoothstep(.0,.15,h);
                float3 cloud=lerp(float3(.95,.97,1.),float3(.22,.29,.36),_Cover)
                    * (1.21-.42*billow) + glow*.22;
                return half4(lerp(col,cloud,coverage) * _Exposure, 1);
            }
            ENDHLSL
        }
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
            float _Exposure, _Cover;
            float hashSky(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.103,.0973));
                q += dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noiseSky(float2 p)
            {
                float2 i=floor(p), t=frac(p);
                t=t*t*(3.-2.*t);
                return lerp(lerp(hashSky(i),hashSky(i+float2(1,0)),t.x),
                    lerp(hashSky(i+float2(0,1)),hashSky(i+1.),t.x),t.y);
            }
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
                float2 uv=d.xz / (max(0.,h)+.13) * float2(1.7,2.4) + _Time.y*float2(.008,.002);
                float billow=noiseSky(uv)*.56 + noiseSky(uv*2.15)*.27 + noiseSky(uv*5.7)*.12 + noiseSky(uv*12.)*.05;
                float coverage=smoothstep(.64-.46*_Cover,.86-.46*_Cover,billow)*smoothstep(.0,.15,h);
                float3 cloud=lerp(float3(.95,.97,1.),float3(.22,.29,.36),_Cover)
                    * (1.21-.42*billow) + glow*.22;
                return half4(lerp(col,cloud,coverage) * _Exposure, 1);
            }
            ENDCG
        }
    }
}

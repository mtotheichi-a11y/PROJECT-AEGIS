Shader "AEGIS/GpuParticle"
{
    Properties { _MainTex ("Soft", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Particle { float4 posSize; float4 velLife; float4 color; };
            StructuredBuffer<Particle> _Particles;
            int _InstanceOffset;
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; uint instanceID : SV_InstanceID; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                Particle p = _Particles[IN.instanceID + _InstanceOffset];
                float alive = step(0.0, p.velLife.w);
                float3 right = float3(UNITY_MATRIX_V[0][0], UNITY_MATRIX_V[1][0], UNITY_MATRIX_V[2][0]);
                float3 up = float3(UNITY_MATRIX_V[0][1], UNITY_MATRIX_V[1][1], UNITY_MATRIX_V[2][1]);
                float3 world = p.posSize.xyz + (right * IN.positionOS.x + up * IN.positionOS.y) * p.posSize.w * alive;
                OUT.positionCS = TransformWorldToHClip(world);
                OUT.uv = IN.uv;
                OUT.color = p.color;
                OUT.color.a *= saturate(p.velLife.w * 2.0) * alive;
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                return half4(IN.color.rgb, IN.color.a * tex.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

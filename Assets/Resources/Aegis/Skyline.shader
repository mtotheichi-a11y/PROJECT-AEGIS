Shader "AEGIS/Neon" {
 // Studio-Neon-Hintergrund. Gleicher Shader-Name und gleiche Properties wie
 // der Built-in-Stand, damit Studio.cs (Resources.Load<Shader>("Aegis/Skyline"),
 // material.mainTexture = Neon) unveraendert laeuft.
 // Erster SubShader: URP (Branch grafik-urp). Zweiter: Built-in-Fallback (main).
 Properties { _MainTex ("Skyline",2D)="black" {} _Brightness ("Brightness",Range(0,2))=1 }
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
  Pass {
   Name "NeonBackground"
   Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
       float4 _MainTex_ST; float _Brightness;
   CBUFFER_END
   struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
   struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
   Varyings vert(Attributes IN) {
      Varyings OUT;
      OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
      OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
      return OUT;
   }
   half4 frag(Varyings IN) : SV_Target {
      float2 p = IN.uv;
      half3 sky = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, p).rgb;
      float w = (1.0 - smoothstep(0.2, 0.52, abs(p.x - 0.5)) * 0.6) * 0.52;
      // Wie im Original: in Linear Color Space Gewicht quadrieren.
      #ifndef UNITY_COLORSPACE_GAMMA
       w *= w;
      #endif
      return half4(sky * w * _Brightness + half3(0.012, 0.024, 0.046), 1.0);
   }
   ENDHLSL
  }
 }
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Opaque" }
  Pass {
   Cull Off ZWrite Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
   sampler2D _MainTex; float _Brightness;
   v2f vert(appdata_base input) {
      v2f output;
      output.pos = UnityObjectToClipPos(input.vertex);
      output.uv=input.texcoord.xy;
      return output;
   }
   fixed4 frag(v2f input) : SV_Target {
      float2 p=input.uv;
      half3 sky=tex2D(_MainTex,p).rgb;
      float w=(1.-smoothstep(.2,.52,abs(p.x-.5))*.6)*.52;
      #ifndef UNITY_COLORSPACE_GAMMA
       w*=w;
      #endif
      return fixed4(sky*w*_Brightness+half3(.012,.024,.046),1.);
   }
   ENDCG
  }
 }
}

Shader "AEGIS/Neon" {
 Properties { _MainTex ("Skyline",2D)="black" {} }
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Opaque" }
  Pass {
   Cull Off ZWrite Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
   sampler2D _MainTex;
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
      return fixed4(sky*w+half3(.012,.024,.046),1.);
   }
   ENDCG
  }
 }
}

Shader "AEGIS/NordpassMachine" {
    // Nordpass-Maschinen: Vertex-Farben (rgb = Metallfarbe, a = Glow),
    // _Flash = Treffer-Aufblitzen (Machine.cs setzt _Flash per Material).
    // Gleicher Shader-Name/Property wie Built-in, Code bleibt unveraendert.
    // Erster SubShader: URP mit Licht + Schatten. Zweiter: Built-in-Original.
    Properties { _Matte ("Matte", Float) = 0
        _Flash ("Impact", Range(0,1)) = 0 }
    SubShader {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl" // LerpWhiteTo fuer Shadows.hlsl (URP 17 bindet es nicht selbst ein)
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl" // LinearToSRGB
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Flash; float _Matte;
            CBUFFER_END
            struct Attributes {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
            };
            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : TEXCOORD2;
                float fog : TEXCOORD3;
            };
            Varyings vert(Attributes IN) {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.color = IN.color;
                OUT.fog = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }
            half4 frag(Varyings IN) : SV_Target {
                // Gleiche Werte wie das Built-in-Original:
                // Metallic 0.32, Smoothness 0.57, Emission = a*Farbe*1.65 + Flash*0.56
                half3 metal = IN.color.rgb;
                #ifdef UNITY_COLORSPACE_GAMMA
                  metal = LinearToSRGB(metal); // URP-Name, LinearToGammaSpace gibt es nur in Built-in/UnityCG
                #endif
                float smoothness = lerp(0.57,0.12,_Matte);
                float metallic = lerp(0.32,0.0,_Matte);
                float3 N = NormalizeNormalPerPixel(IN.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndl = saturate(dot(N, mainLight.direction));
                float3 diffuse = metal * (1.0 - metallic * 0.5)
                    * (0.25 + 0.75 * ndl) * mainLight.color
                    * mainLight.distanceAttenuation
                    * lerp(0.35, 1.0, mainLight.shadowAttenuation);
                float3 color = diffuse + SampleSH(N) * metal * 0.5;
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0; i < lightCount; i++) {
                    Light l = GetAdditionalLight(i, IN.positionWS);
                    color += metal * saturate(dot(N, l.direction)) * l.color
                           * l.distanceAttenuation * l.shadowAttenuation;
                }
                #endif
                float3 H = normalize(mainLight.direction + V);
                float spec = pow(saturate(dot(N, H)), lerp(8.0, 160.0, smoothness))
                           * lerp(0.04, 0.6, smoothness) * mainLight.shadowAttenuation;
                color += mainLight.color * spec * lerp(half3(1,1,1), metal, metallic);
                float3 refl = reflect(-V, N);
                color += GlossyEnvironmentReflection(refl, IN.positionWS, 1.0 - smoothness, 1.0)
                       * metallic * smoothness * metal;
                float edge = pow(1.0 - saturate(dot(N,V)), 3.0);
                color += half3(.12,.22,.29) * edge * (1.0 - _Matte) * (0.25 + .75 * ndl);
                color += IN.color.a * metal * 1.65 + _Flash * 0.56;
                color = MixFog(color, IN.fog);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
        Pass {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl" // LerpWhiteTo fuer Shadows.hlsl (URP 17 bindet es nicht selbst ein)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Flash; float _Matte;
            CBUFFER_END
            float3 _LightDirection;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; };
            V ShadowVert(A IN) {
                V OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 nrmWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, nrmWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    OUT.positionCS.z = min(OUT.positionCS.z, OUT.positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    OUT.positionCS.z = max(OUT.positionCS.z, OUT.positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                return OUT;
            }
            half4 ShadowFrag(V IN) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Flash; float _Matte;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; };
            V DepthVert(A IN) {
                V OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }
            half4 DepthFrag(V IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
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

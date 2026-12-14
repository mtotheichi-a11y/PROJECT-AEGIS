Shader "AEGIS/LevelTrimURP"
{
    Properties
    {
        _BaseMap ("Trim Albedo", 2D) = "white" {}
        _BaseColor ("Tint (nur graue Struktur)", Color) = (0.55,0.65,0.78,1)
        _TrimColorStrength ("Trim Color Strength (0=alt)", Range(0,1)) = 1
        _BumpMap ("Trim Normal", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0,2)) = 1
        _RoughnessMap ("Roughness", 2D) = "white" {}
        _Smoothness ("Smoothness", Range(0,1)) = 0.45
        _Metallic ("Metallic", Range(0,1)) = 0.25
        _PanelScale ("Panel Fugen Skala", Range(0,16)) = 4
        _PanelStrength ("Panel Fugen Staerke", Range(0,1)) = 0.35
        _WearStrength ("Abnutzung", Range(0,1)) = 0.3
        _Wetness ("Wetness / Pfuetzen", Range(0,1)) = 0.25
        _EmissiveColor ("Emissive Color", Color) = (0.2,0.95,1,1)
        _EmissiveStrength ("Emissive (Statuslichter)", Range(0,4)) = 1.2
        _AlphaClip ("Alpha Clip", Float) = 0
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_RoughnessMap); SAMPLER(sampler_RoughnessMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseColor; float4 _EmissiveColor;
                float _TrimColorStrength; float _BumpScale; float _Smoothness; float _Metallic;
                float _PanelScale; float _PanelStrength; float _WearStrength; float _Wetness;
                float _EmissiveStrength; float _AlphaClip; float _Cutoff; float _Cull;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2; float3 tangentWS : TEXCOORD3; float3 bitangentWS : TEXCOORD4; float fog : TEXCOORD5; };
            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);
                OUT.positionCS = pos.positionCS; OUT.positionWS = pos.positionWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.normalWS = nrm.normalWS; OUT.tangentWS = nrm.tangentWS; OUT.bitangentWS = nrm.bitangentWS;
                OUT.fog = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }
            float Hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash21(i), Hash21(i + float2(1,0)), f.x),
                            lerp(Hash21(i + float2(0,1)), Hash21(i + float2(1,1)), f.x), f.y);
            }
            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                if (_AlphaClip > 0.5) clip(tex.a - _Cutoff);
                float3 albedo = tex.rgb;
                // Lehre aus Godot v1.1: nur graue Struktur toenen, gesaettigte
                // Farben (Warn-Gelb, Orange, Statuslichter) behalten ihre Farbe.
                float sat = max(albedo.r, max(albedo.g, albedo.b)) - min(albedo.r, min(albedo.g, albedo.b));
                float grey = 1.0 - smoothstep(0.08, 0.35, sat);
                float luma = max(dot(_BaseColor.rgb, float3(0.299, 0.587, 0.114)), 0.001);
                float3 tint = _BaseColor.rgb / luma; // Helligkeit erhalten, nur Farbton
                albedo *= lerp(float3(1,1,1), tint, grey * _TrimColorStrength);
                // Panel-Fugen
                float2 grid = abs(frac(IN.uv * _PanelScale) - 0.5);
                float seam = smoothstep(0.46, 0.5, max(grid.x, grid.y));
                albedo *= 1.0 - seam * _PanelStrength;
                // Abnutzung + Wetness/Pfuetzen
                float wear = Noise(IN.uv * 24.0) * 0.6 + Noise(IN.uv * 96.0) * 0.4;
                albedo *= 1.0 - (wear - 0.5) * _WearStrength * 0.5;
                float puddle = smoothstep(0.62, 0.78, Noise(IN.uv * 3.0 + 7.0)) * _Wetness;
                albedo *= 1.0 - puddle * 0.45;
                float roughness = SAMPLE_TEXTURE2D(_RoughnessMap, sampler_RoughnessMap, IN.uv).r;
                float smoothness = saturate((1.0 - roughness) * _Smoothness * 2.0 + puddle * 0.55);
                float3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                normalTS = lerp(normalTS, float3(0,0,1), puddle * 0.8);
                float3 N = NormalizeNormalPerPixel(TransformTangentToWorld(normalTS,
                    half3x3(normalize(IN.tangentWS), normalize(IN.bitangentWS), normalize(IN.normalWS))));
                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndl = saturate(dot(N, mainLight.direction));
                float3 diffuse = albedo * (0.25 + 0.75 * ndl) * mainLight.color
                               * mainLight.distanceAttenuation * lerp(0.35, 1.0, mainLight.shadowAttenuation);
                float3 color = diffuse + SampleSH(N) * albedo * 0.5;
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0; i < lightCount; i++)
                {
                    Light l = GetAdditionalLight(i, IN.positionWS);
                    color += albedo * saturate(dot(N, l.direction)) * l.color
                           * l.distanceAttenuation * l.shadowAttenuation;
                }
                #endif
                float3 H = normalize(mainLight.direction + V);
                float spec = pow(saturate(dot(N, H)), lerp(8.0, 160.0, smoothness))
                           * lerp(0.04, 0.6, smoothness) * mainLight.shadowAttenuation;
                color += mainLight.color * spec;
                float3 refl = reflect(-V, N);
                color += GlossyEnvironmentReflection(refl, IN.positionWS, 1.0 - smoothness, 1.0)
                       * _Metallic * smoothness;
                // Emissive: helle, gesaettigte Pixel = Statuslichter/Bildschirme
                float emissiveMask = smoothstep(0.25, 0.6, sat) * smoothstep(0.45, 0.85, max(tex.r, max(tex.g, tex.b)));
                color += _EmissiveColor.rgb * emissiveMask * _EmissiveStrength * tex.rgb * 2.0;
                color = MixFog(color, IN.fog);
                return half4(color, tex.a);
            }

            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl" // LerpWhiteTo fuer Shadows.hlsl (URP 17 bindet es nicht selbst ein)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseColor; float4 _EmissiveColor;
                float _TrimColorStrength; float _BumpScale; float _Smoothness; float _Metallic;
                float _PanelScale; float _PanelStrength; float _WearStrength; float _Wetness;
                float _EmissiveStrength; float _AlphaClip; float _Cutoff; float _Cull;
            CBUFFER_END
            float3 _LightDirection;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            V ShadowVert(A IN)
            {
                V OUT; OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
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
            half4 ShadowFrag(V IN) : SV_Target
            {
                if (_AlphaClip > 0.5)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseColor; float4 _EmissiveColor;
                float _TrimColorStrength; float _BumpScale; float _Smoothness; float _Metallic;
                float _PanelScale; float _PanelStrength; float _WearStrength; float _Wetness;
                float _EmissiveStrength; float _AlphaClip; float _Cutoff; float _Cull;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            V DepthVert(A IN) { V OUT; OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap); return OUT; }
            half4 DepthFrag(V IN) : SV_Target
            {
                if (_AlphaClip > 0.5)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}

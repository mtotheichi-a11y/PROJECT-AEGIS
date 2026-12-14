Shader "AEGIS/CharacterCelURP"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0,2)) = 1
        _MaskMap ("Mask (R=Accent G=Smooth B=Emissive A=AO)", 2D) = "black" {}
        _UseMask ("Use Mask Map", Float) = 0
        _AccentColor ("Accent Color", Color) = (0.42,0.78,0.85,1)
        _AccentStrength ("Accent Strength", Range(0,2)) = 0.35
        [Enum(Stoff,0,Haut,1,Haar,2,Ruestung,3)] _SurfaceType ("Surface Type", Float) = 0
        _CelSteps ("Cel Steps (2-3)", Range(2,3)) = 3
        _ShadowTint ("Shadow Tint", Color) = (0.45,0.52,0.68,1)
        _ShadowStrength ("Shadow Strength", Range(0,1)) = 0.38
        _RimColor ("Rim Color", Color) = (0.35,0.9,0.95,1)
        _RimStrength ("Rim Strength", Range(0,2)) = 0.32
        _RimPower ("Rim Power", Range(1,8)) = 3
        _Smoothness ("Smoothness", Range(0,1)) = 0.35
        _Metallic ("Metallic", Range(0,1)) = 0
        _SpecStrength ("Specular Strength", Range(0,2)) = 0.5
        _EmissiveStrength ("Emissive Strength", Range(0,4)) = 1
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
            TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseColor; float4 _AccentColor; float4 _ShadowTint; float4 _RimColor;
                float _BumpScale; float _UseMask; float _AccentStrength; float _SurfaceType; float _CelSteps;
                float _ShadowStrength; float _RimStrength; float _RimPower; float _Smoothness; float _Metallic;
                float _SpecStrength; float _EmissiveStrength; float _AlphaClip; float _Cutoff; float _Cull;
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
            float CelBand(float ndl, float steps)
            {
                float x = saturate(ndl * 0.5 + 0.5);
                float band = floor(x * steps) / max(steps - 1.0, 1.0);
                float soft = smoothstep(0.0, 0.18, frac(x * steps));
                return saturate(lerp(band, band + 1.0 / max(steps - 1.0, 1.0), soft * 0.35));
            }
            half4 frag(Varyings IN) : SV_Target
            {
                half4 albedoTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                if (_AlphaClip > 0.5) clip(albedoTex.a * _BaseColor.a - _Cutoff);
                half4 mask = _UseMask > 0.5 ? SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, IN.uv)
                                            : half4(0, _Smoothness, 0, 1);
                float3 albedo = albedoTex.rgb * _BaseColor.rgb;
                albedo = lerp(albedo, _AccentColor.rgb * max(albedo, 0.25), mask.r * _AccentStrength);
                float3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                float3 N = NormalizeNormalPerPixel(TransformTangentToWorld(normalTS,
                    half3x3(normalize(IN.tangentWS), normalize(IN.bitangentWS), normalize(IN.normalWS))));
                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                float smoothness = _UseMask > 0.5 ? mask.g : _Smoothness;
                // Oberflaechen-Typ: 0 Stoff, 1 Haut, 2 Haar, 3 Ruestung
                float specMul = _SurfaceType > 2.5 ? 1.4 : (_SurfaceType > 1.5 ? 1.0 : (_SurfaceType > 0.5 ? 0.35 : 0.5));
                float rimMul  = _SurfaceType > 1.5 && _SurfaceType < 2.5 ? 1.3 : 1.0;
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float band = CelBand(dot(N, mainLight.direction), _CelSteps);
                float shadow = lerp(1.0, mainLight.shadowAttenuation, _ShadowStrength);
                float3 shadowCol = albedo * lerp(float3(1,1,1), _ShadowTint.rgb, 0.45) * 1.15;
                float3 lit = lerp(shadowCol, albedo, band * shadow);
                float3 color = lit * mainLight.color * mainLight.distanceAttenuation;
                // Zusatzlichter (Fill/Rim-Punkte), ebenfalls gebaendert
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0; i < lightCount; i++)
                {
                    Light l = GetAdditionalLight(i, IN.positionWS);
                    float b = CelBand(dot(N, l.direction), _CelSteps);
                    color += albedo * l.color * (b * l.distanceAttenuation * l.shadowAttenuation);
                }
                #endif
                float3 ambient = SampleSH(N) * albedo * mask.a;
                color += ambient * 0.85;
                // Cel-Specular (Haar/Ruestung)
                float3 H = normalize(mainLight.direction + V);
                float spec = pow(saturate(dot(N, H)), lerp(8.0, 96.0, smoothness));
                spec = smoothstep(0.45, 0.55, spec) * _SpecStrength * specMul * shadow;
                color += mainLight.color * spec * lerp(float3(1,1,1), _AccentColor.rgb, 0.35);
                // Rim
                float fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                float rimBand = smoothstep(0.45, 0.85, fresnel);
                color += _RimColor.rgb * rimBand * _RimStrength * rimMul * (0.35 + 0.65 * band);
                // Emissive aus Maske
                color += _AccentColor.rgb * mask.b * _EmissiveStrength;
                color = MixFog(color, IN.fog);
                return half4(color, albedoTex.a * _BaseColor.a);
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
                float4 _BaseMap_ST; float4 _BaseColor; float4 _AccentColor; float4 _ShadowTint; float4 _RimColor;
                float _BumpScale; float _UseMask; float _AccentStrength; float _SurfaceType; float _CelSteps;
                float _ShadowStrength; float _RimStrength; float _RimPower; float _Smoothness; float _Metallic;
                float _SpecStrength; float _EmissiveStrength; float _AlphaClip; float _Cutoff; float _Cull;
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
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a - _Cutoff);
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
                float4 _BaseMap_ST; float4 _BaseColor; float4 _AccentColor; float4 _ShadowTint; float4 _RimColor;
                float _BumpScale; float _UseMask; float _AccentStrength; float _SurfaceType; float _CelSteps;
                float _ShadowStrength; float _RimStrength; float _RimPower; float _Smoothness; float _Metallic;
                float _SpecStrength; float _EmissiveStrength; float _AlphaClip; float _Cutoff; float _Cull;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            V DepthVert(A IN) { V OUT; OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap); return OUT; }
            half4 DepthFrag(V IN) : SV_Target
            {
                if (_AlphaClip > 0.5)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}

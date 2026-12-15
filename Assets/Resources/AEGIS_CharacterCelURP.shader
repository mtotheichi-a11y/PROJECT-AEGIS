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
        [Enum(Stoff,0,Haut,1,Haar,2,Ruestung,3,Auge,4,Leder,5)] _SurfaceType ("Surface Type", Float) = 0
        _EyePart ("Eye detail", Float) = 0
        _CelSteps ("Cel Steps (2-3)", Range(2,3)) = 3
        _CelBlend ("Cel Blend (0=weich/realistisch, 1=Anime)", Range(0,1)) = 0.72
        _ShadowTint ("Shadow Tint", Color) = (0.45,0.52,0.68,1)
        _ShadowStrength ("Shadow Strength", Range(0,1)) = 0.38
        _RimColor ("Rim Color", Color) = (0.35,0.9,0.95,1)
        _RimStrength ("Rim Strength", Range(0,2)) = 0.2
        _RimPower ("Rim Power", Range(1,8)) = 4.5
        _Smoothness ("Smoothness", Range(0,1)) = 0.35
        _Metallic ("Metallic", Range(0,1)) = 0
        _SpecStrength ("Specular Strength", Range(0,2)) = 0.5
        _EmissiveStrength ("Emissive Strength", Range(0,4)) = 1
        _DetailNormalMap ("Detail Normal", 2D) = "bump" {}
        _DetailRoughMap ("Detail Roughness", 2D) = "gray" {}
        _DetailScale ("Detail Scale", Range(1,24)) = 6
        _DetailStrength ("Detail Strength", Range(0,1.5)) = 0.5
        _Wrap ("Wrap Lighting", Range(0,1)) = 0.35
        _SssStrength ("Skin SSS Strength", Range(0,1.5)) = 0.5
        _SssColor ("Skin SSS Color", Color) = (1,0.42,0.34,1)
        _SheenStrength ("Fabric Sheen", Range(0,1)) = 0.25
        _EnvStrength ("Environment Reflection", Range(0,1.5)) = 0.5
        _HairBandStrength ("Hair Band Strength", Range(0,1.5)) = 0.6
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
            TEXTURE2D(_DetailNormalMap); SAMPLER(sampler_DetailNormalMap);
            TEXTURE2D(_DetailRoughMap); SAMPLER(sampler_DetailRoughMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseColor; float4 _AccentColor; float4 _ShadowTint; float4 _RimColor; float4 _SssColor;
                float _BumpScale; float _UseMask; float _AccentStrength; float _SurfaceType; float _CelSteps; float _CelBlend;
                float _ShadowStrength; float _RimStrength; float _RimPower; float _Smoothness; float _Metallic;
                float _SpecStrength; float _EmissiveStrength; float _AlphaClip; float _Cutoff; float _Cull;
                float _EyePart; float _DetailScale; float _DetailStrength; float _Wrap; float _SssStrength;
                float _SheenStrength; float _EnvStrength; float _HairBandStrength;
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
                float soft = smoothstep(0.0, 0.34, frac(x * steps));
                float banded = saturate(lerp(band, band + 1.0 / max(steps - 1.0, 1.0), soft * 0.6));
                // Anime-HQ: Baender bleiben lesbar, 28 % kontinuierliches Licht
                // verhindert den flachen Papp-Look der reinen Cel-Stufen.
                return saturate(lerp(x, banded, _CelBlend));
            }
            half4 frag(Varyings IN) : SV_Target
            {
                half4 albedoTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                if (_AlphaClip > 0.5) clip(albedoTex.a * _BaseColor.a - _Cutoff);
                half4 mask = _UseMask > 0.5 ? SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, IN.uv)
                                            : half4(0, _Smoothness, 0, 1);
                float3 albedo = albedoTex.rgb * _BaseColor.rgb;
                albedo = lerp(albedo, _AccentColor.rgb * max(albedo, 0.25), mask.r * _AccentStrength);
                float2 detailUV = IN.uv * _DetailScale;
                float3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                float3 detailTS = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_DetailNormalMap, sampler_DetailNormalMap, detailUV), 1.0);
                normalTS = normalize(float3(normalTS.xy + detailTS.xy * _DetailStrength, normalTS.z));
                float3 N = NormalizeNormalPerPixel(TransformTangentToWorld(normalTS,
                    half3x3(SafeNormalize(IN.tangentWS), SafeNormalize(IN.bitangentWS), normalize(IN.normalWS))));
                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                float detailRough = SAMPLE_TEXTURE2D(_DetailRoughMap, sampler_DetailRoughMap, detailUV).r;
                float smoothness = saturate((_UseMask > 0.5 ? mask.g : _Smoothness)
                                            * lerp(1.12, 0.58, detailRough));
                float roughness = 1.0 - smoothness;
                // Oberflaechen: 0 Stoff, 1 Haut, 2 Haar, 3 Ruestung/Metall, 4 Auge, 5 Leder
                float isFabric = 1.0 - step(0.5, abs(_SurfaceType));
                float isSkin   = 1.0 - step(0.5, abs(_SurfaceType - 1.0));
                float isHair   = 1.0 - step(0.5, abs(_SurfaceType - 2.0));
                float isArmor  = 1.0 - step(0.5, abs(_SurfaceType - 3.0));
                float isEye    = 1.0 - step(0.5, abs(_SurfaceType - 4.0));
                float isLeather= 1.0 - step(0.5, abs(_SurfaceType - 5.0));
                // Analytic iris detail in bind-pose UVs. Keep uncharted or legacy eyes plain.
                float2 disc = IN.uv * 2.0 - 1.0;
                float radius = length(disc);
                float iris = isEye * (1.0 - step(0.5, abs(_EyePart - 1.0))) * step(radius, 1.1);
                float pupil = isEye * (1.0 - step(0.5, abs(_EyePart - 2.0)));
                float glint = isEye * step(2.5, _EyePart);
                float arc = atan2(disc.y, disc.x + 0.00001);
                float fibers = sin(arc * 39.0 + 2.0 * sin(arc * 13.0) + radius * 3.0);
                float detail = 1.0 - smoothstep(0.025, 0.11, fwidth(radius));
                float edge = 1.0 - 0.72 * smoothstep(0.78, 1.0, radius);
                float depth = 1.0 - 0.43 * disc.y + fibers * 0.13 * detail;
                albedo *= lerp(1.0, edge * depth, iris);
                albedo += float3(0.034,0.06,0.07) * iris * saturate(-disc.y) * edge;
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndlRaw = clamp(dot(N, mainLight.direction), -1.0, 1.0);
                // Wrap-Licht: Haut/Haar bekommen weichen, fotoartigen Uebergang
                float wrap = clamp(_Wrap * (0.35 + isSkin * 0.9 + isHair * 0.4), 0.04, 0.85);
                float wrapped = saturate((ndlRaw + wrap) / (1.0 + wrap));
                float band = CelBand(wrapped * 2.0 - 1.0, _CelSteps);
                band = lerp(band, wrapped, isSkin * .43 + isEye * .8);
                float shadow = lerp(1.0, mainLight.shadowAttenuation, _ShadowStrength);
                float3 shadowTint = lerp(_ShadowTint.rgb, float3(0.60, 0.42, 0.47), isSkin * 0.55);
                // Preserve the hue in shadow without flattening the illuminated cheek.
                float3 shadowCol = albedo * lerp(float3(.45,.45,.45), shadowTint, .62)
                                   * (1.0 + .18 * isSkin + .26 * isEye);
                float3 lit = lerp(shadowCol, albedo, band * shadow);
                // Warmer Terminator (SSS-Anmutung) an der Lichtgrenze der Haut
                float terminator = pow(1.0 - abs(ndlRaw), 3.0) * isSkin;
                lit += albedo * _SssColor.rgb * terminator * _SssStrength * 0.30;
                float3 color = lit * mainLight.color * mainLight.distanceAttenuation;
                // Haut-Transmission gegen das Licht (Ohren/Wangen leuchten warm)
                float transmission = pow(saturate(dot(V, -mainLight.direction)), 3.0)
                                     * isSkin * _SssStrength;
                color += _SssColor.rgb * transmission * mainLight.color
                         * (0.10 + 0.35 * max(albedo.r, albedo.g)) * shadow;
                // Zusatzlichter: weich gebaendert statt hart gestuft
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0; i < lightCount; i++)
                {
                    Light l = GetAdditionalLight(i, IN.positionWS);
                    float lb = lerp(saturate(dot(N, l.direction) * 0.5 + 0.5),
                                    CelBand(dot(N, l.direction), _CelSteps), 0.55);
                    float side = saturate(dot(N, l.direction));
                    float fill = lerp(side, lb, .32) * (.58 - .14 * isSkin);
                    color += albedo * l.color * (fill * l.distanceAttenuation * l.shadowAttenuation);
                }
                #endif
                float3 ambient = SampleSH(N) * albedo * mask.a;
                color += ambient * 0.9;
                float ndv = saturate(dot(N, V));
                float3 H = SafeNormalize(mainLight.direction + V);
                float ndh = saturate(dot(N, H));
                // PBR-nahes Specular, leicht gebaendert (Anime bleibt erkennbar)
                float specPow = lerp(10.0, 240.0, smoothness * smoothness);
                float specRaw = pow(ndh, specPow);
                float spec = lerp(specRaw, smoothstep(0.35, 0.68, specRaw), 0.42)
                             * _SpecStrength * shadow;
                float3 f0 = lerp(float3(0.04, 0.04, 0.04), albedo, _Metallic);
                float3 fresnelF = f0 + (1.0 - f0) * pow(1.0 - ndv, 5.0);
                color += mainLight.color * spec * lerp(float3(1,1,1), fresnelF * 6.0, _Metallic);
                // Haar-Glanzband (anisotrop angenaehert, zwei versetzte Baender)
                float3 T = SafeNormalize(IN.tangentWS);
                float th = dot(T, H);
                float hairBand = pow(sqrt(max(0.0, 1.0 - th * th)), lerp(26.0, 96.0, smoothness));
                float3 H2 = normalize(H + N * 0.28);
                float th2 = dot(T, H2);
                hairBand += 0.45 * pow(sqrt(max(0.0, 1.0 - th2 * th2)), lerp(18.0, 64.0, smoothness));
                color += mainLight.color * hairBand * _HairBandStrength * isHair * shadow
                         * lerp(float3(1,1,1), _AccentColor.rgb, 0.22);
                // Feuchtes Auge: scharfes Catchlight + nasser Fresnel-Saum
                float catchlight = pow(ndh, 620.0) * 2.4 + pow(1.0 - ndv, 4.0) * 0.35;
                color += mainLight.color * catchlight * isEye * shadow * (0.12 + 0.32 * iris);
                color = lerp(color, color * 0.38, pupil);
                color = lerp(color, float3(1.15,1.14,1.1), glint);
                // Stoff-/Leder-Sheen an den Silhouettenkanten
                float sheen = pow(1.0 - ndv, 3.0) * saturate(ndlRaw * 0.5 + 0.5);
                color += albedo * sheen * _SheenStrength * (isFabric + isLeather * 0.55);
                // Umgebungsreflexion nach Material (Auge/Ruestung stark, Stoff schwach)
                float envMul = 0.18 + isEye * 0.19 + isArmor * 0.65 + isLeather * 0.4
                               + isHair * 0.3 + isSkin * 0.12;
                float3 env = GlossyEnvironmentReflection(reflect(-V, N), roughness, 1.0);
                color += env * fresnelF * _EnvStrength * envMul * mask.a;
                // Feiner Rim, nur auf der Lichtseite voll
                float rimFresnel = pow(1.0 - ndv, _RimPower);
                float rimBand = smoothstep(0.55, 0.95, rimFresnel);
                color += _RimColor.rgb * rimBand * _RimStrength * (0.25 + 0.75 * band)
                         * (1.0 + isHair * 0.35);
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
                float4 _BaseMap_ST; float4 _BaseColor; float4 _AccentColor; float4 _ShadowTint; float4 _RimColor; float4 _SssColor;
                float _BumpScale; float _UseMask; float _AccentStrength; float _SurfaceType; float _CelSteps; float _CelBlend;
                float _ShadowStrength; float _RimStrength; float _RimPower; float _Smoothness; float _Metallic;
                float _SpecStrength; float _EmissiveStrength; float _AlphaClip; float _Cutoff; float _Cull;
                float _EyePart; float _DetailScale; float _DetailStrength; float _Wrap; float _SssStrength;
                float _SheenStrength; float _EnvStrength; float _HairBandStrength;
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
                float4 _BaseMap_ST; float4 _BaseColor; float4 _AccentColor; float4 _ShadowTint; float4 _RimColor; float4 _SssColor;
                float _BumpScale; float _UseMask; float _AccentStrength; float _SurfaceType; float _CelSteps; float _CelBlend;
                float _ShadowStrength; float _RimStrength; float _RimPower; float _Smoothness; float _Metallic;
                float _SpecStrength; float _EmissiveStrength; float _AlphaClip; float _Cutoff; float _Cull;
                float _EyePart; float _DetailScale; float _DetailStrength; float _Wrap; float _SssStrength;
                float _SheenStrength; float _EnvStrength; float _HairBandStrength;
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

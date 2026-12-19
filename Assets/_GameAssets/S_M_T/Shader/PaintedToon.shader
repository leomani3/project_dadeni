Shader "Dadeni/PaintedToon"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _PaintMap ("Painted Albedo", 2D) = "white" {}
        _PaintBlend ("Painted Albedo Blend", Range(0,1)) = 0
        _PaintUV ("Painted Albedo UV Set", Float) = 1
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha Clip", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2

        _LitColor ("Lit Tint", Color) = (1,0.97,0.9,1)
        _ShadowColor ("Shadow Tint", Color) = (0.5,0.46,0.72,1)
        _DeepShadowColor ("Deep Shadow Tint", Color) = (0.3,0.26,0.5,1)
        _RampThreshold ("Ramp Threshold", Range(-1,1)) = 0.05
        _RampSmoothness ("Ramp Smoothness", Range(0.001,0.5)) = 0.03
        _DeepThreshold ("Deep Shadow Threshold", Range(-1,1)) = -0.4
        _DeepSmoothness ("Deep Shadow Smoothness", Range(0.001,0.5)) = 0.04
        _ShadowAttenInfluence ("Cast Shadow Strength", Range(0,1)) = 1
        _AmbientStrength ("Ambient Strength", Range(0,2)) = 0.5

        _BrushMap ("Brush Variation Map", 2D) = "gray" {}
        _BrushScale ("Brush World Scale", Float) = 0.5
        _BrushStrength ("Brush Strength", Range(0,1)) = 0

        _HatchMap ("Hatch Map", 2D) = "black" {}
        _HatchScale ("Hatch World Scale", Float) = 0.6
        _HatchStrength ("Hatch Strength", Range(0,1)) = 0.5
        _HatchColor ("Hatch Color", Color) = (0.2,0.12,0.3,1)

        _RimColor ("Rim Color", Color) = (1,0.85,0.6,1)
        _RimStrength ("Rim Strength", Range(0,4)) = 0
        _RimThreshold ("Rim Threshold", Range(0,1)) = 0.6
        _RimSmoothness ("Rim Smoothness", Range(0.001,0.5)) = 0.05

        _TopLight ("Painted Top Light", Range(0,1)) = 0
        _TopLightColor ("Painted Top Light Color", Color) = (1,0.9,0.7,1)
        _GroundDarken ("Ground Darken", Range(0,1)) = 0
        _GroundHeight ("Ground Darken Height", Float) = 0.8
        _GroundColor ("Ground Darken Color", Color) = (0.25,0.2,0.35,1)

        _Desaturate ("Albedo Desaturate", Range(0,1)) = 0
        _AlbedoTint ("Albedo Tint", Color) = (1,1,1,1)
        _CreaseLift ("Crease Lift", Range(0,1)) = 0
        _CreaseBlur ("Crease Lift Blur (mips)", Range(0,6)) = 3

        _MarkMap ("Ground Ink Marks", 2D) = "black" {}
        _MarkScale ("Ground Ink Marks World Scale", Float) = 0.25
        _MarkStrength ("Ground Ink Marks Strength", Range(0,1)) = 0
        _MarkColor ("Ground Ink Marks Color", Color) = (0.2,0.18,0.12,1)

        _AdditionalLightsStrength ("Point/Spot Light Strength", Range(0,1)) = 1

        _OutlineColor ("Outline Color", Color) = (0.04,0.03,0.03,1)
        _OutlineWidth ("Outline Width (px)", Range(0,6)) = 0
        _OutlineDepthPush ("Outline Depth Push", Range(0,1)) = 0

        [NoScaleOffset] _EmissionMap ("Emission Map", 2D) = "white" {}
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float4 _PaintMap_ST;
            half _PaintBlend;
            half _PaintUV;
            half _Cutoff;
            half4 _LitColor;
            half4 _ShadowColor;
            half4 _DeepShadowColor;
            half _RampThreshold;
            half _RampSmoothness;
            half _DeepThreshold;
            half _DeepSmoothness;
            half _ShadowAttenInfluence;
            half _AmbientStrength;
            float _BrushScale;
            half _BrushStrength;
            float4 _HatchMap_ST;
            float _HatchScale;
            half _HatchStrength;
            half4 _HatchColor;
            half4 _RimColor;
            half _RimStrength;
            half _RimThreshold;
            half _RimSmoothness;
            half _TopLight;
            half4 _TopLightColor;
            half _GroundDarken;
            float _GroundHeight;
            half4 _GroundColor;
            half _Desaturate;
            half4 _AlbedoTint;
            half _CreaseLift;
            half _CreaseBlur;
            float _MarkScale;
            half _MarkStrength;
            half4 _MarkColor;
            half _AdditionalLightsStrength;
            half4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineDepthPush;
            half4 _EmissionColor;
        CBUFFER_END

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_PaintMap); SAMPLER(sampler_PaintMap);
        TEXTURE2D(_HatchMap); SAMPLER(sampler_HatchMap);
        TEXTURE2D(_BrushMap); SAMPLER(sampler_BrushMap);
        TEXTURE2D(_MarkMap); SAMPLER(sampler_MarkMap);
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

        half SampleBaseAlpha(float2 uv)
        {
            return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, TRANSFORM_TEX(uv, _BaseMap)).a * _BaseColor.a;
        }

        void ClipBaseAlpha(float2 uv)
        {
            #if defined(_ALPHATEST_ON)
                clip(SampleBaseAlpha(uv) - _Cutoff);
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                float objectOriginY : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = float4(input.uv0, input.uv1);
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                output.objectOriginY = TransformObjectToWorld(float3(0, 0, 0)).y;
                return output;
            }

            half3 TriplanarWeights(half3 normalWS)
            {
                half3 blend = pow(abs(normalWS), 4.0h);
                return blend / max(dot(blend, half3(1, 1, 1)), 1e-4h);
            }

            half3 SampleHatch(float3 positionWS, half3 normalWS)
            {
                half3 blend = TriplanarWeights(normalWS);
                float3 p = positionWS * _HatchScale;
                half3 hx = SAMPLE_TEXTURE2D(_HatchMap, sampler_HatchMap, p.zy).rgb;
                half3 hy = SAMPLE_TEXTURE2D(_HatchMap, sampler_HatchMap, p.xz).rgb;
                half3 hz = SAMPLE_TEXTURE2D(_HatchMap, sampler_HatchMap, p.xy).rgb;
                return hx * blend.x + hy * blend.y + hz * blend.z;
            }

            half SampleBrush(float3 positionWS, half3 normalWS)
            {
                half3 blend = TriplanarWeights(normalWS);
                float3 p = positionWS * _BrushScale;
                half bx = SAMPLE_TEXTURE2D(_BrushMap, sampler_BrushMap, p.zy).r;
                half by = SAMPLE_TEXTURE2D(_BrushMap, sampler_BrushMap, p.xz).r;
                half bz = SAMPLE_TEXTURE2D(_BrushMap, sampler_BrushMap, p.xy).r;
                return bx * blend.x + by * blend.y + bz * blend.z;
            }

            half4 Frag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float2 uv0 = TRANSFORM_TEX(input.uv.xy, _BaseMap);
                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv0) * _BaseColor;
                #if defined(_ALPHATEST_ON)
                    clip(baseSample.a - _Cutoff);
                #endif
                float2 paintUV = _PaintUV > 0.5 ? input.uv.zw : input.uv.xy;
                half3 painted = SAMPLE_TEXTURE2D(_PaintMap, sampler_PaintMap, paintUV).rgb;
                half3 albedo = lerp(baseSample.rgb, painted * _BaseColor.rgb, _PaintBlend);
                half3 creaseFree = SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, uv0, _CreaseBlur).rgb * _BaseColor.rgb;
                albedo = lerp(albedo, max(albedo, creaseFree), _CreaseLift);

                half3 normalWS = normalize(input.normalWS);
                normalWS = isFrontFace ? normalWS : -normalWS;
                float3 positionWS = input.positionWS;
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(positionWS);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);

                half brush = SampleBrush(positionWS, normalWS) - 0.5h;
                albedo *= 1.0h + brush * 2.0h * _BrushStrength;
                albedo *= lerp(half3(0.92h, 0.97h, 1.08h), half3(1.06h, 1.0h, 0.9h), saturate(brush * 2.0h + 0.5h)) * _BrushStrength + (1.0h - _BrushStrength);

                half albedoLuminance = dot(albedo, half3(0.2126h, 0.7152h, 0.0722h));
                albedo = lerp(albedo, albedoLuminance.xxx, _Desaturate) * _AlbedoTint.rgb;
                half markUp = smoothstep(0.55h, 0.85h, normalWS.y);
                half mark = SAMPLE_TEXTURE2D(_MarkMap, sampler_MarkMap, positionWS.xz * _MarkScale).r;
                albedo = lerp(albedo, albedo * _MarkColor.rgb, mark * markUp * _MarkStrength);

                half topMask = saturate(normalWS.y);
                albedo = lerp(albedo, albedo * _TopLightColor.rgb * 1.35h, _TopLight * topMask * topMask);
                half groundMask = 1.0h - saturate((positionWS.y - input.objectOriginY) / max(_GroundHeight, 1e-3));
                albedo = lerp(albedo, albedo * _GroundColor.rgb, _GroundDarken * groundMask * groundMask);

                float4 shadowCoord = TransformWorldToShadowCoord(positionWS);
                half4 shadowMask = SAMPLE_SHADOWMASK(input.uv.zw);
                Light mainLight = GetMainLight(shadowCoord, positionWS, shadowMask);

                half NdotL = dot(normalWS, mainLight.direction);
                half castShadow = smoothstep(0.35h, 0.65h, mainLight.shadowAttenuation);
                castShadow = lerp(1.0h, castShadow, _ShadowAttenInfluence);
                half lit = smoothstep(_RampThreshold - _RampSmoothness, _RampThreshold + _RampSmoothness, NdotL) * castShadow * mainLight.distanceAttenuation;
                half notDeep = smoothstep(_DeepThreshold - _DeepSmoothness, _DeepThreshold + _DeepSmoothness, NdotL);
                notDeep = max(notDeep * lerp(0.35h, 1.0h, castShadow), lit);

                half3 shadowTint = lerp(_DeepShadowColor.rgb, _ShadowColor.rgb, notDeep);
                half3 direct = lerp(shadowTint, _LitColor.rgb * mainLight.color, lit);

                half3 ambient = SampleSH(normalWS) * _AmbientStrength;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(screenUV);
                    ambient *= aoFactor.indirectAmbientOcclusion;
                    direct *= lerp(1.0h, aoFactor.directAmbientOcclusion, 0.5h);
                #endif

                half3 color = albedo * (direct + ambient);

                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    uint lightCount = GetAdditionalLightsCount();
                    #if USE_CLUSTER_LIGHT_LOOP
                    for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                    {
                        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                        Light light = GetAdditionalLight(lightIndex, positionWS, shadowMask);
                        half addLit = smoothstep(_RampThreshold - _RampSmoothness, _RampThreshold + _RampSmoothness, dot(normalWS, light.direction));
                        color += albedo * light.color * addLit * light.distanceAttenuation * smoothstep(0.35h, 0.65h, light.shadowAttenuation) * _AdditionalLightsStrength;
                    }
                    #endif
                    LIGHT_LOOP_BEGIN(lightCount)
                        Light light = GetAdditionalLight(lightIndex, positionWS, shadowMask);
                        half addLit = smoothstep(_RampThreshold - _RampSmoothness, _RampThreshold + _RampSmoothness, dot(normalWS, light.direction));
                        color += albedo * light.color * addLit * light.distanceAttenuation * smoothstep(0.35h, 0.65h, light.shadowAttenuation) * _AdditionalLightsStrength;
                    LIGHT_LOOP_END
                #endif

                half3 hatch = SampleHatch(positionWS, normalWS);
                half shade = 1.0h - lit;
                half deepShade = 1.0h - notDeep;
                half hatchAmount = saturate(hatch.r * shade + hatch.g * deepShade) * _HatchStrength;
                color = lerp(color, color * _HatchColor.rgb, hatchAmount);

                half rim = 1.0h - saturate(dot(normalWS, viewDirWS));
                half rimMask = smoothstep(_RimThreshold - _RimSmoothness, _RimThreshold + _RimSmoothness, rim);
                rimMask *= saturate(NdotL * 0.5h + 0.6h) * lerp(0.25h, 1.0h, castShadow);
                color += _RimColor.rgb * rimMask * _RimStrength * (albedo * 0.6h + 0.4h);

                color += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv0).rgb * _EmissionColor.rgb;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv0 : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv0 : TEXCOORD0;
            };

            Varyings OutlineVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionVS = TransformWorldToView(TransformObjectToWorld(input.positionOS.xyz));
                positionVS.z -= _OutlineDepthPush;
                float4 positionCS = TransformWViewToHClip(positionVS);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float2 normalCS = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;
                float3 normalVS = mul((float3x3)UNITY_MATRIX_V, normalWS);
                float2 direction = normalCS / max(length(normalCS), 1e-5) * smoothstep(0.25, 0.7, length(normalVS.xy));
                positionCS.xy += direction * (_OutlineWidth * 2.0 / _ScreenParams.xy) * positionCS.w;
                output.positionCS = positionCS;
                output.uv0 = input.uv0;
                return output;
            }

            half4 OutlineFrag(Varyings input) : SV_Target
            {
                ClipBaseAlpha(input.uv0);
                return half4(_OutlineColor.rgb, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv0 : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv0 : TEXCOORD0;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                output.positionCS = ApplyShadowClamping(positionCS);
                output.uv0 = input.uv0;
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                ClipBaseAlpha(input.uv0);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv0 : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv0 : TEXCOORD0;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv0 = input.uv0;
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                ClipBaseAlpha(input.uv0);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv0 : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv0 : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            Varyings NormalsVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv0 = input.uv0;
                return output;
            }

            half4 NormalsFrag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                ClipBaseAlpha(input.uv0);
                float3 normalWS = normalize(input.normalWS);
                normalWS = isFrontFace ? normalWS : -normalWS;
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                    half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);
                    return half4(packedNormalWS, 0.0);
                #else
                    return half4(NormalizeNormalPerPixel(normalWS), 0.0);
                #endif
            }
            ENDHLSL
        }
    }
}

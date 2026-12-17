Shader "Dadeni/InkPaperFullscreen"
{
    Properties
    {
        _InkColor ("Ink Color", Color) = (0.08,0.05,0.1,1)
        _InkStrength ("Ink Strength", Range(0,1)) = 0.9
        _InkKeepsHue ("Ink Keeps Surface Hue", Range(0,1)) = 0.35
        _LineWidth ("Line Width (px)", Range(0.5,5)) = 1.6
        _LineWidthVariation ("Line Width Variation", Range(0,1)) = 0.45
        _DepthThreshold ("Depth Threshold (world units)", Float) = 0.25
        _NormalThreshold ("Normal Threshold", Range(0,2)) = 0.6
        _NormalEdgeStrength ("Normal Edge Strength", Range(0,1)) = 1
        _Wobble ("Line Wobble (px)", Range(0,4)) = 0.9
        _WobbleFrequency ("Wobble Frequency", Float) = 0.02
        _LineBreakup ("Line Breakup", Range(0,1)) = 0.2
        _PaperMap ("Paper", 2D) = "gray" {}
        _PaperTiling ("Paper Tiling (px per tile)", Float) = 1024
        _PaperStrength ("Paper Strength", Range(0,1)) = 0.25
        _PaperShadowBoost ("Paper Shadow Boost", Range(0,1)) = 0.6
        _Posterize ("Posterize Steps (0 = off)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "InkPaper"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            half4 _InkColor;
            half _InkStrength;
            half _InkKeepsHue;
            float _LineWidth;
            float _LineWidthVariation;
            float _DepthThreshold;
            float _NormalThreshold;
            half _NormalEdgeStrength;
            float _Wobble;
            float _WobbleFrequency;
            half _LineBreakup;
            TEXTURE2D(_PaperMap);
            SAMPLER(sampler_PaperMap);
            float _PaperTiling;
            half _PaperStrength;
            half _PaperShadowBoost;
            float _Posterize;

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float EyeDepth(float2 uv)
            {
                float raw = SampleSceneDepth(uv);
                if (unity_OrthoParams.w > 0.5)
                {
                    #if UNITY_REVERSED_Z
                        raw = 1.0 - raw;
                    #endif
                    return lerp(_ProjectionParams.y, _ProjectionParams.z, raw);
                }
                return LinearEyeDepth(raw, _ZBufferParams);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half3 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;

                float2 texel = 1.0 / _ScreenParams.xy;
                float2 pixel = uv * _ScreenParams.xy;
                float frequency = _WobbleFrequency;
                float2 wobble = float2(ValueNoise(pixel * frequency), ValueNoise(pixel * frequency + 17.31)) * 2.0 - 1.0;
                float2 centerUV = uv + wobble * _Wobble * texel;
                float width = _LineWidth * lerp(1.0, lerp(0.45, 1.45, ValueNoise(pixel * frequency * 0.6 + 41.7)), _LineWidthVariation);
                float2 offset = texel * width;

                float2 uvA = centerUV + float2(-offset.x, -offset.y);
                float2 uvB = centerUV + float2(offset.x, offset.y);
                float2 uvC = centerUV + float2(offset.x, -offset.y);
                float2 uvD = centerUV + float2(-offset.x, offset.y);

                float dA = EyeDepth(uvA);
                float dB = EyeDepth(uvB);
                float dC = EyeDepth(uvC);
                float dD = EyeDepth(uvD);
                float depthDelta = sqrt((dB - dA) * (dB - dA) + (dD - dC) * (dD - dC));
                float depthEdge = smoothstep(_DepthThreshold, _DepthThreshold * 1.6, depthDelta);

                float3 nA = SampleSceneNormals(uvA);
                float3 nB = SampleSceneNormals(uvB);
                float3 nC = SampleSceneNormals(uvC);
                float3 nD = SampleSceneNormals(uvD);
                float normalDelta = sqrt(dot(nB - nA, nB - nA) + dot(nD - nC, nD - nC));
                float nearest = min(min(dA, dB), min(dC, dD));
                float normalFade = 1.0 - smoothstep(_ProjectionParams.z * 0.9, _ProjectionParams.z * 0.98, nearest);
                float normalEdge = smoothstep(_NormalThreshold, _NormalThreshold + 0.25, normalDelta) * normalFade * _NormalEdgeStrength;

                float edge = max(depthEdge, normalEdge);
                float breakup = saturate(ValueNoise(pixel * frequency * 2.3 + 3.1) * 1.8 - 0.25);
                edge *= lerp(1.0, breakup, _LineBreakup);

                half3 ink = lerp(_InkColor.rgb, color * _InkColor.rgb * 3.0, _InkKeepsHue);
                color = lerp(color, ink, saturate(edge) * _InkStrength);

                half paper = SAMPLE_TEXTURE2D(_PaperMap, sampler_PaperMap, pixel / _PaperTiling).r;
                half luminance = dot(color, half3(0.2126h, 0.7152h, 0.0722h));
                half shadowWeight = lerp(1.0h, saturate(1.2h - luminance * 1.4h) * 1.6h, _PaperShadowBoost);
                color *= 1.0h + (paper - 0.5h) * 2.0h * _PaperStrength * shadowWeight;

                if (_Posterize > 0.5)
                {
                    half3 encoded = LinearToSRGB(saturate(color));
                    encoded = floor(encoded * _Posterize + 0.5h) / _Posterize;
                    color = SRGBToLinear(encoded);
                }

                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}

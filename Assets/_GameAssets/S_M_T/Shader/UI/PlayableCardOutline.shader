Shader "Deckbuilder/UI/PlayableCardOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Subject Distance Map", 2D) = "white" {}
        _SubjectReach ("Distance Map Reach (of subject height)", Float) = 0.22
        _CornerRadius ("Corner Radius", Float) = 12
        _JoinSoftness ("Subject Join Softness", Range(0.01, 30)) = 8

        _OutlineColor ("Outline Color", Color) = (0.03, 0.02, 0.03, 1)
        _OutlineWidth ("Outline Width", Float) = 5.5
        _WaveHeight ("Wave Height", Float) = 1.8
        _WaveLength ("Wave Length", Float) = 34
        _WaveSpeed ("Wave Scroll Speed", Float) = 14

        _GlowColor ("Glow Color", Color) = (1, 0.5, 0.04, 1)
        _RingWidth ("Glow Ring Width", Float) = 5
        _HaloWidth ("Glow Halo Width", Float) = 26
        _HaloStrength ("Glow Halo Strength", Range(0, 1)) = 0.75
        _HaloFalloff ("Glow Halo Falloff", Range(0.5, 8)) = 1.8
        _PulseColor ("Pulse Color", Color) = (1, 0.68, 0.2, 1)
        _PulseSpeed ("Pulse Speed", Float) = 0.8
        _PulseStrength ("Pulse Strength", Range(0, 1)) = 0.5

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "False"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"

            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct Attributes
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float4 positionAndHalfSize : TEXCOORD0;
                float4 subject : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float4 positionAndHalfSize : TEXCOORD0;
                float4 subject : TEXCOORD1;
                float4 worldPosition : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _ClipRect;

            float _SubjectReach;
            float _CornerRadius;
            float _JoinSoftness;
            fixed4 _OutlineColor;
            float _OutlineWidth;
            float _WaveHeight;
            float _WaveLength;
            float _WaveSpeed;
            fixed4 _GlowColor;
            float _RingWidth;
            float _HaloWidth;
            float _HaloStrength;
            float _HaloFalloff;
            fixed4 _PulseColor;
            float _PulseSpeed;
            float _PulseStrength;

            float DistanceToCard(float2 position, float2 halfSize)
            {
                float2 corner = abs(position) - halfSize + _CornerRadius;
                return length(max(corner, 0.0)) + min(max(corner.x, corner.y), 0.0) - _CornerRadius;
            }

            float DistanceToSubject(float2 position, float4 subject)
            {
                float reach = subject.w * _SubjectReach;
                float2 mapHalfSize = subject.zw * 0.5 + reach;
                float2 fromCenter = position - subject.xy;
                float2 inMap = clamp(fromCenter, -mapHalfSize, mapHalfSize);
                float2 uv = inMap / (mapHalfSize * 2.0) + 0.5;
                return tex2Dlod(_MainTex, float4(uv, 0, 0)).r * reach + length(fromCenter - inMap);
            }

            float DistanceToShape(float2 position, float2 halfSize, float4 subject)
            {
                float card = DistanceToCard(position, halfSize);

                if (subject.w <= 0.0)
                    return card;

                float subjectDistance = DistanceToSubject(position, subject);
                float blend = saturate(0.5 + 0.5 * (subjectDistance - card) / _JoinSoftness);
                return lerp(subjectDistance, card, blend) - _JoinSoftness * blend * (1.0 - blend);
            }

            float ScrollingWave(float along, float direction)
            {
                float phase = (along - direction * _Time.y * _WaveSpeed) * 6.2831853 / _WaveLength;
                return sin(phase) * 0.75 + sin(phase * 0.43 + 1.7) * 0.25;
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.worldPosition = input.vertex;
                output.vertex = UnityObjectToClipPos(output.worldPosition);
                output.positionAndHalfSize = input.positionAndHalfSize;
                output.subject = input.subject;
                output.color = input.color;
                return output;
            }

            fixed4 Fragment(Varyings input) : SV_Target
            {
                float2 position = input.positionAndHalfSize.xy;
                float2 halfSize = input.positionAndHalfSize.zw;

                float shape = DistanceToShape(position, halfSize, input.subject);
                float2 slope = float2(
                    DistanceToShape(position + float2(1.5, 0), halfSize, input.subject),
                    DistanceToShape(position + float2(0, 1.5), halfSize, input.subject)) - shape;
                float2 outward = slope / max(length(slope), 0.0001);

                float wave = outward.y * outward.y * ScrollingWave(position.x, sign(outward.y))
                    + outward.x * outward.x * ScrollingWave(position.y, -sign(outward.x));

                float pixel = max(fwidth(position.x) + fwidth(position.y), 0.0001) * 0.75;
                float fromOutline = shape - _OutlineWidth - wave * _WaveHeight;
                float outline = saturate(0.5 - fromOutline / pixel);

                float ring = saturate(0.5 - (fromOutline - _RingWidth) / pixel);
                float remaining = saturate(1.0 - (fromOutline - _RingWidth) / _HaloWidth);
                float halo = pow(remaining, _HaloFalloff) * _HaloStrength;
                float spread = saturate(fromOutline / (_RingWidth + _HaloWidth));
                float pulse = saturate(1.0 - abs(frac(_Time.y * _PulseSpeed - spread) - 0.5) * 4.0) * _PulseStrength;
                float glow = max(ring, halo * (1.0 + pulse)) * input.color.r;

                fixed4 color;
                float glowBehind = saturate(glow) * (1.0 - outline);
                float coverage = outline + glowBehind;
                float3 glowColor = lerp(_GlowColor.rgb, _PulseColor.rgb, pulse);
                color.rgb = (_OutlineColor.rgb * outline + glowColor * glowBehind) / max(coverage, 0.0001);
                color.a = coverage * input.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(input.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}

Shader "Deckbuilder/DisplacementGhost"
{
    Properties
    {
        _BodyColor ("Body Color", Color) = (0.85, 0.92, 1, 0.18)
        _RimColor ("Rim Color", Color) = (0.9, 0.96, 1, 0.85)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.2
        _PulseSpeed ("Pulse Speed", Float) = 2.5
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BodyColor;
            half4 _RimColor;
            half _RimPower;
            half _PulseSpeed;
            half _PulseAmount;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
        };

        Varyings Vert(Attributes _input)
        {
            Varyings _output;
            VertexPositionInputs _position = GetVertexPositionInputs(_input.positionOS.xyz);
            _output.positionCS = _position.positionCS;
            _output.positionWS = _position.positionWS;
            _output.normalWS = TransformObjectToWorldNormal(_input.normalOS);
            return _output;
        }
        ENDHLSL

        Pass
        {
            Name "GhostDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth

            half4 FragDepth(Varyings _input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Ghost"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragGhost

            half4 FragGhost(Varyings _input) : SV_Target
            {
                float3 _viewDirection = normalize(GetWorldSpaceViewDir(_input.positionWS));
                half _facing = saturate(dot(normalize(_input.normalWS), _viewDirection));
                half _rim = pow(1 - _facing, _RimPower);
                half _pulse = 1 - _PulseAmount * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed));
                half4 _color = lerp(_BodyColor, _RimColor, _rim);
                _color.a *= _pulse;
                return _color;
            }
            ENDHLSL
        }
    }
}

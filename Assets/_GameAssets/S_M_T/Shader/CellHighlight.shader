Shader "Deckbuilder/CellHighlight"
{
    Properties
    {
        _FillColor ("Fill Color", Color) = (0.2, 0.7, 0.4, 0.4)
        _EdgeColor ("Edge Color", Color) = (0.5, 1, 0.6, 1)
        _InkColor ("Ink Color", Color) = (0.02, 0.02, 0.03, 0.8)
        _Glow ("Glow", Float) = 1
        _Pulse ("Pulse", Range(0, 1)) = 0
        _Inset ("Inset", Range(0, 0.5)) = 0.05
        _CornerRadius ("Corner Radius", Range(0, 0.5)) = 0.14
        _EdgeWidth ("Edge Width", Range(0, 0.3)) = 0.06
        _InkWidth ("Ink Width", Range(0, 0.2)) = 0.03
        _CenterFill ("Center Fill", Range(0, 1)) = 0.6
        _FillFalloff ("Fill Falloff", Range(0.02, 1)) = 0.35
        _HatchStrength ("Hatch Strength", Range(0, 1)) = 0
        _CornerBracket ("Corner Bracket", Range(0, 0.5)) = 0
        _CrossSize ("Cross Size", Range(0, 0.5)) = 0
        _WallColor ("Wall Color", Color) = (1, 0.3, 0.1, 1)
        _WallHeight ("Wall Height", Float) = 0
        _PathWidth ("Path Width", Float) = 0.1
        _ArrowWidth ("Arrow Width", Float) = 0.36
        _ArrowLength ("Arrow Length", Float) = 0.55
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

        Pass
        {
            Name "CellHighlight"
            Tags { "LightMode" = "UniversalForward" }

            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 surface : TEXCOORD0;
                float4 openSides : TEXCOORD1;
                float4 openCorners : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 surface : TEXCOORD0;
                nointerpolation float4 openSides : TEXCOORD1;
                nointerpolation float4 openCorners : TEXCOORD2;
                float2 ground : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _FillColor;
                half4 _EdgeColor;
                half4 _InkColor;
                half4 _WallColor;
                float _Glow;
                float _Pulse;
                float _Inset;
                float _CornerRadius;
                float _EdgeWidth;
                float _InkWidth;
                float _CenterFill;
                float _FillFalloff;
                float _HatchStrength;
                float _CornerBracket;
                float _CrossSize;
                float _WallHeight;
                float _PathWidth;
                float _ArrowWidth;
                float _ArrowLength;
            CBUFFER_END

            static const float HatchSpacing = 0.36;
            static const float HatchCoverage = 0.42;
            static const float2 HatchDirection = float2(0.94, 0.342);
            static const float EdgeWobble = 0.02;
            static const float BrushStrength = 0.25;

            Varyings Vertex(Attributes _input)
            {
                Varyings _output;
                float3 _world = TransformObjectToWorld(_input.positionOS.xyz);
                _output.positionCS = TransformWorldToHClip(_world);
                _output.surface = _input.surface;
                _output.openSides = _input.openSides;
                _output.openCorners = _input.openCorners;
                _output.ground = _world.xz;

                return _output;
            }

            float Hash(float2 _point)
            {
                float3 _folded = frac(float3(_point.xyx) * 0.1031);
                _folded += dot(_folded, _folded.yzx + 33.33);

                return frac((_folded.x + _folded.y) * _folded.z);
            }

            float Noise(float2 _point)
            {
                float2 _cell = floor(_point);
                float2 _local = frac(_point);
                _local = _local * _local * (3 - 2 * _local);

                return lerp(
                    lerp(Hash(_cell), Hash(_cell + float2(1, 0)), _local.x),
                    lerp(Hash(_cell + float2(0, 1)), Hash(_cell + float2(1, 1)), _local.x),
                    _local.y);
            }

            half4 Over(half4 _under, half3 _color, float _alpha)
            {
                return half4(_color * _alpha + _under.rgb * (1 - _alpha), _alpha + _under.a * (1 - _alpha));
            }

            float CornerDistance(float2 _toSides, float _isConvex, float _isOpen, float _distance)
            {
                float2 _inner = _toSides - _Inset;

                if (_isConvex > 0.5 && all(_inner < _CornerRadius))
                    return min(_distance, _Inset + _CornerRadius - length(_CornerRadius - _inner));

                return _isOpen > 0.5 ? min(_distance, length(_toSides)) : _distance;
            }

            float ShapeDistance(float2 _uv, float4 _sides, float4 _corners)
            {
                float4 _toSides = float4(1 - _uv.x, 1 - _uv.y, _uv.x, _uv.y);
                float4 _open = lerp(10, _toSides, _sides);
                float _distance = min(min(_open.x, _open.y), min(_open.z, _open.w));

                _distance = CornerDistance(_toSides.xy, _sides.x * _sides.y, _corners.x, _distance);
                _distance = CornerDistance(_toSides.zy, _sides.z * _sides.y, _corners.y, _distance);
                _distance = CornerDistance(_toSides.zw, _sides.z * _sides.w, _corners.z, _distance);
                _distance = CornerDistance(_toSides.xw, _sides.x * _sides.w, _corners.w, _distance);

                return _distance - _Inset;
            }

            half4 SampleZone(Varyings _input, float _pixel, float _wobble)
            {
                float2 _uv = _input.surface.xy;
                float _aa = _pixel * 0.6;
                float _distance = ShapeDistance(_uv, _input.openSides, _input.openCorners) + _wobble * EdgeWobble;
                float _brush = lerp(1, 0.35 + 1.1 * Noise(_input.ground * float2(1.7, 5.3)), BrushStrength);
                float _pulse = 1 + _Pulse * sin(_Time.y * 4);

                float2 _fromCenter = abs(_uv - 0.5);
                float _bracket = _CornerBracket > 0 ? smoothstep(_CornerBracket - _aa, _CornerBracket + _aa, min(_fromCenter.x, _fromCenter.y)) : 1;
                float _hasEdge = step(0.001, _EdgeWidth) * _bracket;

                float _inside = smoothstep(-_aa, _aa, _distance);
                float _pastEdge = smoothstep(_EdgeWidth - _aa, _EdgeWidth + _aa, _distance);
                float _ink = smoothstep(-_InkWidth - _aa, -_InkWidth + _aa, _distance)
                    * (1 - smoothstep(_EdgeWidth + _InkWidth - _aa, _EdgeWidth + _InkWidth + _aa, _distance));

                float _fill = lerp(_CenterFill, 1, exp(-max(0, _distance - _EdgeWidth) / _FillFalloff));
                _fill = saturate(_fill * _FillColor.a * _brush * _pulse) * _inside * _input.surface.w;

                float _across = (dot(_input.ground, HatchDirection) + _wobble * 0.05) / HatchSpacing;
                float _wave = abs(frac(_across) - 0.5) * 2;
                float _waveAa = _pixel * 8;
                float _hatch = (1 - smoothstep(HatchCoverage - _waveAa, HatchCoverage + _waveAa, _wave)) * _HatchStrength * _inside * _input.surface.w;

                float2 _arm = _fromCenter + _wobble * 0.012;
                float _crossDistance = max(min(_arm.x, _arm.y), max(_arm.x, _arm.y) - _CrossSize);
                float _hasCross = step(0.001, _CrossSize);
                float _cross = (1 - smoothstep(0.028 - _aa, 0.028 + _aa, _crossDistance)) * _hasCross;
                float _crossInk = (1 - smoothstep(0.055 - _aa, 0.055 + _aa, _crossDistance)) * _hasCross;

                half4 _color = half4(0, 0, 0, 0);
                _color = Over(_color, _FillColor.rgb * _Glow, _fill);
                _color = Over(_color, _EdgeColor.rgb, _hatch);
                _color = Over(_color, _InkColor.rgb, _InkColor.a * _ink * _hasEdge);
                _color = Over(_color, _EdgeColor.rgb * _Glow * _pulse, _EdgeColor.a * _inside * (1 - _pastEdge) * _hasEdge);
                _color = Over(_color, _InkColor.rgb, _InkColor.a * _crossInk);
                _color = Over(_color, _EdgeColor.rgb, _EdgeColor.a * _cross);

                return _color;
            }

            float FlameDistance(float _along, float _height, float _density, float _seed)
            {
                float _sway = (Noise(float2(_along * 1.5, _Time.y * 2 + _seed)) - 0.5) * _height * 0.8;
                float _position = _along * _density + _sway + _seed;
                float _column = floor(_position);
                float _reach = lerp(0.35, 1, Noise(float2(_column * 7.3 + _seed, _Time.y * 2.6)));
                float _narrowing = 1 - abs(frac(_position) - 0.5) * 2;

                return _reach * sqrt(_narrowing) - _height;
            }

            half4 SampleWall(Varyings _input, float _pixel)
            {
                float _along = _input.surface.x;
                float _height = _input.surface.y;
                float _aa = _pixel * 1.5 + 0.02;

                float _outer = max(FlameDistance(_along, _height, 3.4, 0), FlameDistance(_along, _height * 1.25, 5.1, 3.7));
                float _inner = FlameDistance(_along, _height * 1.9, 3.4, 0);
                float _haze = pow(saturate(1 - _height), 3) * 0.45;

                half4 _color = half4(_WallColor.rgb * _haze * _WallColor.a, 0);
                _color = Over(_color, _WallColor.rgb * _Glow, _WallColor.a * smoothstep(0, _aa, _outer) * lerp(0.95, 0.5, _height));
                _color = Over(_color, _EdgeColor.rgb * _Glow * 1.3, _WallColor.a * smoothstep(0, _aa, _inner));

                return _color;
            }

            half4 SamplePath(Varyings _input, float _pixel, float _wobble)
            {
                float _side = abs(_input.surface.x);
                float _toTip = _input.surface.y;
                float _fromStart = _input.surface.w - _toTip;
                float _aa = _pixel * 0.6;

                float _halfWidth = _PathWidth * lerp(0.45, 1, smoothstep(0, 1.2, _fromStart));
                float _body = min(_halfWidth - _side, min(_toTip - _ArrowLength * 0.6, _fromStart - 0.04));
                float _slope = _ArrowWidth / _ArrowLength;
                float _notch = _ArrowLength - _toTip - (_ArrowWidth - _side) * 0.35;
                float _head = min((_toTip * _slope - _side) / sqrt(1 + _slope * _slope), _notch);
                float _distance = max(_body, _head) + _wobble * 0.02 - 0.03;

                float _flow = frac((_toTip + _side * 0.8) / 0.9 + _Time.y * 0.9);
                float _spark = smoothstep(0.55, 0.75, _flow) * (1 - smoothstep(0.9, 1, _flow));

                half4 _color = half4(0, 0, 0, 0);
                _color = Over(_color, _InkColor.rgb, _InkColor.a * smoothstep(-_InkWidth - _aa, -_InkWidth + _aa, _distance));
                _color = Over(_color, lerp(_FillColor.rgb, _EdgeColor.rgb, _spark) * _Glow, _FillColor.a * smoothstep(-_aa, _aa, _distance));

                return _color;
            }

            half4 Fragment(Varyings _input) : SV_Target
            {
                float _pixel = min(length(fwidth(_input.surface.xy)), 0.04) + 1e-5;
                float _wobble = (Noise(_input.ground * 2.3) - 0.5) * 1.4 + (Noise(_input.ground * 7.1) - 0.5) * 0.6;

                if (_input.surface.z < 0.5)
                    return SampleZone(_input, _pixel, _wobble);

                if (_input.surface.z < 1.5)
                    return SampleWall(_input, _pixel);

                return SamplePath(_input, _pixel, _wobble);
            }
            ENDHLSL
        }
    }

    Fallback Off
}

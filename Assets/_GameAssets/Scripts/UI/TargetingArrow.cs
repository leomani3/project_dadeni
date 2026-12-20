using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

public enum TargetingArrowType
{
    PlayerMissesEnemies,
    PlayerHitsEnemy,
    PlayerTargetsSelf,
    EnemyAttack,
}

public struct TargetingArrowRequest
{
    public Vector3 attackerGround;
    public Vector3 attackerHitPoint;
    public Vector3 targetGround;
    public TargetingArrowType type;
}

[RequireComponent(typeof(RectTransform))]
public class TargetingArrow : MonoBehaviour
{
    private const int LengthSampleCount = 24;

    [Serializable]
    private struct Look
    {
        [Required] public Sprite head;
        [Required] public Sprite segment;
        [Min(0f)] public float gapBeforeTargetCenter;
    }

    [SerializeField, Required] private RectTransform _rectTransform;
    [SerializeField, Required] private Image _head;
    [SerializeField, Required] private Image _segmentTemplate;
    [SerializeField, Required] private RectTransform _groundShadow;
    [SerializeField] private Look _playerMissesEnemiesLook;
    [SerializeField] private Look _playerHitsEnemyLook;
    [SerializeField] private Look _enemyAttackLook;
    [SerializeField, Required] private Sprite _selfSegment;
    [SerializeField, Min(1f)] private float _segmentSpacing = 28f;
    [SerializeField] private Vector2 _segmentScaleRange = new Vector2(0.6f, 1f);
    [SerializeField, Range(0f, 1f)] private float _headLengthFreeOfSegments = 0.86f;
    [SerializeField, Range(0.1f, 1f)] private float _smallestHeadScale = 0.65f;
    [SerializeField, Range(0.1f, 1f)] private float _largestHeadShareOfCurve = 0.4f;
    [SerializeField] private Vector2 _attackerHalfSize = new Vector2(0.65f, 1.35f);
    [SerializeField, Range(0f, 0.5f)] private float _largestGapShareOfCurve = 0.3f;
    [SerializeField, Range(0f, 1f)] private float _shadowStartRatio = 0.18f;
    [SerializeField, Range(0f, 0.5f)] private float _bowRatio = 0.2f;
    [SerializeField, Required] private float[] _selfStreamAngles = { 30f, 150f, 210f, 270f, 330f };
    [SerializeField] private Vector2 _selfStreamRadiusRange = new Vector2(0.6f, 2.1f);
    [SerializeField, Range(0f, 1f)] private float _selfStreamBowRatio = 0.3f;
    [SerializeField, Min(1f)] private float _selfStreamSpacing = 24f;
    [SerializeField] private float _selfStreamSpeed = 36f;
    [SerializeField, Range(0.01f, 0.5f)] private float _selfStreamFadeShare = 0.25f;

    private readonly List<Image> _segments = new List<Image>();
    private readonly float[] _curveLengths = new float[LengthSampleCount + 1];
    private int _lastShownFrame;

    public bool IsShownThisFrame => gameObject.activeSelf && _lastShownFrame == Time.frameCount;

    private void Reset()
    {
        _rectTransform = GetComponent<RectTransform>();
    }

    public void ShowThisFrame(TargetingArrowRequest _request, Camera _worldCamera, Camera _canvasCamera)
    {
        _lastShownFrame = Time.frameCount;
        gameObject.SetActive(true);

        bool _isSelfTarget = _request.type == TargetingArrowType.PlayerTargetsSelf;
        _head.gameObject.SetActive(!_isSelfTarget);
        _groundShadow.gameObject.SetActive(!_isSelfTarget);

        if (_isSelfTarget)
        {
            PlaceSelfStreams(_request.attackerGround, _worldCamera, _canvasCamera);
            return;
        }

        Vector2 _attackerGround = WorldToLocalPosition(_request.attackerGround, _worldCamera, _canvasCamera);
        Vector2 _attackerHitPoint = WorldToLocalPosition(_request.attackerHitPoint, _worldCamera, _canvasCamera);
        Vector2 _targetGround = WorldToLocalPosition(_request.targetGround, _worldCamera, _canvasCamera);
        float _worldUnitSize = (_attackerHitPoint.y - _attackerGround.y) / (_request.attackerHitPoint.y - _request.attackerGround.y);

        PlaceTowardTarget(GetLook(_request.type), _attackerGround, _attackerHitPoint, _targetGround, _worldUnitSize);
    }

    private Look GetLook(TargetingArrowType _type)
    {
        switch (_type)
        {
            case TargetingArrowType.PlayerMissesEnemies:
                return _playerMissesEnemiesLook;
            case TargetingArrowType.PlayerHitsEnemy:
                return _playerHitsEnemyLook;
            case TargetingArrowType.EnemyAttack:
                return _enemyAttackLook;
            default:
                throw new ArgumentOutOfRangeException(nameof(_type), _type, null);
        }
    }

    private void PlaceSelfStreams(Vector3 _ground, Camera _worldCamera, Camera _canvasCamera)
    {
        Vector3 _groundRight = _worldCamera.transform.right;
        Vector3 _groundForward = Vector3.Cross(_groundRight, Vector3.up);
        float _scroll = Mathf.Repeat(Time.unscaledTime * _selfStreamSpeed / _selfStreamSpacing, 1f);
        int _usedCount = 0;

        foreach (float _angle in _selfStreamAngles)
        {
            float _radians = _angle * Mathf.Deg2Rad;
            Vector3 _outward = _groundRight * Mathf.Cos(_radians) + _groundForward * Mathf.Sin(_radians);
            Vector2 _from = WorldToLocalPosition(_ground + _outward * _selfStreamRadiusRange.y, _worldCamera, _canvasCamera);
            Vector2 _to = WorldToLocalPosition(_ground + _outward * _selfStreamRadiusRange.x, _worldCamera, _canvasCamera);
            Vector2 _control = GetBowControl(_from, _to, _selfStreamBowRatio);
            Vector3 _uprightScale = GetUprightScale(_from, _to);

            MeasureCurve(_from, _control, _to);
            float _curveLength = _curveLengths[LengthSampleCount];

            for (float _distance = _scroll * _selfStreamSpacing; _distance < _curveLength; _distance += _selfStreamSpacing)
            {
                float _progress = _distance / _curveLength;
                float _opacity = Mathf.Clamp01(Mathf.Min(_progress, 1f - _progress) / _selfStreamFadeShare);
                Vector3 _scale = _uprightScale * Mathf.Lerp(_segmentScaleRange.x, _segmentScaleRange.y, _progress);
                PlaceSegment(_usedCount, _selfSegment, _from, _control, _to, _distance, _scale, _opacity);
                _usedCount++;
            }
        }

        HideSegmentsFrom(_usedCount);
    }

    private void PlaceTowardTarget(Look _look, Vector2 _attackerGround, Vector2 _from, Vector2 _to, float _worldUnitSize)
    {
        Vector2 _direction = (_to - _from).normalized;
        Vector2 _control = GetBowControl(_from, _to, _bowRatio);

        MeasureCurve(_from, _control, _to);
        float _curveLength = _curveLengths[LengthSampleCount];
        float _largestGap = _curveLength * _largestGapShareOfCurve;
        float _start = Mathf.Min(_largestGap, Vector2.Scale(_direction, _attackerHalfSize).magnitude * _worldUnitSize);
        float _tip = _curveLength - Mathf.Min(_largestGap, _look.gapBeforeTargetCenter * _worldUnitSize);

        PlaceGroundShadow(_attackerGround, _to);
        PlacePieces(_look, _from, _control, _to, _start, _tip, GetUprightScale(_from, _to));
    }

    private void PlacePieces(Look _look, Vector2 _from, Vector2 _control, Vector2 _to, float _start, float _tip, Vector3 _uprightScale)
    {
        float _fullHeadLength = _head.rectTransform.rect.width;
        float _headScale = Mathf.Clamp(_curveLengths[LengthSampleCount] * _largestHeadShareOfCurve / _fullHeadLength, _smallestHeadScale, 1f);
        float _headLength = _fullHeadLength * _headScale;

        PlaceBody(_look.segment, _from, _control, _to, _start, _tip - _headLength * _headLengthFreeOfSegments, _uprightScale * _headScale);
        PlaceHead(_look.head, _from, _control, _to, _tip, _headLength, _uprightScale * _headScale);
    }

    private void LateUpdate()
    {
        if (_lastShownFrame < Time.frameCount - 1)
            gameObject.SetActive(false);
    }

    private void PlaceGroundShadow(Vector2 _attackerGround, Vector2 _targetGround)
    {
        Vector2 _start = Vector2.Lerp(_attackerGround, _targetGround, _shadowStartRatio);
        Vector2 _direction = _targetGround - _start;
        _groundShadow.anchoredPosition = _start;
        _groundShadow.localRotation = GetRotationAlong(_direction);
        _groundShadow.sizeDelta = new Vector2(_direction.magnitude, _groundShadow.sizeDelta.y);
    }

    private void PlaceHead(Sprite _sprite, Vector2 _from, Vector2 _control, Vector2 _to, float _tipDistance, float _headLength, Vector3 _scale)
    {
        RectTransform _headTransform = _head.rectTransform;
        Vector2 _tip = EvaluateBezier(_from, _control, _to, GetCurveRatioAtDistance(_tipDistance));
        Vector2 _back = EvaluateBezier(_from, _control, _to, GetCurveRatioAtDistance(_tipDistance - _headLength));

        _head.sprite = _sprite;
        _headTransform.anchoredPosition = _tip;
        _headTransform.localRotation = GetRotationAlong(_tip - _back);
        _headTransform.localScale = _scale;
        _headTransform.SetAsLastSibling();
    }

    private void PlaceBody(Sprite _sprite, Vector2 _from, Vector2 _control, Vector2 _to, float _bodyStart, float _bodyEnd, Vector3 _scale)
    {
        float _bodyLength = Mathf.Max(0f, _bodyEnd - _bodyStart);
        int _segmentCount = Mathf.RoundToInt(_bodyLength / _segmentSpacing);

        for (int i = 0; i < _segmentCount; i++)
        {
            float _distance = _bodyStart + (i + 0.5f) * _bodyLength / _segmentCount;
            Vector3 _segmentScale = _scale * Mathf.Lerp(_segmentScaleRange.x, _segmentScaleRange.y, _distance / _bodyEnd);
            PlaceSegment(i, _sprite, _from, _control, _to, _distance, _segmentScale, 1f);
        }

        HideSegmentsFrom(_segmentCount);
    }

    private void PlaceSegment(int _index, Sprite _sprite, Vector2 _from, Vector2 _control, Vector2 _to, float _distance, Vector3 _scale, float _opacity)
    {
        _segmentTemplate.gameObject.SetActive(false);

        while (_segments.Count <= _index)
            _segments.Add(Instantiate(_segmentTemplate, _rectTransform));

        Image _segment = _segments[_index];
        float _ratio = GetCurveRatioAtDistance(_distance);

        _segment.gameObject.SetActive(true);
        _segment.sprite = _sprite;
        _segment.color = new Color(1f, 1f, 1f, _opacity);
        _segment.rectTransform.anchoredPosition = EvaluateBezier(_from, _control, _to, _ratio);
        _segment.rectTransform.localRotation = GetRotationAlong(EvaluateBezierTangent(_from, _control, _to, _ratio));
        _segment.rectTransform.localScale = _scale;
    }

    private void HideSegmentsFrom(int _firstUnusedIndex)
    {
        for (int i = _firstUnusedIndex; i < _segments.Count; i++)
            _segments[i].gameObject.SetActive(false);
    }

    private Vector2 WorldToLocalPosition(Vector3 _worldPosition, Camera _worldCamera, Camera _canvasCamera)
    {
        Vector2 _screenPosition = _worldCamera.WorldToScreenPoint(_worldPosition);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_rectTransform, _screenPosition, _canvasCamera, out Vector2 _localPosition);
        return _localPosition;
    }

    private void MeasureCurve(Vector2 _from, Vector2 _control, Vector2 _to)
    {
        Vector2 _previous = _from;

        for (int i = 1; i <= LengthSampleCount; i++)
        {
            Vector2 _next = EvaluateBezier(_from, _control, _to, (float)i / LengthSampleCount);
            _curveLengths[i] = _curveLengths[i - 1] + Vector2.Distance(_previous, _next);
            _previous = _next;
        }
    }

    private float GetCurveRatioAtDistance(float _distance)
    {
        int _sample = 1;

        while (_sample < LengthSampleCount && _curveLengths[_sample] < _distance)
            _sample++;

        return (_sample - 1 + Mathf.InverseLerp(_curveLengths[_sample - 1], _curveLengths[_sample], _distance)) / LengthSampleCount;
    }

    private static Vector2 GetBowControl(Vector2 _from, Vector2 _to, float _bow)
    {
        Vector2 _path = _to - _from;
        Vector2 _upwardNormal = _path.x < 0f ? new Vector2(_path.y, -_path.x) : new Vector2(-_path.y, _path.x);
        return Vector2.Lerp(_from, _to, 0.5f) + _upwardNormal * (_bow * Mathf.Abs(_path.normalized.x));
    }

    private static Vector3 GetUprightScale(Vector2 _from, Vector2 _to)
    {
        return new Vector3(1f, _to.x < _from.x ? -1f : 1f, 1f);
    }

    private static Quaternion GetRotationAlong(Vector2 _direction)
    {
        return Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
    }

    private static Vector2 EvaluateBezier(Vector2 _from, Vector2 _control, Vector2 _to, float _t)
    {
        float _inverse = 1f - _t;
        return _inverse * _inverse * _from + 2f * _inverse * _t * _control + _t * _t * _to;
    }

    private static Vector2 EvaluateBezierTangent(Vector2 _from, Vector2 _control, Vector2 _to, float _t)
    {
        Vector2 _tangent = 2f * (1f - _t) * (_control - _from) + 2f * _t * (_to - _control);
        return _tangent.sqrMagnitude > 0.0001f ? _tangent : Vector2.up;
    }
}

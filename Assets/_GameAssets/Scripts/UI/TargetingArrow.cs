using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class TargetingArrow : MonoBehaviour
{
    private const int LengthSampleCount = 24;

    [SerializeField, Required] private RectTransform _rectTransform;
    [SerializeField, Required] private Image _head;
    [SerializeField, Required] private Image _segmentTemplate;
    [SerializeField, Min(1f)] private float _segmentSpacing = 24f;
    [SerializeField, Min(0f)] private float _headLength = 60f;
    [SerializeField] private float _headTipOffset;
    [SerializeField, Min(0f)] private float _arcHeightRatio = 0.35f;
    [SerializeField] private Vector2 _segmentScaleRange = new Vector2(0.45f, 1f);

    private readonly List<Image> _segments = new List<Image>();
    private readonly float[] _curveLengths = new float[LengthSampleCount + 1];
    private int _lastShownFrame;

    public bool IsShownThisFrame => gameObject.activeSelf && _lastShownFrame == Time.frameCount;

    private void Reset()
    {
        _rectTransform = GetComponent<RectTransform>();
    }

    public void ShowThisFrame(Vector3 _fromWorldPosition, Vector3 _toWorldPosition, Camera _worldCamera, Camera _canvasCamera)
    {
        _lastShownFrame = Time.frameCount;
        gameObject.SetActive(true);

        Vector3 _worldApex = Vector3.Lerp(_fromWorldPosition, _toWorldPosition, 0.5f)
            + Vector3.up * (Vector3.Distance(_fromWorldPosition, _toWorldPosition) * _arcHeightRatio);

        Vector2 _from = WorldToLocalPosition(_fromWorldPosition, _worldCamera, _canvasCamera);
        Vector2 _control = WorldToLocalPosition(_worldApex, _worldCamera, _canvasCamera);
        Vector2 _to = WorldToLocalPosition(_toWorldPosition, _worldCamera, _canvasCamera);

        PlaceSegments(_from, _control, _to);
        PlaceAlongCurve(_head.rectTransform, _from, _control, _to, 1f, _headTipOffset);
        _head.rectTransform.SetAsLastSibling();
    }

    private void LateUpdate()
    {
        if (_lastShownFrame < Time.frameCount - 1)
            gameObject.SetActive(false);
    }

    private void PlaceSegments(Vector2 _from, Vector2 _control, Vector2 _to)
    {
        MeasureCurve(_from, _control, _to);
        float _curveLength = _curveLengths[LengthSampleCount];
        float _bodyLength = Mathf.Max(0f, _curveLength - _headLength);
        int _segmentCount = Mathf.FloorToInt(_bodyLength / _segmentSpacing);
        EnsureSegments(_segmentCount);

        for (int i = 0; i < _segments.Count; i++)
        {
            bool _isUsed = i < _segmentCount;
            _segments[i].gameObject.SetActive(_isUsed);

            if (!_isUsed)
                continue;

            float _distance = (i + 0.5f) * _segmentSpacing;
            PlaceAlongCurve(_segments[i].rectTransform, _from, _control, _to, GetCurveRatioAtDistance(_distance));
            _segments[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(_segmentScaleRange.x, _segmentScaleRange.y, _distance / _curveLength);
        }
    }

    private void EnsureSegments(int _count)
    {
        _segmentTemplate.gameObject.SetActive(false);

        while (_segments.Count < _count)
            _segments.Add(Instantiate(_segmentTemplate, _rectTransform));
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

    private static void PlaceAlongCurve(RectTransform _element, Vector2 _from, Vector2 _control, Vector2 _to, float _t, float _forwardOffset = 0f)
    {
        Vector2 _position = EvaluateBezier(_from, _control, _to, _t);
        Vector2 _forward = EvaluateBezierTangent(_from, _control, _to, _t).normalized;

        _element.anchoredPosition = _position - _forward * _forwardOffset;
        _element.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_forward.y, _forward.x) * Mathf.Rad2Deg);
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

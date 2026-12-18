using System.Collections.Generic;
using MyBox;
using Sirenix.OdinInspector;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Utils;

public class CameraManager : Singleton<CameraManager>
{
    [SerializeField, Required] private Camera mainCam;
    [SerializeField, Required] private CinemachineBrain _brain;

    [Header("Focus Movement")]
    [SerializeField] private float _focusSmoothTime = 0.25f;
    [SerializeField] private float _maxFocusSpeed = 25f;

    [Header("Zoom")]
    [SerializeField, Range(0.1f, 1f)] private float _minZoomRatio = 0.5f;
    [SerializeField] private float _zoomStepRatio = 0.1f;
    [SerializeField] private float _zoomSmoothTime = 0.12f;

    [Header("Pan")]
    [SerializeField] private float _panStartDistance = 8f;

    [Header("Art Style")]
    [SerializeField, Required] private ScriptableRendererFeature _cavityFeature;
    [SerializeField] private Key _cavityToggleKey = Key.F2;

    private bool _isCavityAuthoredActive;
    private Transform _focusTarget;
    private Transform _drivenAnchor;
    private Vector3 _focusVelocity;
    private CinemachineCamera _zoomedCamera;
    private float _zoomedCameraAuthoredSize;
    private float _targetZoomRatio = 1f;
    private float _currentZoomRatio = 1f;
    private float _zoomVelocity;
    private Vector3 _panOffset;
    private Vector3 _anchorHomePosition;
    private bool _isPanPending;
    private bool _isPanning;
    private Vector2 _panPressPosition;
    private Vector2 _lastPanPointerPosition;
    private int _panEndedFrame = -1;
    private int _claimedPressFrame = -1;
    private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>();

    public Camera MainCam => mainCam;
    public bool IsPanning => _isPanning;
    public bool WasLeftClickedThisFrame => Mouse.current.leftButton.wasReleasedThisFrame && !_isPanning && _panEndedFrame != Time.frameCount;

    private void Reset()
    {
        mainCam = GetComponentInChildren<Camera>();
        _brain = GetComponentInChildren<CinemachineBrain>();
    }

    private void Awake()
    {
        _isCavityAuthoredActive = _cavityFeature.isActive;
    }

    private void Update()
    {
        if (Keyboard.current[_cavityToggleKey].wasPressedThisFrame)
            ToggleCavity();

        ReadZoomInput();
        ReadPanInput();
    }

    private void OnDestroy()
    {
        _cavityFeature.SetActive(_isCavityAuthoredActive);
        RestoreZoomedCameraSize();
    }

    public void ClaimPointerPress()
    {
        _claimedPressFrame = Time.frameCount;
        _isPanPending = false;
    }

    private void ReadZoomInput()
    {
        float _scroll = Mouse.current.scroll.ReadValue().y;

        if (Mathf.Approximately(_scroll, 0f) || IsPointerOverUI())
            return;

        _targetZoomRatio = Mathf.Clamp(_targetZoomRatio - Mathf.Sign(_scroll) * _zoomStepRatio, _minZoomRatio, 1f);
    }

    private void ReadPanInput()
    {
        Mouse _mouse = Mouse.current;
        Vector2 _pointer = _mouse.position.ReadValue();

        if (_mouse.leftButton.wasPressedThisFrame)
        {
            _isPanPending = _claimedPressFrame != Time.frameCount && _targetZoomRatio < 1f && !IsPointerOverUI();
            _panPressPosition = _pointer;
        }

        if (!_mouse.leftButton.isPressed)
        {
            if (_isPanning)
                _panEndedFrame = Time.frameCount;

            _isPanPending = false;
            _isPanning = false;
            return;
        }

        if (_isPanPending && Vector2.Distance(_pointer, _panPressPosition) >= _panStartDistance)
        {
            _isPanPending = false;
            _isPanning = true;
            _lastPanPointerPosition = _panPressPosition;
        }
    }

    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData _pointerData = new PointerEventData(EventSystem.current) { position = Mouse.current.position.ReadValue() };
        _uiRaycastResults.Clear();
        EventSystem.current.RaycastAll(_pointerData, _uiRaycastResults);

        foreach (RaycastResult _result in _uiRaycastResults)
        {
            if (_result.module is GraphicRaycaster)
                return true;
        }

        return false;
    }

    private void ApplyZoom()
    {
        CinemachineCamera _liveCamera = _brain.ActiveVirtualCamera as CinemachineCamera;

        if (_liveCamera != _zoomedCamera)
        {
            RestoreZoomedCameraSize();
            _zoomedCamera = _liveCamera;

            if (_zoomedCamera != null)
                _zoomedCameraAuthoredSize = _zoomedCamera.Lens.OrthographicSize;
        }

        if (_zoomedCamera == null)
            return;

        _currentZoomRatio = Mathf.SmoothDamp(_currentZoomRatio, _targetZoomRatio, ref _zoomVelocity, _zoomSmoothTime);

        if (Mathf.Abs(_currentZoomRatio - _targetZoomRatio) < 0.001f)
        {
            _currentZoomRatio = _targetZoomRatio;
            _zoomVelocity = 0f;
        }
        _zoomedCamera.Lens.OrthographicSize = _zoomedCameraAuthoredSize * _currentZoomRatio;
    }

    private void RestoreZoomedCameraSize()
    {
        if (_zoomedCamera == null)
            return;

        _zoomedCamera.Lens.OrthographicSize = _zoomedCameraAuthoredSize;
    }

    private void ToggleCavity()
    {
        _cavityFeature.SetActive(!_cavityFeature.isActive);
        this.Log(_cavityFeature.isActive ? "Cavitoon on" : "Cavitoon off");
    }

    public void FocusOn(Transform _focusPoint)
    {
        SetFocus(_focusPoint);
    }

    public void FollowTarget(Transform _target)
    {
        SetFocus(_target);
    }

    private void SetFocus(Transform _target)
    {
        _focusTarget = _target;
        _focusVelocity = Vector3.zero;
        _panOffset = Vector3.zero;
    }

    private void LateUpdate()
    {
        ApplyZoom();

        Transform _liveAnchor = GetLiveAnchor();

        bool _isNewAnchor = _liveAnchor != _drivenAnchor;

        if (_isNewAnchor)
        {
            _drivenAnchor = _liveAnchor;

            if (_liveAnchor != null)
                _anchorHomePosition = _liveAnchor.position;
        }

        if (_liveAnchor == null || _focusTarget == null)
            return;

        Vector3 _focusPosition = _focusTarget == _liveAnchor ? _anchorHomePosition : _focusTarget.position;

        if (_isNewAnchor)
        {
            _focusVelocity = Vector3.zero;
            _panOffset = Vector3.zero;
            _liveAnchor.position = _focusPosition;
            return;
        }

        if (_targetZoomRatio >= 1f)
            _panOffset = Vector3.zero;

        if (_isPanning)
        {
            Vector3 _clampedOffset = ClampPanOffset(_panOffset + ReadPanDelta(_focusPosition.y));
            _liveAnchor.position += _clampedOffset - _panOffset;
            _panOffset = _clampedOffset;
            _focusVelocity = Vector3.zero;
            ((CinemachineVirtualCameraBase)_brain.ActiveVirtualCamera).PreviousStateIsValid = false;
        }
        else
        {
            _panOffset = ClampPanOffset(_panOffset);
        }

        _liveAnchor.position = Vector3.SmoothDamp(_liveAnchor.position, _focusPosition + _panOffset, ref _focusVelocity, _focusSmoothTime, _maxFocusSpeed);
    }

    private Vector3 ReadPanDelta(float _groundHeight)
    {
        Vector2 _pointer = Mouse.current.position.ReadValue();
        Plane _ground = new Plane(Vector3.up, new Vector3(0f, _groundHeight, 0f));

        bool _hasHits = TryGetGroundPoint(_ground, _lastPanPointerPosition, out Vector3 _previousPoint)
            & TryGetGroundPoint(_ground, _pointer, out Vector3 _currentPoint);
        _lastPanPointerPosition = _pointer;

        return _hasHits ? _previousPoint - _currentPoint : Vector3.zero;
    }

    private bool TryGetGroundPoint(Plane _ground, Vector2 _screenPoint, out Vector3 _point)
    {
        Ray _ray = mainCam.ScreenPointToRay(_screenPoint);
        bool _isHit = _ground.Raycast(_ray, out float _distance);
        _point = _isHit ? _ray.GetPoint(_distance) : Vector3.zero;
        return _isHit;
    }

    private Vector3 ClampPanOffset(Vector3 _offset)
    {
        if (_zoomedCamera == null)
            return Vector3.zero;

        Vector3 _forward = mainCam.transform.forward;
        Vector3 _groundRight = Vector3.ProjectOnPlane(mainCam.transform.right, Vector3.up).normalized;
        Vector3 _groundForward = Vector3.ProjectOnPlane(_forward, Vector3.up).normalized;
        float _sinPitch = Mathf.Max(-_forward.y, 0.01f);

        float _heightSlack = _zoomedCameraAuthoredSize * (1f - _currentZoomRatio);
        float _rightReach = _heightSlack * mainCam.aspect;
        float _forwardReach = _heightSlack / _sinPitch;

        float _right = Mathf.Clamp(Vector3.Dot(_offset, _groundRight), -_rightReach, _rightReach);
        float _depth = Mathf.Clamp(Vector3.Dot(_offset, _groundForward), -_forwardReach, _forwardReach);

        return _groundRight * _right + _groundForward * _depth;
    }

    private Transform GetLiveAnchor()
    {
        CinemachineVirtualCameraBase _liveCamera = _brain.ActiveVirtualCamera as CinemachineVirtualCameraBase;

        return _liveCamera == null ? null : _liveCamera.Follow;
    }
}

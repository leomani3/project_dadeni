using MyBox;
using Sirenix.OdinInspector;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Utils;

public class CameraManager : Singleton<CameraManager>
{
    [SerializeField, Required] private Camera mainCam;
    [SerializeField, Required] private CinemachineBrain _brain;

    [Header("Focus Movement")]
    [SerializeField] private float _focusSmoothTime = 0.25f;
    [SerializeField] private float _maxFocusSpeed = 25f;

    [Header("Art Style")]
    [SerializeField, Required] private ScriptableRendererFeature _cavityFeature;
    [SerializeField] private Key _cavityToggleKey = Key.F2;

    private bool _isCavityAuthoredActive;
    private Transform _focusTarget;
    private Transform _drivenAnchor;
    private Vector3 _focusVelocity;

    public Camera MainCam => mainCam;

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
    }

    private void OnDestroy()
    {
        _cavityFeature.SetActive(_isCavityAuthoredActive);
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
    }

    private void LateUpdate()
    {
        Transform _liveAnchor = GetLiveAnchor();

        if (_liveAnchor == null || _focusTarget == null)
        {
            _drivenAnchor = _liveAnchor;
            return;
        }

        if (_liveAnchor != _drivenAnchor)
        {
            _drivenAnchor = _liveAnchor;
            _focusVelocity = Vector3.zero;
            _liveAnchor.position = _focusTarget.position;
            return;
        }

        _liveAnchor.position = Vector3.SmoothDamp(_liveAnchor.position, _focusTarget.position, ref _focusVelocity, _focusSmoothTime, _maxFocusSpeed);
    }

    private Transform GetLiveAnchor()
    {
        CinemachineVirtualCameraBase _liveCamera = _brain.ActiveVirtualCamera as CinemachineVirtualCameraBase;

        return _liveCamera == null ? null : _liveCamera.Follow;
    }
}

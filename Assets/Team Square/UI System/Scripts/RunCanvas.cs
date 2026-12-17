using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

public class RunCanvas : CanvasHandler
{
    [SerializeField, Required] private CustomButton _completeRoomButton;
    [SerializeField, Required] private RectTransform _entityHUDLayer;

    private readonly List<EntityHUD> _entityHUDs = new List<EntityHUD>();

    public override void Init()
    {
        base.Init();

        _completeRoomButton.onClick += HandleCompleteRoomButtonClicked;

        GameFlow.Instance.onStateChanged += HandleGameFlowStateChanged;
        ApplyGameFlowState(GameFlow.Instance.State);
    }

    private void OnDestroy()
    {
        if (GameFlow.Instance != null)
            GameFlow.Instance.onStateChanged -= HandleGameFlowStateChanged;
    }

    private void LateUpdate()
    {
        _entityHUDs.Sort(CompareDrawOrder);

        for (int i = 0; i < _entityHUDs.Count; i++)
        {
            if (_entityHUDs[i].transform.GetSiblingIndex() != i)
                _entityHUDs[i].transform.SetSiblingIndex(i);
        }
    }

    public EntityHUD SpawnEntityHUD(EntityHUD _prefab)
    {
        EntityHUD _hud = Instantiate(_prefab, _entityHUDLayer);
        _entityHUDs.Add(_hud);
        return _hud;
    }

    public void DespawnEntityHUD(EntityHUD _hud)
    {
        _entityHUDs.Remove(_hud);
        Destroy(_hud.gameObject);
    }

    private static int CompareDrawOrder(EntityHUD _a, EntityHUD _b)
    {
        if (_a.IsHovered != _b.IsHovered)
            return _a.IsHovered ? 1 : -1;

        if (_a.IsDetailed != _b.IsDetailed)
            return _a.IsDetailed ? 1 : -1;

        int _byDepth = _b.Depth.CompareTo(_a.Depth);
        return _byDepth != 0 ? _byDepth : _a.GetInstanceID().CompareTo(_b.GetInstanceID());
    }

    private void HandleGameFlowStateChanged(GameFlowState _state)
    {
        ApplyGameFlowState(_state);
    }

    private void ApplyGameFlowState(GameFlowState _state)
    {
        _completeRoomButton.gameObject.SetActive(_state == GameFlowState.Run);

        if (GameFlow.Instance.IsInGameplay)
            Open();
        else
            Close();
    }

    private void HandleCompleteRoomButtonClicked(int _buttonIndex)
    {
        RunManager.Instance.CompleteCurrentRoom();
    }
}

using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

public class RunCanvas : CanvasHandler
{
    [SerializeField, Required] private CustomButton _completeRoomButton;
    [SerializeField, Required] private RectTransform _entityHUDLayer;
    [SerializeField, Tooltip("Vertical gap kept between two unit HUDs that would otherwise overlap.")] private float _entityHUDSpacing = 4f;

    private readonly List<EntityHUD> _entityHUDs = new List<EntityHUD>();
    private readonly List<EntityHUD> _liftOrder = new List<EntityHUD>();
    private readonly List<Rect> _placedHUDBounds = new List<Rect>();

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
        foreach (EntityHUD hud in _entityHUDs)
            hud.FollowTarget();

        LiftOverlappingHUDs();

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
        _hud.BodyDamage.SetParent(_entityHUDLayer, true);
        _hud.BodyDamage.SetAsLastSibling();
        _entityHUDs.Add(_hud);
        return _hud;
    }

    public void DespawnEntityHUD(EntityHUD _hud)
    {
        _entityHUDs.Remove(_hud);
        Destroy(_hud.gameObject);
    }

    private void LiftOverlappingHUDs()
    {
        _liftOrder.Clear();
        _placedHUDBounds.Clear();

        foreach (EntityHUD hud in _entityHUDs)
        {
            if (hud.IsVisible)
                _liftOrder.Add(hud);
            else
                hud.SetTargetLift(0f);
        }

        _liftOrder.Sort(CompareLiftOrder);
        float spacing = _entityHUDSpacing * _entityHUDLayer.lossyScale.y;

        foreach (EntityHUD hud in _liftOrder)
        {
            Rect bounds = hud.GetContentBoundsAroundAnchor();
            bounds.position += hud.AnchorScreenPosition;
            float lift = 0f;
            bool moved = true;

            for (int pass = 0; moved && pass <= _placedHUDBounds.Count; pass++)
            {
                moved = false;

                foreach (Rect placed in _placedHUDBounds)
                {
                    Rect lifted = new Rect(bounds.x, bounds.y + lift, bounds.width, bounds.height);

                    if (lifted.xMin >= placed.xMax || lifted.xMax <= placed.xMin || lifted.yMin >= placed.yMax + spacing || lifted.yMax <= placed.yMin)
                        continue;

                    lift = placed.yMax + spacing - bounds.yMin;
                    moved = true;
                }
            }

            hud.SetTargetLift(lift);
            _placedHUDBounds.Add(new Rect(bounds.x, bounds.y + lift, bounds.width, bounds.height));
        }
    }

    private static int CompareLiftOrder(EntityHUD _a, EntityHUD _b)
    {
        int _byHeight = _a.AnchorScreenPosition.y.CompareTo(_b.AnchorScreenPosition.y);
        return _byHeight != 0 ? _byHeight : _a.GetInstanceID().CompareTo(_b.GetInstanceID());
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

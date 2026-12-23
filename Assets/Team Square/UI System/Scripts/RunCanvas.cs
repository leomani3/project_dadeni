using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

public class RunCanvas : CanvasHandler
{
    [SerializeField, Required] private CustomButton _completeRoomButton;
    [SerializeField, Required] private RectTransform _entityHUDLayer;
    [SerializeField, Tooltip("Vertical gap kept between two unit HUDs that would otherwise overlap.")] private float _entityHUDSpacing = 4f;
    [SerializeField, Tooltip("Gap kept between a unit HUD and the edge of the screen.")] private float _entityHUDScreenMargin = 8f;

    private readonly List<EntityHUD> _entityHUDs = new List<EntityHUD>();
    private readonly List<EntityHUD> _liftOrder = new List<EntityHUD>();
    private readonly List<Rect> _placedHUDBounds = new List<Rect>();
    private readonly List<Rect> _bodyDamageBounds = new List<Rect>();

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
        _bodyDamageBounds.Clear();

        foreach (EntityHUD hud in _entityHUDs)
        {
            if (hud.TryGetBodyDamageBounds(out Rect bodyDamageBounds))
                _bodyDamageBounds.Add(bodyDamageBounds);

            if (hud.IsVisible)
                _liftOrder.Add(hud);
            else
                hud.SetTargetOffset(Vector2.zero);
        }

        _liftOrder.Sort(CompareLiftOrder);
        float spacing = _entityHUDSpacing * _entityHUDLayer.lossyScale.y;

        foreach (EntityHUD hud in _liftOrder)
        {
            Rect bounds = hud.GetContentBoundsAroundAnchor();
            bounds.position += hud.AnchorScreenPosition;
            float shift = GetShiftOffBodyDamage(bounds, spacing);
            bounds.x += shift;
            float lift = 0f;
            bool moved = true;

            for (int pass = 0; moved && pass <= _placedHUDBounds.Count + _bodyDamageBounds.Count; pass++)
            {
                moved = false;

                foreach (Rect placed in _placedHUDBounds)
                    moved |= TryLiftAbove(placed, bounds, spacing, ref lift);

                foreach (Rect bodyDamage in _bodyDamageBounds)
                    moved |= TryLiftAbove(bodyDamage, bounds, spacing, ref lift);
            }

            Vector2 offset = ClampInsideScreen(new Rect(bounds.x, bounds.y + lift, bounds.width, bounds.height), lift);
            hud.SetTargetOffset(offset + Vector2.right * shift);
            _placedHUDBounds.Add(new Rect(bounds.x + offset.x, bounds.y + offset.y, bounds.width, bounds.height));
        }
    }

    private static bool TryLiftAbove(Rect obstacle, Rect bounds, float spacing, ref float lift)
    {
        Rect lifted = new Rect(bounds.x, bounds.y + lift, bounds.width, bounds.height);

        if (lifted.xMin >= obstacle.xMax || lifted.xMax <= obstacle.xMin || lifted.yMin >= obstacle.yMax + spacing || lifted.yMax <= obstacle.yMin)
            return false;

        lift = obstacle.yMax + spacing - bounds.yMin;
        return true;
    }

    private float GetShiftOffBodyDamage(Rect bounds, float spacing)
    {
        foreach (Rect bodyDamage in _bodyDamageBounds)
        {
            if (!bounds.Overlaps(bodyDamage))
                continue;

            float right = bodyDamage.xMax + spacing - bounds.xMin;
            float left = bounds.xMax - bodyDamage.xMin + spacing;
            float up = bodyDamage.yMax + spacing - bounds.yMin;

            if (up <= Mathf.Min(left, right))
                continue;

            return right <= left ? right : -left;
        }

        return 0f;
    }

    private Vector2 ClampInsideScreen(Rect liftedBounds, float lift)
    {
        float margin = _entityHUDScreenMargin * _entityHUDLayer.lossyScale.y;
        float shiftX = 0f;
        float shiftY = 0f;

        if (liftedBounds.xMin < margin)
            shiftX = margin - liftedBounds.xMin;
        else if (liftedBounds.xMax > Screen.width - margin)
            shiftX = Screen.width - margin - liftedBounds.xMax;

        if (liftedBounds.yMax > Screen.height - margin)
            shiftY = Screen.height - margin - liftedBounds.yMax;
        else if (liftedBounds.yMin < margin)
            shiftY = margin - liftedBounds.yMin;

        return new Vector2(shiftX, lift + shiftY);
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

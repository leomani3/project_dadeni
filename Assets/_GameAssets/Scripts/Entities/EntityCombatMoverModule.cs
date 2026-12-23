using System;
using System.Collections;
using System.Collections.Generic;
using Deckbuilder.ActionResources;
using Deckbuilder.Combat;
using Deckbuilder.Effects;
using Deckbuilder.Grid;
using Sirenix.OdinInspector;
using UnityEngine;

public class EntityCombatMoverModule : EntityModule
{
    [SerializeField] private float m_moveSpeed = 5f;
    [SerializeField, Required] private ActionResourceConfig m_movementResource;
    [SerializeField, Min(0.01f)] private float m_displaceSecondsPerCell = 0.09f;
    [SerializeField, Range(0f, 1f)] private float m_collisionBumpDistance = 0.3f;
    [SerializeField, Min(0.01f)] private float m_collisionBumpDuration = 0.16f;

    public CombatManager CombatManager { get; private set; }
    public ArenaGrid Grid => CombatManager != null ? CombatManager.Grid : null;
    public GridCell CurrentCell { get; private set; }
    public GridCell DestinationCell { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsBeingDisplaced { get; private set; }
    public ActionResourceConfig MovementResource => m_movementResource;
    public bool IsRooted => m_effectModule.IsRooted;
    public int RemainingMovementPoints => IsRooted ? 0 : m_resourceModule.GetRemaining(m_movementResource);
    public int CellsTravelledThisTurn { get; private set; }

    public GridCell EffectiveCell => IsMoving && DestinationCell != null ? DestinationCell : CurrentCell;

    private readonly List<GridCell> m_path = new();
    private EntityAnimationModule m_animationModule;
    private EntityActionResourceModule m_resourceModule;
    private EntityHealthModule m_healthModule;
    private EffectModule m_effectModule;
    private Coroutine m_moveRoutine;
    private Coroutine m_displaceRoutine;
    private bool m_cancelMoveRequested;

    public override void OnAllModuleInitialized()
    {
        base.OnAllModuleInitialized();

        Owner.TryGetModule(out m_animationModule);
        Owner.TryGetModule(out m_resourceModule);
        Owner.TryGetModule(out m_healthModule);
        Owner.TryGetModule(out m_effectModule);
    }

    public override void OnTurnStart()
    {
        base.OnTurnStart();

        CellsTravelledThisTurn = 0;
    }

    public override void OnCombatExit()
    {
        base.OnCombatExit();

        ResetCombatState();
    }

    public void SetCombatManager(CombatManager _combatManager)
    {
        CombatManager = _combatManager;
    }

    public void SetCurrentCell(GridCell _cell)
    {
        CurrentCell = _cell;
    }

    public void FaceTowards(Vector3 _position)
    {
        Vector3 _direction = _position - transform.position;
        _direction.y = 0f;

        if (_direction.sqrMagnitude <= 0.0001f)
            return;

        transform.rotation = Quaternion.LookRotation(ToCardinalDirection(_direction));
    }

    private static Vector3 ToCardinalDirection(Vector3 _direction)
    {
        if (Mathf.Abs(_direction.x) >= Mathf.Abs(_direction.z))
            return _direction.x >= 0f ? Vector3.right : Vector3.left;

        return _direction.z >= 0f ? Vector3.forward : Vector3.back;
    }

    public bool MoveTo(GridCell _destination, bool _ignoreOccupants = false, bool _randomizePath = false)
    {
        if (IsMoving || _destination == null || Grid == null || CurrentCell == null)
            return false;

        return MoveAlong(Grid.FindPath(CurrentCell, _destination, _ignoreOccupants, _randomizePath));
    }

    public bool MoveAlong(IReadOnlyList<GridCell> _path)
    {
        if (IsMoving || Grid == null || CurrentCell == null)
            return false;

        if (_path == null || _path.Count < 2 || _path[0] != CurrentCell)
            return false;

        int _movementCost = _path.Count - 1;
        if (_movementCost > RemainingMovementPoints)
            return false;

        m_path.Clear();
        m_path.AddRange(_path);

        m_resourceModule.TrySpend(m_movementResource, _movementCost);
        DestinationCell = m_path[^1];
        m_cancelMoveRequested = false;
        m_moveRoutine = StartCoroutine(FollowPath());
        return true;
    }

    public void Displace(DisplacementResult _result)
    {
        if (_result.Moves)
        {
            Grid.MoveEntity(Owner, Grid.GetCell(_result.End));

            CombatManager.Puddles.Soak(Owner, CurrentCell);
            CombatManager.Traps.TryTrigger(Owner, CurrentCell);
        }

        if (!_result.Moves && !_result.IsBlocked)
            return;

        if (m_displaceRoutine != null)
            StopCoroutine(m_displaceRoutine);

        m_displaceRoutine = StartCoroutine(SlideAfterDisplacement(_result));
    }

    private IEnumerator SlideAfterDisplacement(DisplacementResult _result)
    {
        IsBeingDisplaced = true;

        Vector3 _startPosition = transform.position;
        Vector3 _endPosition = Grid.GetCell(_result.End).transform.position;
        float _duration = m_displaceSecondsPerCell * _result.CellsMoved;
        float _elapsed = 0f;

        while (_elapsed < _duration)
        {
            _elapsed += Time.deltaTime;
            float _t = Mathf.Clamp01(_elapsed / _duration);
            float _easedOut = 1f - (1f - _t) * (1f - _t);
            transform.position = Vector3.Lerp(_startPosition, _endPosition, _easedOut);
            yield return null;
        }

        transform.position = _endPosition;

        if (_result.IsBlocked)
        {
            Vector3 _towardBlocker = (Grid.CoordinateToPosition(_result.End + _result.Step) - Grid.CoordinateToPosition(_result.End)) * m_collisionBumpDistance;
            _elapsed = 0f;

            while (_elapsed < m_collisionBumpDuration)
            {
                _elapsed += Time.deltaTime;
                float _t = Mathf.Clamp01(_elapsed / m_collisionBumpDuration);
                transform.position = _endPosition + _towardBlocker * Mathf.Sin(_t * Mathf.PI);
                yield return null;
            }

            transform.position = _endPosition;
        }

        IsBeingDisplaced = false;
        m_displaceRoutine = null;
    }

    public void CancelMove()
    {
        if (IsMoving)
            m_cancelMoveRequested = true;
    }

    public override void Cleanup()
    {
        base.Cleanup();

        if (CurrentCell != null && CurrentCell.Occupant == Owner)
            CurrentCell.ClearOccupant();

        ResetCombatState();
    }

    private void ResetCombatState()
    {
        if (m_moveRoutine != null)
        {
            StopCoroutine(m_moveRoutine);
            m_moveRoutine = null;
        }

        if (m_displaceRoutine != null)
        {
            StopCoroutine(m_displaceRoutine);
            m_displaceRoutine = null;
        }

        IsBeingDisplaced = false;
        CellsTravelledThisTurn = 0;
        CombatManager = null;
        CurrentCell = null;
        DestinationCell = null;
        IsMoving = false;
        m_cancelMoveRequested = false;
    }

    private IEnumerator FollowPath()
    {
        IsMoving = true;
        m_animationModule.SetGroundSpeed(m_moveSpeed);

        for (int _i = 1; _i < m_path.Count; _i++)
        {
            GridCell _targetCell = m_path[_i];
            yield return MoveToCell(_targetCell);
            Grid.MoveEntity(Owner, _targetCell);
            CellsTravelledThisTurn++;
            CombatManager.Puddles.Soak(Owner, _targetCell);

            if (CombatManager.Traps.TryTrigger(Owner, _targetCell))
            {
                DestinationCell = null;
                yield return WaitForTrap();
                DestinationCell = m_path[^1];
            }

            if (m_healthModule.IsDead)
                break;

            bool _isPathBroken = CurrentCell != _targetCell || (_i + 1 < m_path.Count && (!m_path[_i + 1].IsWalkable || IsRooted));

            if (m_cancelMoveRequested || _isPathBroken)
            {
                m_resourceModule.Gain(m_movementResource, m_path.Count - 1 - _i);
                break;
            }
        }

        m_animationModule.SetGroundSpeed(0f);

        IsMoving = false;
        DestinationCell = null;
        m_cancelMoveRequested = false;
        m_moveRoutine = null;
    }

    private IEnumerator WaitForTrap()
    {
        m_animationModule.SetGroundSpeed(0f);

        while (CombatManager.TriggeredEffects.IsResolving || IsBeingDisplaced)
            yield return null;

        if (!m_healthModule.IsDead)
            m_animationModule.SetGroundSpeed(m_moveSpeed);
    }

    private IEnumerator MoveToCell(GridCell _targetCell)
    {
        Vector3 _startPosition = transform.position;
        Vector3 _endPosition = _targetCell.transform.position;

        Vector3 _direction = _endPosition - _startPosition;
        _direction.y = 0f;
        Quaternion _targetRotation = _direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(_direction) : transform.rotation;

        float _distance = Vector3.Distance(_startPosition, _endPosition);
        float _duration = _distance / Mathf.Max(m_moveSpeed, 0.01f);
        float _elapsed = 0f;

        while (_elapsed < _duration)
        {
            _elapsed += Time.deltaTime;
            float _t = Mathf.Clamp01(_elapsed / _duration);

            transform.position = Vector3.Lerp(_startPosition, _endPosition, _t);
            transform.rotation = Quaternion.Slerp(transform.rotation, _targetRotation, Time.deltaTime * 20);

            yield return null;
        }

        transform.position = _endPosition;
    }
}

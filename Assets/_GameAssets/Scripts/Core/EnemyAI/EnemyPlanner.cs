using System.Collections.Generic;
using Deckbuilder.Grid;
using UnityEngine;

namespace Deckbuilder.EnemyAI
{
    public struct AbilityGeometry
    {
        public GridShape TargetShape;
        public int TargetSize;
        public int TargetMinSize;
        public bool RequiresLineOfSight;
        public GridShape EffectShape;
        public int EffectSize;
        public int EffectMinSize;

        public int TargetReach => Mathf.Max(TargetSize - 1, 0);

        public bool IsInTargetZone(Vector2Int _origin, Vector2Int _cell)
        {
            foreach (Vector2Int _coordinate in GridShapeUtility.GetCoordinates(_origin, TargetShape, TargetSize, TargetMinSize))
            {
                if (_coordinate == _cell)
                    return true;
            }

            return false;
        }

        public IEnumerable<Vector2Int> GetTargetCells(Vector2Int _origin)
        {
            return GridShapeUtility.GetCoordinates(_origin, TargetShape, TargetSize, TargetMinSize);
        }

        public IEnumerable<Vector2Int> GetEffectCells(Vector2Int _center)
        {
            return GridShapeUtility.GetCoordinates(_center, EffectShape, EffectSize, EffectMinSize);
        }
    }

    public class EnemyPlanRequest
    {
        public int ActorId;
        public int MovementPoints;
        public AbilityGeometry Geometry;
        public EnemyTargetMode TargetMode;
        public int TargetUnitId;
        public Vector2Int LockedCell;
        public EnemyMovementRule Movement;
        public bool RetreatsAfterActing;
        public ICollection<Vector2Int> AvoidedCells;

        public bool IsAvoided(Vector2Int _cell)
        {
            return AvoidedCells != null && AvoidedCells.Contains(_cell);
        }
    }

    public class EnemyPlan
    {
        public readonly List<Vector2Int> Path = new();
        public readonly List<Vector2Int> RetreatPath = new();
        public readonly List<Vector2Int> EffectCells = new();
        public readonly List<int> HitUnitIds = new();

        public bool CanAct { get; set; }
        public Vector2Int TargetCell { get; set; }
        public Vector2Int ActionCell => Path[^1];
        public Vector2Int EndCell => RetreatPath.Count > 0 ? RetreatPath[^1] : ActionCell;

        public void Clear()
        {
            Path.Clear();
            RetreatPath.Clear();
            EffectCells.Clear();
            HitUnitIds.Clear();
            CanAct = false;
            TargetCell = default;
        }
    }

    public static class EnemyPlanner
    {
        private const int Unreachable = int.MaxValue / 2;

        private readonly struct Reach
        {
            public readonly Dictionary<Vector2Int, int> Steps;
            public readonly Dictionary<Vector2Int, Vector2Int> Parents;
            public readonly List<Vector2Int> Order;

            public Reach(Dictionary<Vector2Int, int> _steps, Dictionary<Vector2Int, Vector2Int> _parents, List<Vector2Int> _order)
            {
                Steps = _steps;
                Parents = _parents;
                Order = _order;
            }
        }

        public static void Plan(TacticalBoard _board, EnemyPlanRequest _request, EnemyPlan _plan)
        {
            _plan.Clear();

            BoardUnit _actor = _board.GetUnit(_request.ActorId);
            Vector2Int _start = _actor.Coordinate;
            Reach _reach = ComputeReach(_board, _start, _request.MovementPoints);
            bool _hasReference = TryGetReference(_board, _request, out Vector2Int _reference);

            if (_request.TargetMode == EnemyTargetMode.Self && _request.Movement == EnemyMovementRule.Approach && TryGetNearestOpponent(_board, _actor, out Vector2Int _opponent))
            {
                Vector2Int _closestCell = ChooseAdvanceCell(_board, _request, _reach, _opponent);
                _plan.CanAct = true;
                _plan.TargetCell = _closestCell;
                BuildPath(_reach, _start, _closestCell, _plan.Path);
                CollectHits(_board, _request, _closestCell, _plan);
                return;
            }

            Vector2Int? _bestCell = null;
            Vector2Int _bestTarget = default;

            foreach (Vector2Int _cell in _reach.Order)
            {
                if (_request.Movement == EnemyMovementRule.Stay && _cell != _start)
                    continue;

                if (!TryGetTargetFrom(_board, _request, _start, _cell, out Vector2Int _target))
                    continue;

                if (_bestCell.HasValue && !IsBetterActionCell(_board, _request, _actor, _reach, _hasReference, _reference, _cell, _bestCell.Value))
                    continue;

                _bestCell = _cell;
                _bestTarget = _target;
            }

            if (_bestCell.HasValue)
            {
                _plan.CanAct = true;
                _plan.TargetCell = _bestTarget;
                BuildPath(_reach, _start, _bestCell.Value, _plan.Path);
                CollectHits(_board, _request, _bestCell.Value, _plan);

                if (_request.RetreatsAfterActing)
                    PlanRetreat(_board, _request, _actor, _bestCell.Value, _request.MovementPoints - _reach.Steps[_bestCell.Value], _plan.RetreatPath);

                return;
            }

            Vector2Int _fallbackCell = _start;

            if (_hasReference && _request.Movement != EnemyMovementRule.Stay)
                _fallbackCell = ChooseAdvanceCell(_board, _request, _reach, _reference);

            BuildPath(_reach, _start, _fallbackCell, _plan.Path);
            _plan.TargetCell = _fallbackCell;
        }

        public static void CollectThreatenedCells(TacticalBoard _board, int _actorId, int _movementPoints, EnemyMovementRule _movement, AbilityGeometry _geometry, ISet<Vector2Int> _cells, ISet<Vector2Int> _outOfSightCells)
        {
            BoardUnit _actor = _board.GetUnit(_actorId);
            Vector2Int _start = _actor.Coordinate;
            Reach _reach = ComputeReach(_board, _start, _movement == EnemyMovementRule.Stay ? 0 : _movementPoints);

            foreach (Vector2Int _cell in _reach.Order)
            {
                foreach (Vector2Int _target in _geometry.GetTargetCells(_cell))
                {
                    if (!_board.Contains(_target) || _board.IsObstacle(_target))
                        continue;

                    if (_geometry.RequiresLineOfSight && !GridLineOfSight.HasLineOfSight(_board, _cell, _target, out Vector2Int _blocking, _start))
                    {
                        _outOfSightCells.Add(_target);
                        continue;
                    }

                    foreach (Vector2Int _effectCell in _geometry.GetEffectCells(_target))
                    {
                        if (_board.Contains(_effectCell) && !_board.IsObstacle(_effectCell))
                            _cells.Add(_effectCell);
                    }
                }
            }

            _outOfSightCells.ExceptWith(_cells);
            RemoveCellsHoldingAllies(_board, _actor, _cells);
            RemoveCellsHoldingAllies(_board, _actor, _outOfSightCells);
        }

        private static void RemoveCellsHoldingAllies(TacticalBoard _board, BoardUnit _actor, ISet<Vector2Int> _cells)
        {
            foreach (BoardUnit _unit in _board.Units)
            {
                if (_unit.Team == _actor.Team)
                    _cells.Remove(_unit.Coordinate);
            }
        }

        public static void CollectReachableCells(TacticalBoard _board, int _actorId, int _movementPoints, EnemyMovementRule _movement, ISet<Vector2Int> _cells)
        {
            if (_movement == EnemyMovementRule.Stay)
                return;

            Vector2Int _start = _board.GetUnit(_actorId).Coordinate;

            foreach (Vector2Int _cell in ComputeReach(_board, _start, _movementPoints).Order)
            {
                if (_cell != _start)
                    _cells.Add(_cell);
            }
        }

        public static int ChoosePatternIndex(IReadOnlyList<bool> _isSelfAbility, int _nextIndex, bool _fellBackLastTurn)
        {
            int _count = _isSelfAbility.Count;

            if (_fellBackLastTurn)
            {
                for (int _offset = 0; _offset < _count; _offset++)
                {
                    int _index = (_nextIndex + _offset) % _count;

                    if (!_isSelfAbility[_index])
                        return _index;
                }
            }

            return _nextIndex % _count;
        }

        public static void ApplyToBoard(TacticalBoard _board, int _actorId, EnemyPlan _plan)
        {
            if (!_board.TryGetUnitAt(_plan.EndCell, out BoardUnit _occupant))
                _board.MoveUnit(_actorId, _plan.EndCell);
        }

        public static bool TryChooseLockedCell(TacticalBoard _board, int _actorId, AbilityGeometry _geometry, int _targetUnitId, out Vector2Int _lockedCell, ICollection<Vector2Int> _claimedCells = null)
        {
            _lockedCell = default;

            if (!_board.HasUnit(_targetUnitId))
                return false;

            BoardUnit _actor = _board.GetUnit(_actorId);
            Vector2Int _target = _board.GetUnit(_targetUnitId).Coordinate;
            bool _found = false;
            Vector2Int _bestCell = default;
            int _bestClaimed = 0;
            int _bestMisses = 0;
            int _bestAlliesHit = 0;
            int _bestDistance = 0;
            int _bestSafety = 0;

            foreach (Vector2Int _candidate in _geometry.GetTargetCells(_actor.Coordinate))
            {
                if (!_board.Contains(_candidate) || _board.IsObstacle(_candidate))
                    continue;

                if (_geometry.RequiresLineOfSight && !GridLineOfSight.HasLineOfSight(_board, _actor.Coordinate, _candidate, out Vector2Int _blocking))
                    continue;

                int _claimed = 0;
                int _misses = 1;
                int _alliesHit = 0;

                foreach (Vector2Int _cell in _geometry.GetEffectCells(_candidate))
                {
                    if (_claimedCells != null && _claimedCells.Contains(_cell))
                        _claimed++;

                    if (_cell == _target)
                        _misses = 0;

                    if (_board.TryGetUnitAt(_cell, out BoardUnit _unit) && _unit.Team == _actor.Team)
                        _alliesHit++;
                }

                int _distance = GridShapeUtility.ManhattanDistance(_candidate, _target);
                int _safety = _claimedCells != null ? GetDistanceToNearestAlly(_board, _actor, _candidate) : 0;

                if (_found && !IsBetterLockedCell())
                    continue;

                _found = true;
                _lockedCell = _candidate;
                _bestClaimed = _claimed;
                _bestMisses = _misses;
                _bestAlliesHit = _alliesHit;
                _bestDistance = _distance;
                _bestSafety = _safety;
                _bestCell = _candidate;

                bool IsBetterLockedCell()
                {
                    if (_claimed != _bestClaimed)
                        return _claimed < _bestClaimed;

                    if (_misses != _bestMisses)
                        return _misses < _bestMisses;

                    if (_alliesHit != _bestAlliesHit)
                        return _alliesHit < _bestAlliesHit;

                    if (_distance != _bestDistance)
                        return _distance < _bestDistance;

                    if (_safety != _bestSafety)
                        return _safety > _bestSafety;

                    return CompareCells(_candidate, _bestCell) < 0;
                }
            }

            return _found;
        }

        public static bool TryChooseExitCell(TacticalBoard _board, int _targetUnitId, int _maxDistance, ICollection<Vector2Int> _closedCells, out Vector2Int _exitCell)
        {
            _exitCell = default;

            if (!_board.HasUnit(_targetUnitId))
                return false;

            BoardUnit _target = _board.GetUnit(_targetUnitId);
            Dictionary<Vector2Int, int> _stepsToEdge = ComputeStepsToEdge(_board);
            Dictionary<Vector2Int, int> _travel = ComputeTravelDistances(_board, _target.Coordinate);
            bool _found = false;
            (int Travel, int ToEdge, int Safety) _best = default;

            foreach (KeyValuePair<Vector2Int, int> _reached in _travel)
            {
                Vector2Int _cell = _reached.Key;

                if (_reached.Value == 0 || _reached.Value > _maxDistance || _closedCells.Contains(_cell) || _board.TryGetUnitAt(_cell, out BoardUnit _occupant))
                    continue;

                (int Travel, int ToEdge, int Safety) _candidate = (_reached.Value, _stepsToEdge[_cell], -GetDistanceToNearestOpponent(_board, _target, _cell));
                int _comparison = _candidate.CompareTo(_best);

                if (_found && (_comparison > 0 || (_comparison == 0 && CompareCells(_cell, _exitCell) >= 0)))
                    continue;

                _found = true;
                _best = _candidate;
                _exitCell = _cell;
            }

            return _found;
        }

        public static Vector2Int FindCenter(TacticalBoard _board)
        {
            Vector2 _sum = Vector2.zero;
            int _count = 0;

            foreach (Vector2Int _cell in _board.Cells)
            {
                _sum += _cell;
                _count++;
            }

            Vector2 _middle = _sum / _count;
            Vector2Int? _center = null;
            float _bestDistance = 0f;

            foreach (Vector2Int _cell in _board.Cells)
            {
                float _distance = (_cell - _middle).sqrMagnitude;

                if (_center.HasValue && (_distance > _bestDistance || (_distance == _bestDistance && CompareCells(_cell, _center.Value) >= 0)))
                    continue;

                _center = _cell;
                _bestDistance = _distance;
            }

            return _center.Value;
        }

        public static int GetRingRadius(int _startRadius, int _smallestRadius, int _previousUses)
        {
            return Mathf.Max(_smallestRadius, _startRadius - _previousUses);
        }

        private static Dictionary<Vector2Int, int> ComputeStepsToEdge(TacticalBoard _board)
        {
            Dictionary<Vector2Int, int> _steps = new Dictionary<Vector2Int, int>();
            Queue<Vector2Int> _frontier = new Queue<Vector2Int>();

            foreach (Vector2Int _cell in _board.Cells)
            {
                foreach (GridDirection _direction in GridDirectionUtility.Orthogonal)
                {
                    if (_board.Contains(_cell + GridDirectionUtility.GetOffset(_direction)))
                        continue;

                    _steps[_cell] = 0;
                    _frontier.Enqueue(_cell);
                    break;
                }
            }

            while (_frontier.Count > 0)
            {
                Vector2Int _current = _frontier.Dequeue();

                foreach (GridDirection _direction in GridDirectionUtility.Orthogonal)
                {
                    Vector2Int _neighbor = _current + GridDirectionUtility.GetOffset(_direction);

                    if (!_board.Contains(_neighbor) || _steps.ContainsKey(_neighbor))
                        continue;

                    _steps[_neighbor] = _steps[_current] + 1;
                    _frontier.Enqueue(_neighbor);
                }
            }

            return _steps;
        }

        private static int GetDistanceToNearestAlly(TacticalBoard _board, BoardUnit _actor, Vector2Int _cell)
        {
            int _nearest = Unreachable;

            foreach (BoardUnit _unit in _board.Units)
            {
                if (_unit.Team == _actor.Team)
                    _nearest = Mathf.Min(_nearest, GridShapeUtility.ManhattanDistance(_cell, _unit.Coordinate));
            }

            return _nearest;
        }

        private static bool TryGetReference(TacticalBoard _board, EnemyPlanRequest _request, out Vector2Int _reference)
        {
            if (_request.TargetMode == EnemyTargetMode.LockedCell)
            {
                _reference = _request.LockedCell;
                return true;
            }

            if ((_request.TargetMode == EnemyTargetMode.Unit || _request.TargetMode == EnemyTargetMode.ApproachUnitOnly) && _request.TargetUnitId != _request.ActorId && _board.HasUnit(_request.TargetUnitId))
            {
                _reference = _board.GetUnit(_request.TargetUnitId).Coordinate;
                return true;
            }

            _reference = default;
            return false;
        }

        private static bool TryGetTargetFrom(TacticalBoard _board, EnemyPlanRequest _request, Vector2Int _start, Vector2Int _cell, out Vector2Int _target)
        {
            switch (_request.TargetMode)
            {
                case EnemyTargetMode.Self:
                    _target = _cell;
                    return true;

                case EnemyTargetMode.LockedCell:
                    _target = _request.LockedCell;
                    break;

                case EnemyTargetMode.ApproachUnitOnly:
                    _target = default;
                    return false;

                default:
                    if (_request.TargetUnitId == _request.ActorId)
                    {
                        _target = _cell;
                        return _request.Geometry.IsInTargetZone(_cell, _cell);
                    }

                    if (!_board.HasUnit(_request.TargetUnitId))
                    {
                        _target = default;
                        return false;
                    }

                    _target = _board.GetUnit(_request.TargetUnitId).Coordinate;
                    break;
            }

            if (!_board.Contains(_target) || !_request.Geometry.IsInTargetZone(_cell, _target))
                return false;

            return !_request.Geometry.RequiresLineOfSight
                || GridLineOfSight.HasLineOfSight(_board, _cell, _target, out Vector2Int _blocking, _start);
        }

        private static bool IsBetterActionCell(TacticalBoard _board, EnemyPlanRequest _request, BoardUnit _actor, Reach _reach, bool _hasReference, Vector2Int _reference, Vector2Int _cell, Vector2Int _best)
        {
            int _steps = _reach.Steps[_cell];
            int _bestSteps = _reach.Steps[_best];
            bool _isAvoided = _request.IsAvoided(_cell);

            if (_isAvoided != _request.IsAvoided(_best))
                return !_isAvoided;

            switch (_request.Movement)
            {
                case EnemyMovementRule.KeepDistance:
                {
                    int _distance = _hasReference ? GridShapeUtility.ManhattanDistance(_cell, _reference) : 0;
                    int _bestDistance = _hasReference ? GridShapeUtility.ManhattanDistance(_best, _reference) : 0;

                    if (_distance != _bestDistance)
                        return _distance > _bestDistance;

                    break;
                }

                case EnemyMovementRule.AvoidOpponents:
                {
                    int _safety = GetDistanceToNearestOpponent(_board, _actor, _cell);
                    int _bestSafety = GetDistanceToNearestOpponent(_board, _actor, _best);

                    if (_safety != _bestSafety)
                        return _safety > _bestSafety;

                    break;
                }
            }

            if (_steps != _bestSteps)
                return _steps < _bestSteps;

            if (_request.Movement == EnemyMovementRule.Approach && _hasReference)
            {
                int _distance = GridShapeUtility.ManhattanDistance(_cell, _reference);
                int _bestDistance = GridShapeUtility.ManhattanDistance(_best, _reference);

                if (_distance != _bestDistance)
                    return _distance < _bestDistance;
            }

            return CompareCells(_cell, _best) < 0;
        }

        private static Vector2Int ChooseAdvanceCell(TacticalBoard _board, EnemyPlanRequest _request, Reach _reach, Vector2Int _reference)
        {
            Dictionary<Vector2Int, int> _travel = ComputeTravelDistances(_board, _reference);
            int _reachRadius = _request.Movement == EnemyMovementRule.Approach ? 0 : _request.Geometry.TargetReach;
            Vector2Int _best = default;
            int _bestGap = 0;
            int _bestSteps = 0;
            int _bestDistance = 0;
            bool _bestIsAvoided = false;
            bool _found = false;

            foreach (Vector2Int _cell in _reach.Order)
            {
                bool _isAvoided = _request.IsAvoided(_cell);
                int _travelDistance = _travel.TryGetValue(_cell, out int _value) ? _value : Unreachable;
                int _gap = Mathf.Max(0, _travelDistance - _reachRadius);
                int _steps = _reach.Steps[_cell];
                int _distance = GridShapeUtility.ManhattanDistance(_cell, _reference);

                bool _isBetter = !_found || (_isAvoided != _bestIsAvoided ? !_isAvoided : _gap < _bestGap);

                if (_found && _isAvoided == _bestIsAvoided && _gap == _bestGap)
                {
                    if (_request.Movement == EnemyMovementRule.KeepDistance && _distance != _bestDistance)
                        _isBetter = _distance > _bestDistance;
                    else if (_steps != _bestSteps)
                        _isBetter = _steps < _bestSteps;
                    else
                        _isBetter = CompareCells(_cell, _best) < 0;
                }

                if (!_isBetter)
                    continue;

                _found = true;
                _best = _cell;
                _bestGap = _gap;
                _bestSteps = _steps;
                _bestDistance = _distance;
                _bestIsAvoided = _isAvoided;
            }

            return _best;
        }

        private static void PlanRetreat(TacticalBoard _board, EnemyPlanRequest _request, BoardUnit _actor, Vector2Int _from, int _movementPoints, List<Vector2Int> _retreatPath)
        {
            if (_movementPoints <= 0)
                return;

            Vector2Int _origin = _actor.Coordinate;
            _board.MoveUnit(_actor.Id, _from);

            Reach _reach = ComputeReach(_board, _from, _movementPoints);
            Vector2Int _best = _from;
            int _bestSafety = GetDistanceToNearestOpponent(_board, _actor, _from);

            foreach (Vector2Int _cell in _reach.Order)
            {
                int _safety = GetDistanceToNearestOpponent(_board, _actor, _cell);
                bool _isAvoided = _request.IsAvoided(_cell);

                if (_isAvoided != _request.IsAvoided(_best))
                {
                    if (!_isAvoided)
                    {
                        _best = _cell;
                        _bestSafety = _safety;
                    }

                    continue;
                }

                bool _isBetter = _safety > _bestSafety
                    || (_safety == _bestSafety && _reach.Steps[_cell] < _reach.Steps[_best])
                    || (_safety == _bestSafety && _reach.Steps[_cell] == _reach.Steps[_best] && CompareCells(_cell, _best) < 0);

                if (!_isBetter)
                    continue;

                _best = _cell;
                _bestSafety = _safety;
            }

            _board.MoveUnit(_actor.Id, _origin);

            if (_best != _from)
                BuildPath(_reach, _from, _best, _retreatPath);
        }

        private static void CollectHits(TacticalBoard _board, EnemyPlanRequest _request, Vector2Int _actionCell, EnemyPlan _plan)
        {
            foreach (Vector2Int _cell in _request.Geometry.GetEffectCells(_plan.TargetCell))
            {
                if (!_board.Contains(_cell))
                    continue;

                _plan.EffectCells.Add(_cell);

                if (_cell == _actionCell)
                {
                    _plan.HitUnitIds.Add(_request.ActorId);
                    continue;
                }

                if (_board.TryGetUnitAt(_cell, out BoardUnit _unit) && _unit.Id != _request.ActorId)
                    _plan.HitUnitIds.Add(_unit.Id);
            }
        }

        private static bool TryGetNearestOpponent(TacticalBoard _board, BoardUnit _actor, out Vector2Int _nearest)
        {
            _nearest = default;
            int _nearestDistance = Unreachable;

            foreach (BoardUnit _unit in _board.Units)
            {
                if (_unit.Team == _actor.Team)
                    continue;

                int _distance = GridShapeUtility.ManhattanDistance(_actor.Coordinate, _unit.Coordinate);

                if (_distance > _nearestDistance || (_distance == _nearestDistance && CompareCells(_unit.Coordinate, _nearest) >= 0))
                    continue;

                _nearest = _unit.Coordinate;
                _nearestDistance = _distance;
            }

            return _nearestDistance != Unreachable;
        }

        private static int GetDistanceToNearestOpponent(TacticalBoard _board, BoardUnit _actor, Vector2Int _cell)
        {
            int _nearest = Unreachable;

            foreach (BoardUnit _unit in _board.Units)
            {
                if (_unit.Team != _actor.Team)
                    _nearest = Mathf.Min(_nearest, GridShapeUtility.ManhattanDistance(_cell, _unit.Coordinate));
            }

            return _nearest;
        }

        private static Reach ComputeReach(TacticalBoard _board, Vector2Int _start, int _movementPoints)
        {
            Dictionary<Vector2Int, int> _steps = new Dictionary<Vector2Int, int> { [_start] = 0 };
            Dictionary<Vector2Int, Vector2Int> _parents = new Dictionary<Vector2Int, Vector2Int>();
            List<Vector2Int> _order = new List<Vector2Int> { _start };
            Queue<Vector2Int> _frontier = new Queue<Vector2Int>();
            _frontier.Enqueue(_start);

            while (_frontier.Count > 0)
            {
                Vector2Int _current = _frontier.Dequeue();
                int _currentSteps = _steps[_current];

                if (_currentSteps >= _movementPoints)
                    continue;

                foreach (GridDirection _direction in GridDirectionUtility.Orthogonal)
                {
                    Vector2Int _neighbor = _current + GridDirectionUtility.GetOffset(_direction);

                    if (_steps.ContainsKey(_neighbor) || !GridPathfinder.IsWalkable(_board, _neighbor, false))
                        continue;

                    _steps[_neighbor] = _currentSteps + 1;
                    _parents[_neighbor] = _current;
                    _order.Add(_neighbor);
                    _frontier.Enqueue(_neighbor);
                }
            }

            return new Reach(_steps, _parents, _order);
        }

        private static Dictionary<Vector2Int, int> ComputeTravelDistances(TacticalBoard _board, Vector2Int _origin)
        {
            Dictionary<Vector2Int, int> _distances = new Dictionary<Vector2Int, int> { [_origin] = 0 };
            Queue<Vector2Int> _frontier = new Queue<Vector2Int>();
            _frontier.Enqueue(_origin);

            while (_frontier.Count > 0)
            {
                Vector2Int _current = _frontier.Dequeue();

                foreach (GridDirection _direction in GridDirectionUtility.Orthogonal)
                {
                    Vector2Int _neighbor = _current + GridDirectionUtility.GetOffset(_direction);

                    if (_distances.ContainsKey(_neighbor) || !GridPathfinder.IsWalkable(_board, _neighbor, true))
                        continue;

                    _distances[_neighbor] = _distances[_current] + 1;
                    _frontier.Enqueue(_neighbor);
                }
            }

            return _distances;
        }

        private static void BuildPath(Reach _reach, Vector2Int _start, Vector2Int _end, List<Vector2Int> _path)
        {
            _path.Clear();
            Vector2Int _current = _end;
            _path.Add(_current);

            while (_current != _start)
            {
                _current = _reach.Parents[_current];
                _path.Add(_current);
            }

            _path.Reverse();
        }

        private static int CompareCells(Vector2Int _first, Vector2Int _second)
        {
            return _first.x != _second.x ? _first.x.CompareTo(_second.x) : _first.y.CompareTo(_second.y);
        }
    }
}

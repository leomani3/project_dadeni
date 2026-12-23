using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deckbuilder.Grid
{
    public enum DisplacementKind
    {
        Push = 0,
        Pull = 1
    }

    public readonly struct DisplacementResult
    {
        public readonly Vector2Int Start;
        public readonly Vector2Int End;
        public readonly Vector2Int Step;
        public readonly int CellsMoved;
        public readonly int CellsBlocked;

        public bool Moves => CellsMoved > 0;
        public bool IsBlocked => CellsBlocked > 0;

        public DisplacementResult(Vector2Int _start, Vector2Int _end, Vector2Int _step, int _cellsMoved, int _cellsBlocked)
        {
            Start = _start;
            End = _end;
            Step = _step;
            CellsMoved = _cellsMoved;
            CellsBlocked = _cellsBlocked;
        }

        public Vector2Int GetCellAlongPath(int _index)
        {
            return Start + Step * _index;
        }
    }

    public static class GridDisplacement
    {
        public static Vector2Int GetOrigin(Vector2Int _caster, Vector2Int _targetCell, Vector2Int _unit)
        {
            return _unit == _targetCell ? _caster : _targetCell;
        }

        public static Vector2Int GetDominantDirection(Vector2Int _from, Vector2Int _to)
        {
            Vector2Int _delta = _to - _from;
            int _absoluteX = Mathf.Abs(_delta.x);
            int _absoluteY = Mathf.Abs(_delta.y);

            if (_absoluteX == 0 && _absoluteY == 0)
                return Vector2Int.zero;

            if (_absoluteX == _absoluteY)
                return new Vector2Int(System.Math.Sign(_delta.x), System.Math.Sign(_delta.y));

            return _absoluteX > _absoluteY
                ? new Vector2Int(System.Math.Sign(_delta.x), 0)
                : new Vector2Int(0, System.Math.Sign(_delta.y));
        }

        public static int GetResolutionOrderKey(DisplacementKind _kind, Vector2Int _origin, Vector2Int _unit)
        {
            int _distance = ChebyshevDistance(_origin, _unit);
            return _kind == DisplacementKind.Push ? -_distance : _distance;
        }

        public static DisplacementResult Resolve(IGridTopology _grid, DisplacementKind _kind, Vector2Int _origin, Vector2Int _unit, int _distance, bool _untilBlocked, Func<Vector2Int, bool> _stopsUnitAt = null)
        {
            Vector2Int _awayFromOrigin = GetDominantDirection(_origin, _unit);
            Vector2Int _step = _kind == DisplacementKind.Push ? _awayFromOrigin : -_awayFromOrigin;

            if (_step == Vector2Int.zero || (!_untilBlocked && _distance <= 0))
                return new DisplacementResult(_unit, _unit, _step, 0, 0);

            int _limit = _untilBlocked ? int.MaxValue : _distance;
            bool _isCappedByOrigin = false;

            if (_kind == DisplacementKind.Pull)
            {
                int _cellsToOrigin = ChebyshevDistance(_origin, _unit);

                if (_cellsToOrigin <= _limit)
                {
                    _limit = _cellsToOrigin;
                    _isCappedByOrigin = true;
                }
            }

            Vector2Int _current = _unit;
            int _moved = 0;
            bool _isStopped = false;

            while (!_isStopped && _moved < _limit && CanStep(_grid, _current, _step))
            {
                _current += _step;
                _moved++;
                _isStopped = _stopsUnitAt != null && _stopsUnitAt(_current);
            }

            bool _countsBlockedCells = _kind == DisplacementKind.Push && !_untilBlocked && !_isCappedByOrigin && !_isStopped;
            int _blocked = _countsBlockedCells ? _distance - _moved : 0;
            return new DisplacementResult(_unit, _current, _step, _moved, _blocked);
        }

        public static bool CanStep(IGridTopology _grid, Vector2Int _from, Vector2Int _step)
        {
            Vector2Int _next = _from + _step;

            if (!GridPathfinder.IsWalkable(_grid, _next, false))
                return false;

            bool _isDiagonal = _step.x != 0 && _step.y != 0;

            if (!_isDiagonal)
                return true;

            bool _isSideXOpen = IsOpenGround(_grid, new Vector2Int(_from.x + _step.x, _from.y));
            bool _isSideYOpen = IsOpenGround(_grid, new Vector2Int(_from.x, _from.y + _step.y));
            return _isSideXOpen || _isSideYOpen;
        }

        private static bool IsOpenGround(IGridTopology _grid, Vector2Int _coordinate)
        {
            return _grid.Contains(_coordinate) && (_grid.GetFlags(_coordinate) & CellFlags.Obstacle) == 0;
        }

        private static int ChebyshevDistance(Vector2Int _a, Vector2Int _b)
        {
            return Mathf.Max(Mathf.Abs(_a.x - _b.x), Mathf.Abs(_a.y - _b.y));
        }
    }

    public class GridOccupancyOverlay : IGridTopology
    {
        private readonly IGridTopology m_base;
        private readonly Dictionary<Vector2Int, bool> m_occupancy = new Dictionary<Vector2Int, bool>();

        public GridOccupancyOverlay(IGridTopology _base)
        {
            m_base = _base;
        }

        public bool Contains(Vector2Int _coordinate)
        {
            return m_base.Contains(_coordinate);
        }

        public CellFlags GetFlags(Vector2Int _coordinate)
        {
            CellFlags _flags = m_base.GetFlags(_coordinate);

            if (!m_occupancy.TryGetValue(_coordinate, out bool _isOccupied))
                return _flags;

            return _isOccupied ? _flags | CellFlags.Occupied : _flags & ~CellFlags.Occupied;
        }

        public void Move(Vector2Int _from, Vector2Int _to)
        {
            if (_from == _to)
                return;

            m_occupancy[_from] = false;
            m_occupancy[_to] = true;
        }
    }
}

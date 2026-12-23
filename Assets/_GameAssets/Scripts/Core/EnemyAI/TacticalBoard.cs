using System.Collections.Generic;
using Deckbuilder.Grid;
using UnityEngine;

namespace Deckbuilder.EnemyAI
{
    public readonly struct BoardUnit
    {
        public readonly int Id;
        public readonly int Team;
        public readonly Vector2Int Coordinate;

        public BoardUnit(int _id, int _team, Vector2Int _coordinate)
        {
            Id = _id;
            Team = _team;
            Coordinate = _coordinate;
        }

        public BoardUnit MovedTo(Vector2Int _coordinate)
        {
            return new BoardUnit(Id, Team, _coordinate);
        }
    }

    public class TacticalBoard : IGridTopology
    {
        private readonly Dictionary<Vector2Int, bool> m_obstacleByCell = new();
        private readonly Dictionary<int, BoardUnit> m_unitsById = new();
        private readonly Dictionary<Vector2Int, int> m_unitIdByCell = new();
        private readonly List<int> m_unitOrder = new();

        public IEnumerable<Vector2Int> Cells => m_obstacleByCell.Keys;

        public IEnumerable<BoardUnit> Units
        {
            get
            {
                foreach (int _id in m_unitOrder)
                    yield return m_unitsById[_id];
            }
        }

        public void AddCell(Vector2Int _coordinate, bool _isObstacle = false)
        {
            m_obstacleByCell[_coordinate] = _isObstacle;
        }

        public void AddUnit(int _id, int _team, Vector2Int _coordinate)
        {
            m_unitsById.Add(_id, new BoardUnit(_id, _team, _coordinate));
            m_unitIdByCell.Add(_coordinate, _id);
            m_unitOrder.Add(_id);
        }

        public void MoveUnit(int _id, Vector2Int _coordinate)
        {
            BoardUnit _unit = m_unitsById[_id];

            if (_unit.Coordinate == _coordinate)
                return;

            m_unitIdByCell.Remove(_unit.Coordinate);
            m_unitIdByCell.Add(_coordinate, _id);
            m_unitsById[_id] = _unit.MovedTo(_coordinate);
        }

        public void MoveUnits(IReadOnlyDictionary<int, Vector2Int> _destinations)
        {
            foreach (int _id in _destinations.Keys)
                m_unitIdByCell.Remove(m_unitsById[_id].Coordinate);

            foreach (KeyValuePair<int, Vector2Int> _destination in _destinations)
            {
                m_unitIdByCell.Add(_destination.Value, _destination.Key);
                m_unitsById[_destination.Key] = m_unitsById[_destination.Key].MovedTo(_destination.Value);
            }
        }

        public void RemoveUnit(int _id)
        {
            if (!m_unitsById.TryGetValue(_id, out BoardUnit _unit))
                return;

            m_unitIdByCell.Remove(_unit.Coordinate);
            m_unitsById.Remove(_id);
            m_unitOrder.Remove(_id);
        }

        public bool HasUnit(int _id)
        {
            return m_unitsById.ContainsKey(_id);
        }

        public BoardUnit GetUnit(int _id)
        {
            return m_unitsById[_id];
        }

        public bool TryGetUnitAt(Vector2Int _coordinate, out BoardUnit _unit)
        {
            if (m_unitIdByCell.TryGetValue(_coordinate, out int _id))
            {
                _unit = m_unitsById[_id];
                return true;
            }

            _unit = default;
            return false;
        }

        public bool IsObstacle(Vector2Int _coordinate)
        {
            return m_obstacleByCell.TryGetValue(_coordinate, out bool _isObstacle) && _isObstacle;
        }

        public bool Contains(Vector2Int _coordinate)
        {
            return m_obstacleByCell.ContainsKey(_coordinate);
        }

        public CellFlags GetFlags(Vector2Int _coordinate)
        {
            if (!m_obstacleByCell.TryGetValue(_coordinate, out bool _isObstacle))
                return CellFlags.None;

            CellFlags _flags = _isObstacle ? CellFlags.Obstacle : CellFlags.None;

            if (m_unitIdByCell.ContainsKey(_coordinate))
                _flags |= CellFlags.Occupied;

            return _flags;
        }

        public TacticalBoard Clone()
        {
            TacticalBoard _clone = new TacticalBoard();

            foreach (KeyValuePair<Vector2Int, bool> _cell in m_obstacleByCell)
                _clone.AddCell(_cell.Key, _cell.Value);

            foreach (BoardUnit _unit in Units)
                _clone.AddUnit(_unit.Id, _unit.Team, _unit.Coordinate);

            return _clone;
        }

        public static TacticalBoard Parse(string _map, out Dictionary<char, int> _unitIdByGlyph)
        {
            string[] _lines = _map.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            List<string> _rows = new List<string>();

            foreach (string _line in _lines)
            {
                if (_line.Trim().Length > 0)
                    _rows.Add(_line);
            }

            TacticalBoard _board = new TacticalBoard();
            _unitIdByGlyph = new Dictionary<char, int>();

            for (int _row = 0; _row < _rows.Count; _row++)
            {
                string _text = _rows[_row];
                int _y = _rows.Count - 1 - _row;

                for (int _x = 0; _x < _text.Length; _x++)
                {
                    char _glyph = _text[_x];
                    Vector2Int _coordinate = new Vector2Int(_x, _y);

                    if (_glyph == ' ')
                        continue;

                    _board.AddCell(_coordinate, _glyph == '#');

                    if (!char.IsLetter(_glyph))
                        continue;

                    int _id = _unitIdByGlyph.Count + 1;
                    _unitIdByGlyph.Add(_glyph, _id);
                    _board.AddUnit(_id, char.IsUpper(_glyph) ? 1 : 2, _coordinate);
                }
            }

            return _board;
        }
    }
}

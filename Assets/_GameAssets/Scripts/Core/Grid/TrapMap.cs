using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Deckbuilder.Grid
{
    public class TrapMap<T> where T : class
    {
        private readonly IGridTopology m_topology;
        private readonly Dictionary<Vector2Int, List<T>> m_trapsByCell = new Dictionary<Vector2Int, List<T>>();
        private readonly Dictionary<T, Vector2Int> m_centerByTrap = new Dictionary<T, Vector2Int>();

        public TrapMap(IGridTopology _topology)
        {
            m_topology = _topology;
        }

        public bool CanPlaceAt(Vector2Int _coordinate)
        {
            return CanCover(_coordinate)
                && (m_topology.GetFlags(_coordinate) & CellFlags.Occupied) == 0
                && !m_centerByTrap.ContainsValue(_coordinate);
        }

        public List<Vector2Int> Place(T _trap, Vector2Int _center, IEnumerable<Vector2Int> _zone)
        {
            List<Vector2Int> _covered = _zone.Where(CanCover).ToList();
            m_centerByTrap.Add(_trap, _center);

            foreach (Vector2Int _coordinate in _covered)
            {
                if (!m_trapsByCell.TryGetValue(_coordinate, out List<T> _traps))
                    m_trapsByCell[_coordinate] = _traps = new List<T>();

                _traps.Add(_trap);
            }

            return _covered;
        }

        public IReadOnlyList<T> GetAt(Vector2Int _coordinate)
        {
            return m_trapsByCell.TryGetValue(_coordinate, out List<T> _traps) ? _traps : Array.Empty<T>();
        }

        public void Remove(T _trap)
        {
            m_centerByTrap.Remove(_trap);

            foreach (List<T> _traps in m_trapsByCell.Values)
                _traps.Remove(_trap);
        }

        private bool CanCover(Vector2Int _coordinate)
        {
            return m_topology.Contains(_coordinate) && (m_topology.GetFlags(_coordinate) & CellFlags.Obstacle) == 0;
        }
    }
}

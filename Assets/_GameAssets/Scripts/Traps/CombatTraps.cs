using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Combat;
using Deckbuilder.Grid;
using UnityEngine;

namespace Deckbuilder.Traps
{
    public class CombatTraps
    {
        private readonly CombatManager m_combatManager;
        private readonly Trap m_prefab;
        private readonly CellHighlightStyle m_zoneStyle;
        private readonly CellHighlightStyle m_enemyZoneStyle;
        private readonly TrapMap<Trap> m_map;
        private readonly List<Trap> m_unsprungTraps = new List<Trap>();
        private readonly List<Trap> m_hoveredTraps = new List<Trap>();

        public IEnumerable<Vector2Int> Centers => m_unsprungTraps.Select(_trap => _trap.Cell.Coordinate);

        public CombatTraps(CombatManager _combatManager, Trap _prefab, CellHighlightStyle _zoneStyle, CellHighlightStyle _enemyZoneStyle)
        {
            m_combatManager = _combatManager;
            m_prefab = _prefab;
            m_zoneStyle = _zoneStyle;
            m_enemyZoneStyle = _enemyZoneStyle;
            m_map = new TrapMap<Trap>(_combatManager.Grid);
        }

        public bool CanPlaceAt(GridCell _cell)
        {
            return m_map.CanPlaceAt(_cell.Coordinate);
        }

        public void Place(CardActionContext _context, IReadOnlyList<CardAction> _actions)
        {
            ArenaGrid _grid = m_combatManager.Grid;
            ZoneDefinition _zone = _context.EffectZone;
            IEnumerable<Vector2Int> _coordinates = GridShapeUtility.GetCoordinates(_context.TargetCell.Coordinate, _zone.Shape, _zone.MaxRange, _zone.MinRange);

            Trap _trap = Object.Instantiate(m_prefab, _context.TargetCell.transform.position, Quaternion.identity);
            List<GridCell> _coveredCells = m_map.Place(_trap, _context.TargetCell.Coordinate, _coordinates).Select(_coordinate => _grid.GetCell(_coordinate)).ToList();
            _trap.Arm(_context, _actions, _coveredCells, _grid.CreateHighlightSource(Trap.BelongsToEnemies(_context.Caster) ? m_enemyZoneStyle : m_zoneStyle));
            m_unsprungTraps.Add(_trap);
        }

        public IReadOnlyList<Trap> GetAt(Vector2Int _coordinate)
        {
            return m_map.GetAt(_coordinate);
        }

        public IReadOnlyList<Trap> GetTriggeredBy(Entity _unit, Vector2Int _coordinate)
        {
            return m_map.GetAt(_coordinate).Where(_trap => _trap.IsTriggeredBy(_unit)).ToList();
        }

        public int CountOwnedBy(Entity _owner)
        {
            return m_unsprungTraps.Count(_trap => _trap.Owner == _owner);
        }

        public bool TryTrigger(Entity _unit, GridCell _cell)
        {
            _unit.TryGetModule(out EntityHealthModule _health);

            if (_health.IsDead)
                return false;

            IReadOnlyList<Trap> _traps = GetTriggeredBy(_unit, _cell.Coordinate);

            foreach (Trap _trap in _traps)
            {
                m_map.Remove(_trap);
                m_combatManager.TriggeredEffects.QueueTrap(_trap, _unit);
            }

            return _traps.Count > 0;
        }

        public void Spring(Trap _trap)
        {
            ClearHovered();
            m_unsprungTraps.Remove(_trap);
            _trap.Spring();
        }

        public void ShowTooltipOf(GridCell _cellOrNull)
        {
            if (_cellOrNull == null)
            {
                ClearHovered();
                return;
            }

            List<Trap> _traps = m_map.GetAt(_cellOrNull.Coordinate).OrderBy(_trap => _trap.Cell == _cellOrNull ? 0 : 1).ToList();

            if (_traps.SequenceEqual(m_hoveredTraps))
                return;

            ClearHovered();
            m_hoveredTraps.AddRange(_traps);

            if (m_hoveredTraps.Count > 0)
                m_hoveredTraps[0].ShowTooltipsOf(m_hoveredTraps);
        }

        public void RemoveAllOwnedBy(Entity _owner)
        {
            foreach (Trap _trap in m_unsprungTraps.Where(_trap => _trap.Owner == _owner).ToList())
                Remove(_trap);
        }

        public void Clear()
        {
            foreach (Trap _trap in m_unsprungTraps.ToList())
                Remove(_trap);
        }

        private void Remove(Trap _trap)
        {
            ClearHovered();
            m_map.Remove(_trap);
            m_unsprungTraps.Remove(_trap);
            _trap.Disarm();
        }

        private void ClearHovered()
        {
            if (m_hoveredTraps.Count > 0)
                m_hoveredTraps[0].HideTooltips();

            m_hoveredTraps.Clear();
        }
    }
}

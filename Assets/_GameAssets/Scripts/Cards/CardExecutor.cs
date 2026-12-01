using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Combat;
using Deckbuilder.Grid;

namespace Deckbuilder.Cards
{
    public static class CardExecutor
    {
        public static GridCell GetEffectiveCell(Entity _entity)
        {
            return _entity != null && _entity.TryGetModule(out EntityCombatMoverModule _combatMover) ? _combatMover.EffectiveCell : null;
        }

        public static bool IsWithinTargetZone(CombatManager _combatManager, CardInstance _card, Entity _caster, GridCell _targetCell)
        {
            GridCell _casterCell = GetEffectiveCell(_caster);
            if (_combatManager == null || _card == null || _targetCell == null || _casterCell == null)
                return false;

            ZoneDefinition _targetZone = _card.TargetZone;
            foreach (GridCell _cell in _combatManager.Grid.GetCellsInZone(_casterCell.Coordinate, _targetZone.Shape, _targetZone.MaxRange, _targetZone.MinRange))
            {
                if (_cell == _targetCell)
                    return true;
            }

            return false;
        }

        public static bool CanTarget(CombatManager _combatManager, CardInstance _card, Entity _caster, GridCell _targetCell)
        {
            if (!IsWithinTargetZone(_combatManager, _card, _caster, _targetCell))
                return false;

            if (_card.RequiresLineOfSight && !_combatManager.Grid.HasLineOfSight(GetEffectiveCell(_caster), _targetCell, out GridCell _blockingCell, _caster))
                return false;

            return true;
        }

        public static bool TryResolve(CombatManager _combatManager, CardInstance _card, Entity _caster, GridCell _targetCell, out CardActionContext _context)
        {
            if (!CanTarget(_combatManager, _card, _caster, _targetCell))
            {
                _context = default;
                return false;
            }

            _context = CreateContext(_combatManager, _card, _caster, _targetCell);
            return true;
        }

        public static CardActionContext CreateContext(CombatManager _combatManager, CardInstance _card, Entity _caster, GridCell _targetCell)
        {
            List<Entity> _entitiesInEffectZone = new List<Entity>();
            foreach (GridCell _cell in _combatManager.Grid.GetCellsInZone(_targetCell.Coordinate, _card.EffectZone.Shape, _card.EffectZone.MaxRange, _card.EffectZone.MinRange))
            {
                if (_cell.Occupant != null)
                    _entitiesInEffectZone.Add(_cell.Occupant);
            }

            return new CardActionContext(_combatManager, _card, _targetCell, CreateTargets(_combatManager, _caster, _entitiesInEffectZone));
        }

        public static CardTargets CreateTargets(CombatManager _combatManager, Entity _caster, IReadOnlyList<Entity> _entitiesInEffectZone)
        {
            IEnumerable<Entity> _livingUnits = _combatManager.Grid.Cells
                .Select(_cell => _cell.Occupant)
                .Where(_unit => _unit != null && _unit.TryGetModule(out EntityHealthModule _health) && !_health.IsDead);

            return new CardTargets(_caster, _entitiesInEffectZone, _livingUnits);
        }

        public static List<Entity> GetAffectedEntities(CardActionContext _context)
        {
            List<Entity> _affected = new List<Entity>();

            foreach (Entity _entity in _context.Targets.Units)
            {
                foreach (CardAction _action in _context.Card.Actions)
                {
                    if (!_action.Affects(_entity, _context.Targets))
                        continue;

                    _affected.Add(_entity);
                    break;
                }
            }

            return _affected;
        }

        public static bool NeedsPlayerChoiceOnRelease(CardInstance _card)
        {
            IReadOnlyList<CardAction> _actions = _card.Actions;
            int _firstArrivalIndex = GetFirstArrivalIndex(_actions);

            for (int i = 0; i < _firstArrivalIndex; i++)
            {
                if (_actions[i].NeedsPlayerChoice)
                    return true;
            }

            return false;
        }

        public static IEnumerator ApplyOnRelease(CardActionContext _context)
        {
            IReadOnlyList<CardAction> _actions = _context.Card.Actions;
            int _firstArrivalIndex = GetFirstArrivalIndex(_actions);

            for (int i = 0; i < _firstArrivalIndex; i++)
            {
                IEnumerator _routine = ApplyToCasterAndCards(_actions[i], _context);
                while (_routine.MoveNext())
                    yield return _routine.Current;
            }
        }

        public static IEnumerator ApplyOnArrival(CardActionContext _context)
        {
            IReadOnlyList<CardAction> _actions = _context.Card.Actions;

            for (int i = GetFirstArrivalIndex(_actions); i < _actions.Count; i++)
            {
                IEnumerator _routine = ApplyToCasterAndCards(_actions[i], _context);
                while (_routine.MoveNext())
                    yield return _routine.Current;

                _actions[i].ApplyToTargetCell(_context);

                foreach (Entity _entity in _context.Targets.Units)
                    _actions[i].ApplyToEntity(_entity, _context);
            }
        }

        public static void ApplyToEntity(CardActionContext _context, Entity _entity)
        {
            foreach (CardAction _action in _context.Card.Actions)
                _action.ApplyToEntity(_entity, _context);
        }

        public static IEnumerator ApplyOnLastArrival(CardActionContext _context)
        {
            IReadOnlyList<CardAction> _actions = _context.Card.Actions;

            for (int i = GetFirstArrivalIndex(_actions); i < _actions.Count; i++)
            {
                IEnumerator _routine = ApplyToCasterAndCards(_actions[i], _context);
                while (_routine.MoveNext())
                    yield return _routine.Current;

                _actions[i].ApplyToTargetCell(_context);
            }
        }

        private static IEnumerator ApplyToCasterAndCards(CardAction _action, CardActionContext _context)
        {
            _action.ApplyToCaster(_context);
            return _action.ApplyToCards(_context);
        }

        private static int GetFirstArrivalIndex(IReadOnlyList<CardAction> _actions)
        {
            int _index = 0;
            while (_index < _actions.Count && _actions[_index].TargetsCaster)
                _index++;
            return _index;
        }
    }
}

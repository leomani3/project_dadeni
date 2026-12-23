using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Cards.Conditions;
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

        public static bool AcceptsTargetCell(CombatManager _combatManager, CardInstance _card, Entity _caster, GridCell _targetCell)
        {
            return _card.Actions.All(_action => _action.CanTargetCell(_combatManager, _caster, _targetCell));
        }

        public static bool CanTarget(CombatManager _combatManager, CardInstance _card, Entity _caster, GridCell _targetCell)
        {
            if (!IsWithinTargetZone(_combatManager, _card, _caster, _targetCell))
                return false;

            if (!AcceptsTargetCell(_combatManager, _card, _caster, _targetCell))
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

        private static CardActionContext CreateContext(CombatManager _combatManager, CardInstance _card, Entity _caster, GridCell _targetCell)
        {
            CardTargets _targets = CreateTargets(_combatManager, _caster, GetEntitiesInZone(_combatManager, _card.EffectZone, _targetCell));
            return new CardActionContext(_combatManager, _card, _card.Actions, _card.EffectZone, _targetCell, _targets, new CardResolution(), _card.Type == CardType.Attack, false);
        }

        public static CardActionContext CreateTriggeredContext(CombatManager _combatManager, CardInstance _card, IReadOnlyList<CardAction> _actions, ZoneDefinition _effectZone, Entity _owner, GridCell _targetCell, CardResolution _resolution, bool _isTrap = false, Entity _triggeringUnitOrNull = null)
        {
            List<Entity> _entitiesInEffectZone = GetEntitiesInZone(_combatManager, _effectZone, _targetCell);

            if (_triggeringUnitOrNull != null && !_entitiesInEffectZone.Contains(_triggeringUnitOrNull))
                _entitiesInEffectZone.Add(_triggeringUnitOrNull);

            CardTargets _targets = CreateTargets(_combatManager, _owner, _entitiesInEffectZone);
            return new CardActionContext(_combatManager, _card, _actions, _effectZone, _targetCell, _targets, _resolution, false, _isTrap);
        }

        private static List<Entity> GetEntitiesInZone(CombatManager _combatManager, ZoneDefinition _zone, GridCell _centerCell)
        {
            List<Entity> _entitiesInEffectZone = new List<Entity>();
            foreach (GridCell _cell in _combatManager.Grid.GetCellsInZone(_centerCell.Coordinate, _zone.Shape, _zone.MaxRange, _zone.MinRange))
            {
                if (_cell.Occupant != null)
                    _entitiesInEffectZone.Add(_cell.Occupant);
            }

            return _entitiesInEffectZone;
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
                foreach (CardAction _action in _context.Actions)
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
            foreach (CardStep _step in CardStep.Expand(_context.Actions, 0, GetFirstArrivalIndex(_context.Actions)))
            {
                IEnumerator _routine = ApplyToCasterAndCards(_step, _context);
                while (_routine.MoveNext())
                    yield return _routine.Current;
            }
        }

        public static IEnumerator ApplyOnArrival(CardActionContext _context)
        {
            foreach (CardStep _step in GetArrivalSteps(_context))
            {
                IEnumerator _routine = ApplyToCasterAndCards(_step, _context);
                while (_routine.MoveNext())
                    yield return _routine.Current;

                ApplyToTargetCell(_step, _context);

                foreach (Entity _entity in _context.Targets.Units)
                    ApplyStepToEntity(_step, _context, _entity);
            }
        }

        public static void ApplyToEntity(CardActionContext _context, Entity _entity)
        {
            foreach (CardStep _step in GetArrivalSteps(_context))
                ApplyStepToEntity(_step, _context, _entity);
        }

        public static IEnumerator ApplyOnLastArrival(CardActionContext _context)
        {
            foreach (CardStep _step in GetArrivalSteps(_context))
            {
                IEnumerator _routine = ApplyToCasterAndCards(_step, _context);
                while (_routine.MoveNext())
                    yield return _routine.Current;

                ApplyToTargetCell(_step, _context);
            }
        }

        private static List<CardStep> GetArrivalSteps(CardActionContext _context)
        {
            return CardStep.Expand(_context.Actions, GetFirstArrivalIndex(_context.Actions), _context.Actions.Count);
        }

        private static IEnumerator ApplyToCasterAndCards(CardStep _step, CardActionContext _context)
        {
            if (!_context.Conditions.AreMet(_step))
                yield break;

            _step.Action.ApplyToCaster(_context);

            IEnumerator _routine = _step.Action.ApplyToCards(_context);
            while (_routine.MoveNext())
                yield return _routine.Current;
        }

        private static void ApplyToTargetCell(CardStep _step, CardActionContext _context)
        {
            if (_context.Conditions.AreMet(_step))
                _step.Action.ApplyToTargetCell(_context);
        }

        private static void ApplyStepToEntity(CardStep _step, CardActionContext _context, Entity _entity)
        {
            if (!_step.ChecksTarget && !_step.Action.Affects(_entity, _context.Targets))
                return;

            if (_context.Conditions.AreMetFor(_step, _entity))
                _step.Action.ApplyToEntity(_entity, _context);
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

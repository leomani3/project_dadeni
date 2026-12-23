using System;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Grid;
using Deckbuilder.Traps;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class DisplaceCardAction : EntityCardAction
    {
        [SerializeField] private DisplacementKind m_kind = DisplacementKind.Push;
        [SerializeField, Min(1)] private int m_distance = 1;
        [SerializeField] private bool m_untilBlocked;

        public DisplacementKind Kind => m_kind;
        public int Distance => m_distance;
        public bool UntilBlocked => m_untilBlocked;

        private string Verb => m_kind == DisplacementKind.Push ? "Push" : "Pull";
        private string SelfVerb => m_kind == DisplacementKind.Push ? "Recoil" : "Dash";
        private string HowFar => m_untilBlocked ? "all the way" : "{0}";

        protected override string EffectZoneDescriptionFormat => $"{Verb} {HowFar}";
        protected override string SelfDescriptionFormat => $"{SelfVerb} {HowFar}";
        public override object[] DescriptionValues => new object[] { m_distance };

        protected override string GetGroupDescriptionFormat(string _group)
        {
            return $"{Verb} {_group} {HowFar}";
        }

        protected override void MultiplyAmount(int _multiplier)
        {
            m_distance *= _multiplier;
        }

        public static float CollisionDamagePerCell => GameConfig.Instance.gameSettings.pushCollisionDamagePerCell;

        public override void Preview(CardOutcomePreview _preview)
        {
            List<UnitOutcomePreview> _units = new List<UnitOutcomePreview>();

            if (TargetsCaster)
            {
                if (_preview.IsStepActive)
                    _units.Add(_preview.Caster);
            }
            else
            {
                foreach (UnitOutcomePreview _unit in _preview.Units)
                {
                    if (Affects(_unit.Entity, _preview.Targets) && _preview.IsStepActiveFor(_unit))
                        _units.Add(_unit);
                }
            }

            _units.RemoveAll(_unit => _unit.IsKilled || !_unit.HasCell);

            List<UnitOutcomePreview> _movedUnits = new List<UnitOutcomePreview>();

            ResolveInOrder(_preview.Board, _preview.Caster.Coordinate, _preview.TargetCell.Coordinate, _preview.IsTrap, _preview.GetArmedTraps, _units, _unit => _unit.Coordinate, (_unit, _result) =>
            {
                _unit.Displace(_result.End);

                if (_result.Moves)
                    _movedUnits.Add(_unit);

                if (_result.IsBlocked)
                    _unit.TakeDamage(_result.CellsBlocked * CollisionDamagePerCell);
            });

            foreach (Entity _entity in _preview.Targets.Units)
            {
                UnitOutcomePreview _movedUnit = _movedUnits.Find(_unit => _unit.Entity == _entity);

                if (_movedUnit != null)
                    _preview.TriggerGroundUnder(_movedUnit);
            }
        }

        protected override void PreviewOn(UnitOutcomePreview _unit, UnitOutcomePreview _caster)
        {
            throw new NotSupportedException($"{nameof(DisplaceCardAction)} previews every unit at once in {nameof(Preview)}.");
        }

        protected override void ApplyTo(Entity _entity, CardActionContext _context)
        {
            if (!_context.Resolution.Displacements.TryGetValue(this, out Dictionary<Entity, DisplacementResult> _plan))
            {
                _plan = Plan(_context);
                _context.Resolution.Displacements[this] = _plan;
            }

            if (!_plan.TryGetValue(_entity, out DisplacementResult _result))
                return;

            _entity.TryGetModule(out EntityCombatMoverModule _mover);
            _mover.Displace(_result);

            if (_result.IsBlocked && _entity.TryGetModule(out EntityHealthModule _health))
                _health.TakeDamage(_result.CellsBlocked * CollisionDamagePerCell, false);
        }

        private Dictionary<Entity, DisplacementResult> Plan(CardActionContext _context)
        {
            List<Entity> _units = new List<Entity>();

            if (TargetsCaster)
            {
                _units.Add(_context.Caster);
            }
            else
            {
                foreach (Entity _entity in _context.Targets.Units)
                {
                    if (Affects(_entity, _context.Targets))
                        _units.Add(_entity);
                }
            }

            _units.RemoveAll(_unit => CardExecutor.GetEffectiveCell(_unit) == null || (_unit.TryGetModule(out EntityHealthModule _health) && _health.IsDead));

            Dictionary<Entity, DisplacementResult> _plan = new Dictionary<Entity, DisplacementResult>();
            GridOccupancyOverlay _board = new GridOccupancyOverlay(_context.CombatManager.Grid);
            Vector2Int _casterCoordinate = CardExecutor.GetEffectiveCell(_context.Caster).Coordinate;

            ResolveInOrder(_board, _casterCoordinate, _context.TargetCell.Coordinate, _context.IsTrap, _context.CombatManager.Traps.GetTriggeredBy, _units, _unit => CardExecutor.GetEffectiveCell(_unit).Coordinate, (_unit, _result) => _plan[_unit] = _result);
            return _plan;
        }

        private void ResolveInOrder<T>(GridOccupancyOverlay _board, Vector2Int _caster, Vector2Int _targetCell, bool _isTrap, Func<T, Vector2Int, IReadOnlyList<Trap>> _getTraps, List<T> _units, Func<T, Vector2Int> _getCoordinate, Action<T, DisplacementResult> _onResolved)
        {
            List<(T Unit, Vector2Int Coordinate, Vector2Int Origin)> _ordered = new List<(T, Vector2Int, Vector2Int)>();

            foreach (T _unit in _units)
            {
                Vector2Int _coordinate = _getCoordinate(_unit);
                _ordered.Add((_unit, _coordinate, _isTrap ? _targetCell : GridDisplacement.GetOrigin(_caster, _targetCell, _coordinate)));
            }

            _ordered = _ordered
                .OrderBy(_entry => GridDisplacement.GetResolutionOrderKey(m_kind, _entry.Origin, _entry.Coordinate))
                .ThenBy(_entry => _entry.Coordinate.x)
                .ThenBy(_entry => _entry.Coordinate.y)
                .ToList();

            HashSet<Trap> _reachedTraps = new HashSet<Trap>();

            foreach ((T _unit, Vector2Int _coordinate, Vector2Int _origin) in _ordered)
            {
                DisplacementResult _result = GridDisplacement.Resolve(_board, m_kind, _origin, _coordinate, m_distance, m_untilBlocked, _cell =>
                {
                    IReadOnlyList<Trap> _traps = _getTraps(_unit, _cell);
                    bool _isStopped = _traps.Any(_trap => !_reachedTraps.Contains(_trap));
                    _reachedTraps.UnionWith(_traps);
                    return _isStopped;
                });

                _board.Move(_coordinate, _result.End);
                _onResolved(_unit, _result);
            }
        }
    }
}

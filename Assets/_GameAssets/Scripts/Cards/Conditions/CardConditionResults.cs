using System;
using System.Collections.Generic;
using Deckbuilder.Cards.Actions;

namespace Deckbuilder.Cards.Conditions
{
    public class CardStep
    {
        private readonly List<ConditionalCardAction> m_conditionals;

        public CardAction Action { get; }
        public IReadOnlyList<ConditionalCardAction> Conditionals => m_conditionals;
        public bool ChecksTarget => m_conditionals.Exists(_conditional => _conditional.ChecksTarget);

        private CardStep(CardAction _action, IEnumerable<ConditionalCardAction> _conditionals)
        {
            Action = _action;
            m_conditionals = new List<ConditionalCardAction>(_conditionals);
        }

        public static List<CardStep> Expand(IReadOnlyList<CardAction> _actions, int _startIndex, int _endIndex)
        {
            List<CardStep> _steps = new List<CardStep>();
            AddSteps(_steps, _actions, _startIndex, _endIndex, new List<ConditionalCardAction>());
            return _steps;
        }

        private static void AddSteps(List<CardStep> _steps, IReadOnlyList<CardAction> _actions, int _startIndex, int _endIndex, List<ConditionalCardAction> _conditionals)
        {
            for (int _i = _startIndex; _i < _endIndex; _i++)
            {
                if (!(_actions[_i] is ConditionalCardAction _conditional))
                {
                    _steps.Add(new CardStep(_actions[_i], _conditionals));
                    continue;
                }

                _conditionals.Add(_conditional);
                AddSteps(_steps, _conditional.NestedActions, 0, _conditional.NestedActions.Count, _conditionals);
                _conditionals.RemoveAt(_conditionals.Count - 1);
            }
        }
    }

    public class CardConditionResults
    {
        private readonly CardTargets m_targets;
        private readonly CombatDeck m_deck;
        private readonly CardInstance m_aimedCardOrNull;
        private readonly Func<Entity, UnitOutcomePreview> m_getLivingUnitOrNull;
        private readonly Dictionary<ConditionalCardAction, bool> m_results = new();
        private readonly Dictionary<(ConditionalCardAction, Entity), bool> m_targetResults = new();

        public CardConditionResults(CardTargets _targets, CombatDeck _deck, CardInstance _aimedCardOrNull, Func<Entity, UnitOutcomePreview> _getLivingUnitOrNull)
        {
            m_targets = _targets;
            m_deck = _deck;
            m_aimedCardOrNull = _aimedCardOrNull;
            m_getLivingUnitOrNull = _getLivingUnitOrNull;
        }

        public static UnitOutcomePreview ReadLivingUnitOrNull(Entity _entity)
        {
            if (_entity == null)
                return null;

            _entity.TryGetModule(out EntityHealthModule _health);
            return _health.IsDead ? null : new UnitOutcomePreview(_entity, false);
        }

        public bool AreMet(CardStep _step)
        {
            foreach (ConditionalCardAction _conditional in _step.Conditionals)
            {
                if (!IsMet(_conditional))
                    return false;
            }

            return true;
        }

        public bool AreMetFor(CardStep _step, Entity _target)
        {
            foreach (ConditionalCardAction _conditional in _step.Conditionals)
            {
                bool _isMet = _conditional.ChecksTarget ? IsMetByTarget(_conditional, _target) : IsMet(_conditional);

                if (!_isMet)
                    return false;
            }

            return true;
        }

        private bool IsMet(ConditionalCardAction _conditional)
        {
            if (!m_results.TryGetValue(_conditional, out bool _isMet))
            {
                _isMet = Check(_conditional);
                m_results.Add(_conditional, _isMet);
            }

            return _isMet;
        }

        private bool Check(ConditionalCardAction _conditional)
        {
            switch (_conditional.Condition)
            {
                case DeckCondition _deckCondition:
                    return _deckCondition.IsMet(m_deck, m_aimedCardOrNull);

                case UnitCondition _unitCondition when _unitCondition.ChecksTarget:
                    return IsMetByAnyTarget(_conditional);

                case UnitCondition _unitCondition:
                    return IsMetBy(_unitCondition, m_targets.Caster);

                default:
                    throw new InvalidOperationException($"{_conditional.Condition} cannot be checked.");
            }
        }

        private bool IsMetByAnyTarget(ConditionalCardAction _conditional)
        {
            bool _isMet = false;

            foreach (Entity _unit in m_targets.Units)
                _isMet |= IsMetByTarget(_conditional, _unit) && m_targets.IsInEffectZone(_unit);

            return _isMet;
        }

        private bool IsMetByTarget(ConditionalCardAction _conditional, Entity _target)
        {
            if (!m_targetResults.TryGetValue((_conditional, _target), out bool _isMet))
            {
                UnitCondition _condition = (UnitCondition)_conditional.Condition;
                _isMet = _condition.CanCheck(_target) && IsMetBy(_condition, _target);
                m_targetResults.Add((_conditional, _target), _isMet);
            }

            return _isMet;
        }

        private bool IsMetBy(UnitCondition _condition, Entity _entity)
        {
            UnitOutcomePreview _unit = m_getLivingUnitOrNull(_entity);
            return _unit == null ? _condition.IsMetByDeadUnit : _condition.IsMet(_unit);
        }
    }
}

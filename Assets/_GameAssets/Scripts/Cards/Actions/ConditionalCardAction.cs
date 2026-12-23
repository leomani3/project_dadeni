using System;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards.Conditions;
using Deckbuilder.Combat;
using Deckbuilder.Grid;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class ConditionalCardAction : CardAction
    {
        [SerializeReference] private CardCondition m_condition;
        [SerializeReference] private List<CardAction> m_actions = new List<CardAction>();

        public CardCondition Condition => m_condition;
        public bool ChecksTarget => m_condition is UnitCondition _unitCondition && _unitCondition.ChecksTarget;

        public override bool IsConditional => true;
        public override IReadOnlyList<CardAction> NestedActions => m_actions;
        public override bool TargetsCaster => m_actions.TrueForAll(_action => _action.TargetsCaster);
        public override bool NeedsPlayerChoice => m_actions.Exists(_action => _action.NeedsPlayerChoice);
        public override string DescriptionPrefix => ConditionWording.GetPrefix(m_condition.Clause);
        public override string DescriptionFormat => string.Empty;
        public override object[] DescriptionValues => Array.Empty<object>();

        protected override void MultiplyAmount(int _multiplier)
        {
            m_actions = m_actions.Select(_action => _action.CreateMultiplied(_multiplier)).ToList();
        }

        public override bool CanTargetCell(CombatManager _combatManager, Entity _caster, GridCell _targetCell)
        {
            return m_actions.TrueForAll(_action => _action.CanTargetCell(_combatManager, _caster, _targetCell));
        }

        public override bool Affects(Entity _entity, CardTargets _targets)
        {
            return m_actions.Exists(_action => _action.Affects(_entity, _targets));
        }

        public override void Preview(CardOutcomePreview _preview)
        {
            throw new NotSupportedException("A conditional action is expanded into steps, it is never previewed itself.");
        }
    }
}

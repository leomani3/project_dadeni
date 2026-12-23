using System;
using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Combat;
using Deckbuilder.Grid;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class PlaceTrapCardAction : CardAction
    {
        [SerializeReference] private List<CardAction> m_actions = new List<CardAction>();

        public override IReadOnlyList<CardAction> NestedActions => m_actions;
        public override string DescriptionPrefix => "Trap: ";
        public override string DescriptionFormat => string.Empty;
        public override object[] DescriptionValues => Array.Empty<object>();

        protected override void MultiplyAmount(int _multiplier)
        {
            m_actions = m_actions.Select(_action => _action.CreateMultiplied(_multiplier)).ToList();
        }

        public override bool CanTargetCell(CombatManager _combatManager, Entity _caster, GridCell _targetCell)
        {
            return _combatManager.Traps.CanPlaceAt(_targetCell) && CardExecutor.GetEffectiveCell(_caster) != _targetCell;
        }

        public override void Preview(CardOutcomePreview _preview)
        {
        }

        public override void ApplyToTargetCell(CardActionContext _context)
        {
            _context.CombatManager.Traps.Place(_context, m_actions);
        }
    }
}

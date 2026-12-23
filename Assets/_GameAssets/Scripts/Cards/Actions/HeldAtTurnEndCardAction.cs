using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class HeldAtTurnEndCardAction : CardAction
    {
        [SerializeReference] private List<CardAction> m_actions = new List<CardAction>();

        public override IReadOnlyList<CardAction> NestedActions => m_actions;
        public override bool TargetsCaster => true;
        public override string DescriptionPrefix => "If held at the end of your turn, ";
        public override string DescriptionFormat => string.Empty;
        public override object[] DescriptionValues => Array.Empty<object>();

        protected override void MultiplyAmount(int _multiplier)
        {
            m_actions = m_actions.Select(_action => _action.CreateMultiplied(_multiplier)).ToList();
        }

        public override void Preview(CardOutcomePreview _preview)
        {
        }
    }
}

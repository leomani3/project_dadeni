using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class ChangeCardCostCardAction : SelectCardsCardAction
    {
        [SerializeField] private CardCostChange m_change = CardCostChange.Reduce;
        [SerializeField, Min(0)] private int m_amount = 1;
        [SerializeField] private CardChangeDuration m_duration = CardChangeDuration.ThisTurn;

        public override string DescriptionFormat => CardWording.GetSelectionFormat(Rule, Verb, Suffix);
        protected override string PromptFormat => CardWording.GetPromptFormat(Rule, "Cost", PromptSuffix);
        public override object[] DescriptionValues => new[] { base.DescriptionValues[0], base.DescriptionValues[1], base.DescriptionValues[2], m_amount };

        private string Verb => m_change switch
        {
            CardCostChange.SetTo => "Set the cost of",
            CardCostChange.Reduce => "Reduce the cost of",
            CardCostChange.Increase => "Increase the cost of",
            _ => throw new ArgumentOutOfRangeException(nameof(m_change), m_change, "This cost change has no wording.")
        };

        private string PromptSuffix => m_change switch
        {
            CardCostChange.SetTo => " {3}",
            CardCostChange.Reduce => " {3} less",
            CardCostChange.Increase => " {3} more",
            _ => throw new ArgumentOutOfRangeException(nameof(m_change), m_change, "This cost change has no wording.")
        } + CardWording.GetDurationSuffix(m_duration);

        private string Suffix => (m_change == CardCostChange.SetTo ? " to {3}" : " by {3}") + CardWording.GetDurationSuffix(m_duration);

        protected override void ApplyToSelected(List<CardInstance> _cards, CombatDeck _deck)
        {
            foreach (CardInstance _card in _cards)
            {
                _card.CostModifiers.Add(m_change, m_amount, m_duration);
                _deck.NotifyCardChanged(_card);
            }
        }
    }
}

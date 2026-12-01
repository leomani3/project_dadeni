using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class RetainCardsCardAction : SelectCardsCardAction
    {
        public override string DescriptionFormat => CardWording.GetSelectionFormat(Rule, "Retain", " this turn");
        protected override string PromptFormat => CardWording.GetPromptFormat(Rule, "Retain", " this turn");

        protected override bool CanSelect(CardInstance _card)
        {
            return !_card.IsRetainedThisTurn;
        }

        protected override void ApplyToSelected(List<CardInstance> _cards, CombatDeck _deck)
        {
            foreach (CardInstance _card in _cards)
            {
                _card.IsRetainedThisTurn = true;
                _deck.NotifyCardChanged(_card);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class MoveCardsCardAction : SelectCardsCardAction
    {
        [SerializeField] private CardDestination m_destination = CardDestination.DiscardPile;

        public override string DescriptionFormat => CardWording.GetMoveFormat(Rule, m_destination);
        protected override string PromptFormat => CardWording.GetMovePromptFormat(Rule, m_destination);

        protected override void ApplyToSelected(List<CardInstance> _cards, CombatDeck _deck)
        {
            _deck.MoveCards(_cards, m_destination);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class UpgradeCardsCardAction : SelectCardsCardAction
    {
        public override string DescriptionFormat => CardWording.GetSelectionFormat(Rule, "Upgrade", string.Empty);
        protected override string PromptFormat => CardWording.GetPromptFormat(Rule, "Upgrade", string.Empty);
        protected override bool PreviewsUpgrade => true;

        protected override bool CanSelect(CardInstance _card)
        {
            return !_card.IsUpgraded;
        }

        protected override void ApplyToSelected(List<CardInstance> _cards, CombatDeck _deck)
        {
            foreach (CardInstance _card in _cards)
            {
                _card.Upgrade();
                _deck.NotifyCardChanged(_card);
            }
        }
    }
}

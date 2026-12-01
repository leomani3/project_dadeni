using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class TransformCardsCardAction : SelectCardsCardAction
    {
        [SerializeField] private CardConfig m_card;
        [SerializeField] private bool m_isUpgraded;

        public override string DescriptionFormat => CardWording.GetSelectionFormat(Rule, "Transform", " into {3}");
        protected override string PromptFormat => CardWording.GetPromptFormat(Rule, "Transform", " into {3}");
        public override object[] DescriptionValues => new[] { base.DescriptionValues[0], base.DescriptionValues[1], base.DescriptionValues[2], new CardInstance(m_card, m_isUpgraded).AccentedName };

        public override bool TryGetReferencedCard(out CardInstance _card)
        {
            _card = new CardInstance(m_card, m_isUpgraded);
            return true;
        }

        protected override void ApplyToSelected(List<CardInstance> _cards, CombatDeck _deck)
        {
            foreach (CardInstance _card in _cards)
                _deck.Replace(_card, new CardInstance(m_card, m_isUpgraded));
        }
    }
}

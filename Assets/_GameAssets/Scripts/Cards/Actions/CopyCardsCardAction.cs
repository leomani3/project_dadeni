using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class CopyCardsCardAction : SelectCardsCardAction
    {
        [SerializeField, Min(1)] private int m_copies = 1;
        [SerializeField] private CardDestination m_destination = CardDestination.Hand;

        public override string DescriptionFormat => CardWording.GetSelectionFormat(Rule, Verb, Suffix);
        protected override string PromptFormat => CardWording.GetPromptFormat(Rule, "Copy", string.Empty);
        public override object[] DescriptionValues => new[] { base.DescriptionValues[0], base.DescriptionValues[1], base.DescriptionValues[2], m_copies };

        private string Verb => CardWording.GetCreationVerb(m_destination, out string _) + (m_copies == 1 ? " a copy of" : " {3} copies of");

        private string Suffix
        {
            get
            {
                CardWording.GetCreationVerb(m_destination, out string _suffix);
                return _suffix;
            }
        }

        protected override void ApplyToSelected(List<CardInstance> _cards, CombatDeck _deck)
        {
            List<CardInstance> _createdCards = new List<CardInstance>();

            foreach (CardInstance _card in _cards)
            {
                for (int _i = 0; _i < m_copies; _i++)
                    _createdCards.Add(_card.CreateCopy());
            }

            _deck.AddNewCards(_createdCards, m_destination);
        }
    }
}

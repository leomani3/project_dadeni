using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class AddCardsCardAction : CardAction
    {
        [SerializeField] private CardConfig m_card;
        [SerializeField] private bool m_isUpgraded;
        [SerializeField, Min(1)] private int m_count = 1;
        [SerializeField] private CardDestination m_destination = CardDestination.Hand;

        public CardConfig Card => m_card;
        public override bool TargetsCaster => true;
        public override object[] DescriptionValues => new object[] { m_count, new CardInstance(m_card, m_isUpgraded).AccentedName };

        public override string DescriptionFormat
        {
            get
            {
                string _verb = CardWording.GetCreationVerb(m_destination, out string _suffix);
                return $"{_verb} {{0}} {{1}}{_suffix}";
            }
        }

        public override bool TryGetReferencedCard(out CardInstance _card)
        {
            _card = new CardInstance(m_card, m_isUpgraded);
            return true;
        }

        protected override void MultiplyAmount(int _multiplier)
        {
            m_count *= _multiplier;
        }

        public override void Preview(CardOutcomePreview _preview)
        {
        }

        public override IEnumerator ApplyToCards(CardActionContext _context)
        {
            List<CardInstance> _createdCards = new List<CardInstance>();

            for (int _i = 0; _i < m_count; _i++)
                _createdCards.Add(new CardInstance(m_card, m_isUpgraded));

            _context.CombatManager.Deck.AddNewCards(_createdCards, m_destination);
            yield break;
        }
    }
}

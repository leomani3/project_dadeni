using System;
using System.Collections;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class DrawCardsCardAction : CardAction
    {
        [SerializeField, Min(1)] private int m_count = 1;
        [SerializeField] private CardTypeFilter m_typeFilter = CardTypeFilter.Any;
        [SerializeField, Tooltip("Draws as many cards as the previous card selection of this card selected.")] private bool m_drawsThatMany;

        public bool UsesCount => !m_drawsThatMany;

        public override bool TargetsCaster => true;
        public override string DescriptionFormat => CardWording.GetDrawFormat(m_typeFilter, m_count, m_drawsThatMany);
        public override object[] DescriptionValues => new object[] { m_count, CardWording.GetNoun(m_typeFilter, m_drawsThatMany ? 0 : m_count) };

        protected override void MultiplyAmount(int _multiplier)
        {
            m_count *= _multiplier;
        }

        public override void Preview(CardOutcomePreview _preview)
        {
        }

        public override IEnumerator ApplyToCards(CardActionContext _context)
        {
            _context.CombatManager.Deck.DrawNext(m_typeFilter, m_drawsThatMany ? _context.Resolution.LastSelectedCardCount : m_count);
            yield break;
        }
    }
}

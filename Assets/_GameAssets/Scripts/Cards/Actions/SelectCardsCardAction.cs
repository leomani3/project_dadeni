using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public abstract class SelectCardsCardAction : CardAction
    {
        [SerializeField] private CardPileType m_pile = CardPileType.Hand;
        [SerializeField] private CardSelectionMode m_selection = CardSelectionMode.PlayerChoice;
        [SerializeField] private CardCountMode m_countMode = CardCountMode.Exactly;
        [SerializeField, Min(1)] private int m_count = 1;
        [SerializeField] private CardTypeFilter m_typeFilter = CardTypeFilter.Any;
        [SerializeField, Min(0), Tooltip("Above 0, the player only sees this many cards from the top of the draw pile.")] private int m_lookedAtCount;

        public bool UsesCountMode => m_selection == CardSelectionMode.PlayerChoice;
        public bool UsesCount => m_selection != CardSelectionMode.All && !(UsesCountMode && m_countMode == CardCountMode.AnyNumber);
        public bool UsesLookedAtCount => UsesCountMode && m_pile == CardPileType.DrawPile;

        public override bool TargetsCaster => true;
        public override bool NeedsPlayerChoice => m_selection == CardSelectionMode.PlayerChoice;
        public override object[] DescriptionValues => new object[] { m_count, CardWording.GetNoun(Rule), m_lookedAtCount };

        protected CardSelectionRule Rule => new CardSelectionRule(m_pile, m_selection, m_countMode, m_count, m_lookedAtCount, m_typeFilter);
        protected abstract string PromptFormat { get; }
        protected virtual bool PreviewsUpgrade => false;

        protected override void MultiplyAmount(int _multiplier)
        {
            m_count *= _multiplier;
        }

        public override void Preview(CardOutcomePreview _preview)
        {
        }

        public sealed override IEnumerator ApplyToCards(CardActionContext _context)
        {
            CardSelectionRule _rule = Rule;
            List<CardInstance> _seenCards = _context.CombatManager.Deck.GetSelectableCardsTopFirst(m_pile);

            if (_rule.LooksAtTopOfDrawPile)
                _seenCards = _seenCards.Take(m_lookedAtCount).ToList();

            List<CardInstance> _candidates = _seenCards.FindAll(_card => CardSelectionRule.Matches(m_typeFilter, _card.Type) && CanSelect(_card));
            List<CardInstance> _selected;

            if (_rule.IsPlayerChoice)
            {
                List<CardInstance> _shownCards = _rule.LooksAtTopOfDrawPile ? _seenCards : _candidates;
                CardChoice<CardInstance> _choice = new CardChoice<CardInstance>(SortForDisplay(_shownCards), _candidates, m_countMode, m_count) { PreviewsUpgrade = PreviewsUpgrade };

                if (_choice.IsForced && (!_rule.LooksAtTopOfDrawPile || _seenCards.Count == 0))
                {
                    _choice.PickAllCandidates();
                }
                else
                {
                    string _prompt = string.Format(CultureInfo.InvariantCulture, PromptFormat, DescriptionValues);
                    IEnumerator _routine = _context.CombatManager.ChooseCards(_choice, m_pile, _prompt);

                    while (_routine.MoveNext())
                        yield return _routine.Current;
                }

                _selected = _choice.Picks.ToList();
            }
            else
            {
                _selected = _rule.PickWithoutPlayer(_candidates, _context.CombatManager.Deck.Random);
            }

            _context.Resolution.LastSelectedCardCount = _selected.Count;
            ApplyToSelected(_selected, _context.CombatManager.Deck);
        }

        protected virtual bool CanSelect(CardInstance _card)
        {
            return true;
        }

        protected abstract void ApplyToSelected(List<CardInstance> _cards, CombatDeck _deck);

        private IEnumerable<CardInstance> SortForDisplay(List<CardInstance> _cards)
        {
            if (m_pile != CardPileType.DrawPile || m_lookedAtCount > 0)
                return _cards;

            return CombatDeck.SortToHideOrder(_cards);
        }
    }
}

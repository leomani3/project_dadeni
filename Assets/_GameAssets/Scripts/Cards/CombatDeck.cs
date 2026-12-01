using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Utils;

namespace Deckbuilder.Cards
{
    [Serializable]
    public class CombatDeck
    {
        public event Action onDiscardReshuffledIntoDraw;
        public event Action<CardInstance> onCardChanged;

        [SerializeField, Min(0)] private int m_cardsDrawnPerTurn = 5;
        [SerializeField, Min(1)] private int m_maxHandSize = 10;

        private readonly HashSet<CardInstance> m_cardsBeingPlayed = new();
        private readonly List<CardType> m_typesPlayedThisTurn = new();
        private RandomStream m_random;

        public CardPile DrawPile { get; } = new CardPile("Draw");
        public CardPile Hand { get; } = new CardPile("Hand");
        public CardPile DiscardPile { get; } = new CardPile("Discard");
        public CardPile ExhaustPile { get; } = new CardPile("Exhaust");

        public IReadOnlyList<CardType> TypesPlayedThisTurn => m_typesPlayedThisTurn;
        public RandomStream Random => m_random;
        public bool IsHandFull => Hand.Count >= m_maxHandSize;

        public void StartCombat(IEnumerable<CardInstance> _deck, RandomStream _random)
        {
            m_random = _random;
            ClearAllPiles();

            foreach (CardInstance _card in _deck)
                DrawPile.AddToBottom(_card.CreateCopy());

            DrawPile.Shuffle(m_random);
        }

        public void EndCombat()
        {
            ClearAllPiles();
            m_random = null;
        }

        public int DrawTurnHand()
        {
            return Draw(m_cardsDrawnPerTurn);
        }

        public int Draw(int _count)
        {
            int _drawnCount = 0;
            while (_drawnCount < _count && TryDraw(out CardInstance _card))
                _drawnCount++;

            return _drawnCount;
        }

        public bool TryDraw(out CardInstance _card)
        {
            if (DrawPile.IsEmpty)
                ReshuffleDiscardIntoDraw();

            if (!DrawPile.TryTakeTop(out _card))
                return false;

            ReceiveDrawnCard(_card);
            return true;
        }

        public bool TryDrawFirst(Predicate<CardInstance> _match, out CardInstance _card)
        {
            if (!DrawPile.TryTakeFirst(_match, out _card))
                return false;

            ReceiveDrawnCard(_card);
            return true;
        }

        public int DrawNext(CardTypeFilter _filter, int _count)
        {
            if (_filter == CardTypeFilter.Any)
                return Draw(_count);

            bool Matches(CardInstance _candidate) => CardSelectionRule.Matches(_filter, _candidate.Type);

            int _drawnCount = 0;
            while (_drawnCount < _count)
            {
                if (TryDrawFirst(Matches, out CardInstance _card))
                {
                    _drawnCount++;
                    continue;
                }

                if (!DiscardPile.TryFindFirst(_candidate => Matches(_candidate) && !IsBeingPlayed(_candidate), out _card))
                    break;

                ReshuffleDiscardIntoDraw();
            }

            return _drawnCount;
        }

        public void Play(CardInstance _card)
        {
            if (!Hand.Remove(_card))
                throw new InvalidOperationException($"{_card} cannot be played because it is not in the hand.");

            m_cardsBeingPlayed.Add(_card);
            _card.IsRetainedThisTurn = false;
            _card.CostModifiers.RemoveAllLasting(CardChangeDuration.UntilPlayed);

            if (_card.Exhausts)
                ExhaustPile.AddToBottom(_card);
            else
                DiscardPile.AddToBottom(_card);
        }

        public void CountAsPlayed(CardInstance _card)
        {
            m_typesPlayedThisTurn.Add(_card.Type);
        }

        public void FinishPlaying(CardInstance _card)
        {
            m_cardsBeingPlayed.Remove(_card);
        }

        public bool IsBeingPlayed(CardInstance _card)
        {
            return m_cardsBeingPlayed.Contains(_card);
        }

        public void EndTurn()
        {
            m_typesPlayedThisTurn.Clear();

            foreach (CardInstance _card in Hand.FindAll(_card => !_card.IsRetainedThisTurn))
                MoveCard(_card, CardDestination.DiscardPile);

            foreach (CardPile _pile in EnumeratePiles())
            {
                foreach (CardInstance _card in _pile.Cards)
                {
                    bool _hasChanged = _card.CostModifiers.RemoveAllLasting(CardChangeDuration.ThisTurn) | _card.IsRetainedThisTurn;
                    _card.IsRetainedThisTurn = false;

                    if (_hasChanged && _pile == Hand)
                        NotifyCardChanged(_card);
                }
            }
        }

        public CardPile GetPile(CardPileType _pile)
        {
            switch (_pile)
            {
                case CardPileType.Hand:
                    return Hand;

                case CardPileType.DrawPile:
                    return DrawPile;

                case CardPileType.DiscardPile:
                    return DiscardPile;

                case CardPileType.ExhaustPile:
                    return ExhaustPile;

                default:
                    throw new ArgumentOutOfRangeException(nameof(_pile), _pile, "This pile is not part of the combat deck.");
            }
        }

        public List<CardInstance> GetCardsForDisplay(CardPileType _pile)
        {
            if (_pile == CardPileType.DrawPile)
                return SortToHideOrder(DrawPile.Cards);

            List<CardInstance> _cards = GetPile(_pile).Cards.ToList();

            if (_pile != CardPileType.Hand)
                _cards.Reverse();

            return _cards;
        }

        public static List<CardInstance> SortToHideOrder(IEnumerable<CardInstance> _cards)
        {
            return _cards.OrderBy(_card => _card.Type).ThenBy(_card => _card.Title, StringComparer.Ordinal).ThenBy(_card => _card.IsUpgraded).ToList();
        }

        public List<CardInstance> GetSelectableCardsTopFirst(CardPileType _pile)
        {
            List<CardInstance> _cards = GetPile(_pile).FindAll(_card => !IsBeingPlayed(_card));

            if (_pile == CardPileType.DiscardPile || _pile == CardPileType.ExhaustPile)
                _cards.Reverse();

            return _cards;
        }

        public void MoveCards(IReadOnlyList<CardInstance> _cards, CardDestination _destination)
        {
            for (int _i = 0; _i < _cards.Count; _i++)
                MoveCard(_cards[_destination == CardDestination.TopOfDrawPile ? _cards.Count - 1 - _i : _i], _destination);

            if (_destination == CardDestination.ShuffledIntoDrawPile && _cards.Count > 0)
                DrawPile.Shuffle(m_random);
        }

        public void AddNewCards(IReadOnlyList<CardInstance> _cards, CardDestination _destination)
        {
            foreach (CardInstance _card in _cards)
                Place(_card, _destination);

            if (_destination == CardDestination.ShuffledIntoDrawPile && _cards.Count > 0)
                DrawPile.Shuffle(m_random);
        }

        public void Replace(CardInstance _card, CardInstance _replacement)
        {
            CardPile _pile = GetPileContaining(_card);
            int _index = _pile.IndexOf(_card);

            _pile.RemoveAt(_index);
            _pile.Insert(_replacement, _index);
        }

        public void NotifyCardChanged(CardInstance _card)
        {
            onCardChanged?.Invoke(_card);
        }

        public CardPile GetPileContaining(CardInstance _card)
        {
            foreach (CardPile _pile in EnumeratePiles())
            {
                if (_pile.Contains(_card))
                    return _pile;
            }

            throw new InvalidOperationException($"{_card} is in none of the combat piles.");
        }

        public void ReshuffleDiscardIntoDraw()
        {
            List<CardInstance> _cards = DiscardPile.FindAll(_card => !IsBeingPlayed(_card));

            if (_cards.Count == 0)
                return;

            foreach (CardInstance _card in _cards)
            {
                DiscardPile.Remove(_card);
                DrawPile.AddToBottom(_card);
            }

            DrawPile.Shuffle(m_random);
            onDiscardReshuffledIntoDraw?.Invoke();
        }

        private void ReceiveDrawnCard(CardInstance _card)
        {
            if (IsHandFull)
                DiscardPile.AddToBottom(_card);
            else
                Hand.AddToBottom(_card);
        }

        private void MoveCard(CardInstance _card, CardDestination _destination)
        {
            CardPile _pile = GetPileContaining(_card);

            if (_destination == CardDestination.Hand && (_pile == Hand || (IsHandFull && _pile == DiscardPile)))
                return;

            _pile.Remove(_card);

            if (_pile == Hand)
                _card.IsRetainedThisTurn = false;

            Place(_card, _destination);
        }

        private void Place(CardInstance _card, CardDestination _destination)
        {
            switch (_destination)
            {
                case CardDestination.Hand:
                    ReceiveDrawnCard(_card);
                    break;

                case CardDestination.TopOfDrawPile:
                    DrawPile.AddToTop(_card);
                    break;

                case CardDestination.BottomOfDrawPile:
                case CardDestination.ShuffledIntoDrawPile:
                    DrawPile.AddToBottom(_card);
                    break;

                case CardDestination.DiscardPile:
                    DiscardPile.AddToBottom(_card);
                    break;

                case CardDestination.ExhaustPile:
                    ExhaustPile.AddToBottom(_card);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(_destination), _destination, "Cards cannot be placed there.");
            }
        }

        private IEnumerable<CardPile> EnumeratePiles()
        {
            yield return DrawPile;
            yield return Hand;
            yield return DiscardPile;
            yield return ExhaustPile;
        }

        private void ClearAllPiles()
        {
            m_cardsBeingPlayed.Clear();
            m_typesPlayedThisTurn.Clear();

            foreach (CardPile _pile in EnumeratePiles())
                _pile.Clear();
        }
    }
}

using System;
using System.Collections.Generic;
using Utils;

namespace Deckbuilder.Cards
{
    public readonly struct CardSelectionRule
    {
        public readonly CardPileType Pile;
        public readonly CardSelectionMode Mode;
        public readonly CardCountMode CountMode;
        public readonly int Count;
        public readonly int LookedAtCount;
        public readonly CardTypeFilter TypeFilter;

        public bool IsPlayerChoice => Mode == CardSelectionMode.PlayerChoice;
        public bool LooksAtTopOfDrawPile => IsPlayerChoice && Pile == CardPileType.DrawPile && LookedAtCount > 0;

        public CardSelectionRule(CardPileType _pile, CardSelectionMode _mode, CardCountMode _countMode, int _count, int _lookedAtCount, CardTypeFilter _typeFilter)
        {
            Pile = _pile;
            Mode = _mode;
            CountMode = _countMode;
            Count = _count;
            LookedAtCount = _lookedAtCount;
            TypeFilter = _typeFilter;
        }

        public static bool Matches(CardTypeFilter _filter, CardType _type)
        {
            switch (_filter)
            {
                case CardTypeFilter.Any:
                    return true;

                case CardTypeFilter.Attack:
                    return _type == CardType.Attack;

                case CardTypeFilter.Skill:
                    return _type == CardType.Skill;

                case CardTypeFilter.Power:
                    return _type == CardType.Power;

                default:
                    throw new ArgumentOutOfRangeException(nameof(_filter), _filter, "This card type filter matches no card type.");
            }
        }

        public List<TCard> PickWithoutPlayer<TCard>(IReadOnlyList<TCard> _candidatesTopFirst, RandomStream _random)
        {
            List<TCard> _picked = new List<TCard>(_candidatesTopFirst);

            switch (Mode)
            {
                case CardSelectionMode.All:
                    return _picked;

                case CardSelectionMode.Random:
                    _random.Shuffle(_picked);
                    break;

                case CardSelectionMode.Bottom:
                    _picked.Reverse();
                    break;

                case CardSelectionMode.Top:
                    break;

                default:
                    throw new InvalidOperationException($"{Mode} needs the player.");
            }

            if (_picked.Count > Count)
                _picked.RemoveRange(Count, _picked.Count - Count);

            return _picked;
        }
    }
}

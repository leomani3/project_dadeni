using System;

namespace Deckbuilder.Cards
{
    public static class CardWording
    {
        public static string GetNoun(CardTypeFilter _filter, int _count)
        {
            string _noun = _count == 1 ? "card" : "cards";
            return _filter == CardTypeFilter.Any ? _noun : $"{_filter} {_noun}";
        }

        public static string GetNoun(CardSelectionRule _rule)
        {
            bool _isPlural = _rule.Mode == CardSelectionMode.All || (_rule.IsPlayerChoice && _rule.CountMode == CardCountMode.AnyNumber);
            return GetNoun(_rule.TypeFilter, _isPlural ? 0 : _rule.Count);
        }

        public static string GetDrawFormat(CardTypeFilter _filter, int _count, bool _drawsThatMany)
        {
            if (_drawsThatMany)
                return "Draw that many {1}";

            if (_filter == CardTypeFilter.Any)
                return "Draw {0} {1}";

            return _count == 1 ? "Draw the next {1}" : "Draw the next {0} {1}";
        }

        public static string GetMoveFormat(CardSelectionRule _rule, CardDestination _destination)
        {
            bool _isWholePile = _rule.Mode == CardSelectionMode.All && _rule.TypeFilter == CardTypeFilter.Any;

            if (_isWholePile && _rule.Pile == CardPileType.DrawPile && _destination == CardDestination.ShuffledIntoDrawPile)
                return "Shuffle your draw pile";

            string _verb = GetMoveVerb(_rule, _destination, out string _suffix);

            if (_isWholePile)
                return $"{_verb} {GetPileName(_rule.Pile)}{_suffix}";

            bool _isPileImplied = _rule.Pile == CardPileType.Hand && _destination == CardDestination.DiscardPile;
            return GetSelectionFormat(_rule, _verb, _suffix, _isPileImplied);
        }

        public static string GetMovePromptFormat(CardSelectionRule _rule, CardDestination _destination)
        {
            string _verb = GetMoveVerb(_rule, _destination, out string _suffix);
            return GetPromptFormat(_rule, _verb, _suffix);
        }

        public static string GetPromptFormat(CardSelectionRule _rule, string _verb, string _suffix)
        {
            return $"Choose {GetQuantity(_rule)} {{1}} to {LowerFirst(_verb)}{_suffix}";
        }

        public static string GetSelectionFormat(CardSelectionRule _rule, string _verb, string _suffix, bool _isPileImplied = false)
        {
            string _pile = GetPileName(_rule.Pile);

            if (_rule.LooksAtTopOfDrawPile)
                return $"Look at the top {{2}} {(_rule.LookedAtCount == 1 ? "card" : "cards")} of {_pile} and {LowerFirst(_verb)} {GetQuantity(_rule)} {{1}} among them{_suffix}";

            switch (_rule.Mode)
            {
                case CardSelectionMode.PlayerChoice:
                case CardSelectionMode.Random:
                    return $"{_verb} {GetQuantity(_rule)} {{1}}{(_isPileImplied ? string.Empty : " from " + _pile)}{_suffix}";

                case CardSelectionMode.Top:
                case CardSelectionMode.Bottom:
                    return $"{_verb} the {GetEndName(_rule)} {(_rule.Count == 1 ? string.Empty : "{0} ")}{{1}} of {_pile}{_suffix}";

                case CardSelectionMode.All:
                    return $"{_verb} all {{1}} in {_pile}{_suffix}";

                default:
                    throw new ArgumentOutOfRangeException(nameof(_rule), _rule.Mode, "This selection mode has no wording.");
            }
        }

        public static string GetCreationVerb(CardDestination _destination, out string _suffix)
        {
            switch (_destination)
            {
                case CardDestination.Hand:
                    _suffix = " to your hand";
                    return "Add";

                case CardDestination.DiscardPile:
                    _suffix = " to your discard pile";
                    return "Add";

                case CardDestination.ExhaustPile:
                    _suffix = " to your exhaust pile";
                    return "Add";

                default:
                    return GetDrawPileVerb(_destination, out _suffix);
            }
        }

        public static string GetDurationSuffix(CardChangeDuration _duration)
        {
            switch (_duration)
            {
                case CardChangeDuration.ThisTurn:
                    return " this turn";

                case CardChangeDuration.UntilPlayed:
                    return " until played";

                case CardChangeDuration.ThisCombat:
                    return " this combat";

                default:
                    throw new ArgumentOutOfRangeException(nameof(_duration), _duration, "This duration has no wording.");
            }
        }

        public static string GetPileName(CardPileType _pile)
        {
            switch (_pile)
            {
                case CardPileType.Hand:
                    return "your hand";

                case CardPileType.DrawPile:
                    return "your draw pile";

                case CardPileType.DiscardPile:
                    return "your discard pile";

                case CardPileType.ExhaustPile:
                    return "your exhaust pile";

                default:
                    throw new ArgumentOutOfRangeException(nameof(_pile), _pile, "This pile has no wording.");
            }
        }

        private static string GetQuantity(CardSelectionRule _rule)
        {
            if (_rule.Mode == CardSelectionMode.Random)
                return "{0} random";

            switch (_rule.CountMode)
            {
                case CardCountMode.Exactly:
                    return "{0}";

                case CardCountMode.UpTo:
                    return "up to {0}";

                case CardCountMode.AnyNumber:
                    return "any number of";

                default:
                    throw new ArgumentOutOfRangeException(nameof(_rule), _rule.CountMode, "This count mode has no wording.");
            }
        }

        private static string GetMoveVerb(CardSelectionRule _rule, CardDestination _destination, out string _suffix)
        {
            _suffix = string.Empty;

            switch (_destination)
            {
                case CardDestination.DiscardPile:
                    return "Discard";

                case CardDestination.ExhaustPile:
                    return "Exhaust";

                case CardDestination.Hand:
                    bool _isDraw = _rule.Pile == CardPileType.DrawPile || _rule.Pile == CardPileType.DiscardPile;

                    if (_isDraw && !_rule.IsPlayerChoice && _rule.Mode != CardSelectionMode.All)
                        return "Draw";

                    _suffix = " into your hand";
                    return "Put";

                default:
                    return GetDrawPileVerb(_destination, out _suffix);
            }
        }

        private static string GetDrawPileVerb(CardDestination _destination, out string _suffix)
        {
            switch (_destination)
            {
                case CardDestination.TopOfDrawPile:
                    _suffix = " on top of your draw pile";
                    return "Put";

                case CardDestination.BottomOfDrawPile:
                    _suffix = " on the bottom of your draw pile";
                    return "Put";

                case CardDestination.ShuffledIntoDrawPile:
                    _suffix = " into your draw pile";
                    return "Shuffle";

                default:
                    throw new ArgumentOutOfRangeException(nameof(_destination), _destination, "This destination has no wording.");
            }
        }

        private static string GetEndName(CardSelectionRule _rule)
        {
            bool _isTop = _rule.Mode == CardSelectionMode.Top;

            if (_rule.Pile == CardPileType.Hand)
                return _isTop ? "leftmost" : "rightmost";

            return _isTop ? "top" : "bottom";
        }

        private static string LowerFirst(string _text)
        {
            return char.ToLowerInvariant(_text[0]) + _text.Substring(1);
        }
    }
}

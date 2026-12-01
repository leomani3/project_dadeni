using System;
using System.Globalization;

namespace Deckbuilder.Cards
{
    public enum ConditionSubject
    {
        Caster = 0,
        Target = 1
    }

    public static class ConditionWording
    {
        public static string GetPrefix(string _clause)
        {
            return $"If {_clause}, ";
        }

        public static string GetAmountClause(ConditionSubject _subject, string _noun, NumberComparison _comparison, int _amount)
        {
            string _owner = _subject == ConditionSubject.Caster ? "you have" : "the target has";

            if (_comparison == NumberComparison.AtLeast && _amount == 1)
                return $"{_owner} {_noun}";

            return $"{_owner} {GetQuantity(_comparison, _amount)} {_noun}";
        }

        public static string GetHealthClause(ConditionSubject _subject, NumberComparison _comparison, int _percent)
        {
            string _owner = _subject == ConditionSubject.Caster ? "you are" : "the target is";

            if (_percent == 100 && _comparison != NumberComparison.AtMost)
                return $"{_owner} at full health";

            switch (_comparison)
            {
                case NumberComparison.AtLeast:
                    return $"{_owner} at or above {_percent}% health";

                case NumberComparison.AtMost:
                    return $"{_owner} at or below {_percent}% health";

                case NumberComparison.Exactly:
                    return $"{_owner} at exactly {_percent}% health";

                default:
                    throw new ArgumentOutOfRangeException(nameof(_comparison), _comparison, "This comparison has no wording.");
            }
        }

        public static string GetPileClause(CardPileType _pile, CardTypeFilter _filter, NumberComparison _comparison, int _count)
        {
            string _pileName = CardWording.GetPileName(_pile);

            if (_filter == CardTypeFilter.Any && _comparison == NumberComparison.Exactly && _count == 0)
                return $"{_pileName} is empty";

            return $"{_pileName} has {GetQuantity(_comparison, _count)} {CardWording.GetNoun(_filter, _count)}";
        }

        public static string GetPlayedClause(CardTypeFilter _filter, NumberComparison _comparison, int _count)
        {
            string _noun = CardWording.GetNoun(_filter, _count);

            if (_comparison == NumberComparison.Exactly && _count == 0)
                return $"you have not played any {_noun} yet this turn";

            return $"you have already played {GetQuantity(_comparison, _count)} {_noun} this turn";
        }

        public static string GetKillClause()
        {
            return "this kills the target";
        }

        private static string GetQuantity(NumberComparison _comparison, int _amount)
        {
            string _number = _amount.ToString(CultureInfo.InvariantCulture);

            switch (_comparison)
            {
                case NumberComparison.AtLeast:
                    return "at least " + _number;

                case NumberComparison.AtMost:
                    return "at most " + _number;

                case NumberComparison.Exactly:
                    return _amount == 0 ? "no" : "exactly " + _number;

                default:
                    throw new ArgumentOutOfRangeException(nameof(_comparison), _comparison, "This comparison has no wording.");
            }
        }
    }
}

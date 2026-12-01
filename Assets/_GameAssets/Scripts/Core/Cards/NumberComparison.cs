using System;

namespace Deckbuilder.Cards
{
    public enum NumberComparison
    {
        AtLeast = 0,
        AtMost = 1,
        Exactly = 2
    }

    public static class NumberComparisonExtensions
    {
        public static bool IsMet(this NumberComparison _comparison, float _number, float _threshold)
        {
            switch (_comparison)
            {
                case NumberComparison.AtLeast:
                    return _number >= _threshold;

                case NumberComparison.AtMost:
                    return _number <= _threshold;

                case NumberComparison.Exactly:
                    return _number == _threshold;

                default:
                    throw new ArgumentOutOfRangeException(nameof(_comparison), _comparison, "This comparison checks nothing.");
            }
        }
    }
}

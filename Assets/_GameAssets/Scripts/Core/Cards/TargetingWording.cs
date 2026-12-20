using System;
using Deckbuilder.Grid;

namespace Deckbuilder.Cards
{
    public static class TargetingWording
    {
        public static string GetRange(int _min, int _max)
        {
            return _min == _max ? _max.ToString() : $"{_min}-{_max}";
        }

        public static string GetRangeSentence(GridShape _shape, int _min, int _max, bool _requiresLineOfSight)
        {
            string _distance = _min == _max ? _max.ToString() : $"{_min} to {_max}";
            string _pattern = _shape == GridShape.Square ? ", in a square" : string.Empty;
            string _sight = _requiresLineOfSight ? " Needs line of sight." : string.Empty;
            return $"Targets a cell {_distance} away{_pattern}.{_sight}";
        }

        public static string GetEffectSentence(GridShape _shape, int _min, int _max)
        {
            string _area = _shape switch
            {
                GridShape.Cross => $"a cross reaching {_max} {GetCellNoun(_max)} away",
                GridShape.Diamond => $"every cell up to {_max} away",
                GridShape.Square => $"a square reaching {_max} {GetCellNoun(_max)} away",
                _ => throw new ArgumentOutOfRangeException(nameof(_shape), _shape, "This shape hits a single cell.")
            };

            string _hole = _min switch
            {
                0 => string.Empty,
                1 => ", except the center",
                _ => $", except cells closer than {_min}"
            };

            return $"Hits {_area}{_hole}.";
        }

        private static string GetCellNoun(int _count)
        {
            return _count == 1 ? "cell" : "cells";
        }
    }
}

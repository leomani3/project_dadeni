using UnityEngine;

namespace Deckbuilder.Cards
{
    public static class CardArrangement
    {
        private const float FIT_TOLERANCE = 0.001f;

        public static float GetRowWidth(int _count, float _cardWidth, float _spacing)
        {
            return _count <= 0 ? 0f : _count * _cardWidth + (_count - 1) * _spacing;
        }

        public static bool FitsInRow(int _count, float _cardWidth, float _spacing, float _availableWidth)
        {
            return GetRowWidth(_count, _cardWidth, _spacing) <= _availableWidth + FIT_TOLERANCE;
        }

        public static Vector2 GetRowPosition(int _index, int _count, float _cardWidth, float _spacing, float _availableWidth)
        {
            float _step = _cardWidth + _spacing;

            if (_count > 1 && !FitsInRow(_count, _cardWidth, _spacing, _availableWidth))
                _step = Mathf.Max(0f, (_availableWidth - _cardWidth) / (_count - 1));

            return new Vector2((_index - (_count - 1) * 0.5f) * _step, 0f);
        }

        public static int GetColumnCount(int _count, float _cardWidth, float _spacing, float _availableWidth, int _maxColumns)
        {
            int _columns = Mathf.FloorToInt((_availableWidth + _spacing + FIT_TOLERANCE) / (_cardWidth + _spacing));
            return Mathf.Clamp(Mathf.Min(_columns, _count), 1, Mathf.Max(1, _maxColumns));
        }

        public static int GetRowCount(int _count, int _columns)
        {
            return (_count + _columns - 1) / _columns;
        }

        public static float GetGridHeight(int _rows, float _cardHeight, float _spacing)
        {
            return _rows <= 0 ? 0f : _rows * _cardHeight + (_rows - 1) * _spacing;
        }

        public static Vector2 GetGridPosition(int _index, int _count, int _columns, Vector2 _cardSize, Vector2 _spacing, bool _centersLastRow)
        {
            int _rows = GetRowCount(_count, _columns);
            int _row = _index / _columns;
            int _cardsInRow = _centersLastRow ? Mathf.Min(_columns, _count - _row * _columns) : _columns;

            return new Vector2(
                (_index % _columns - (_cardsInRow - 1) * 0.5f) * (_cardSize.x + _spacing.x),
                ((_rows - 1) * 0.5f - _row) * (_cardSize.y + _spacing.y));
        }
    }
}

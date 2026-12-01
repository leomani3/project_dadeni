using Deckbuilder.Cards;
using UnityEngine;

namespace Deckbuilder.UI
{
    public class HorizontalCardLayout : CardLayout
    {
        public bool FitsWithoutOverlap(int _count)
        {
            return CardArrangement.FitsInRow(_count, ScaledCardSize.x, Spacing.x, Area.rect.width);
        }

        protected override Vector2 GetPosition(int _index, int _count)
        {
            return CardArrangement.GetRowPosition(_index, _count, ScaledCardSize.x, Spacing.x, Area.rect.width);
        }
    }
}

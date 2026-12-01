using Deckbuilder.Cards;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

namespace Deckbuilder.UI
{
    public class GridCardLayout : CardLayout
    {
        [SerializeField, Required] private ScrollRect m_scroll;
        [SerializeField] private Vector2 m_padding = new Vector2(40f, 40f);
        [SerializeField, Min(1)] private int m_maxColumns = 6;
        [SerializeField] private bool m_centersLastRow;

        protected override Vector2 GetPosition(int _index, int _count)
        {
            return CardArrangement.GetGridPosition(_index, _count, GetColumnCount(_count), ScaledCardSize, Spacing, m_centersLastRow);
        }

        protected override void FitContent(int _count)
        {
            Content.sizeDelta = new Vector2(Content.sizeDelta.x, Mathf.Max(GetPaddedGridHeight(_count), Area.rect.height));
        }

        protected override void ResetScroll()
        {
            m_scroll.velocity = Vector2.zero;
            Content.anchoredPosition = new Vector2(Content.anchoredPosition.x, 0f);
        }

        protected override Vector2 GetGizmoOffset(int _count)
        {
            return new Vector2(0f, Mathf.Min(0f, (Area.rect.height - GetPaddedGridHeight(_count)) * 0.5f));
        }

        private int GetColumnCount(int _count)
        {
            return CardArrangement.GetColumnCount(m_centersLastRow ? _count : int.MaxValue, ScaledCardSize.x, Spacing.x, Area.rect.width - m_padding.x * 2f, m_maxColumns);
        }

        private float GetPaddedGridHeight(int _count)
        {
            int _rows = CardArrangement.GetRowCount(_count, GetColumnCount(_count));
            return CardArrangement.GetGridHeight(_rows, ScaledCardSize.y, Spacing.y) + m_padding.y * 2f;
        }
    }
}

using System.Collections.Generic;
using Deckbuilder.Text;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.UI
{
    public class CardTooltip : TooltipSource
    {
        [SerializeField, Required] private AccentText m_descriptionText;
        [SerializeField, Required] private RectTransform m_bounds;

        private readonly Vector3[] m_corners = new Vector3[4];

        public override void CollectTooltips(List<TooltipContent> _tooltips)
        {
            m_descriptionText.CollectTooltips(_tooltips);
        }

        public override Rect GetScreenRect()
        {
            m_bounds.GetWorldCorners(m_corners);
            Vector2 _min = m_corners[0];
            Vector2 _max = m_corners[0];

            foreach (Vector3 _corner in m_corners)
            {
                _min = Vector2.Min(_min, _corner);
                _max = Vector2.Max(_max, _corner);
            }

            return Rect.MinMaxRect(_min.x, _min.y, _max.x, _max.y);
        }
    }
}

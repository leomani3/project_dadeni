using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.UI
{
    [RequireComponent(typeof(RectTransform))]
    public class UITooltip : HoverTooltipSource
    {
        [SerializeField, Required] private RectTransform m_rectTransform;
        [SerializeField] private List<TooltipContent> m_tooltips = new List<TooltipContent>();

        private readonly Vector3[] m_corners = new Vector3[4];

        private void Reset()
        {
            m_rectTransform = (RectTransform)transform;
        }

        public void SetTooltips(IEnumerable<TooltipContent> _tooltips)
        {
            m_tooltips.Clear();
            m_tooltips.AddRange(_tooltips);
        }

        public override void CollectTooltips(List<TooltipContent> _tooltips)
        {
            _tooltips.AddRange(m_tooltips);
        }

        public override Rect GetScreenRect()
        {
            m_rectTransform.GetWorldCorners(m_corners);
            return Rect.MinMaxRect(m_corners[0].x, m_corners[0].y, m_corners[2].x, m_corners[2].y);
        }
    }
}

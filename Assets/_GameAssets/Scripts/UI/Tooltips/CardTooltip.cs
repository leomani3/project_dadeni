using System.Collections.Generic;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Text;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.UI
{
    public class CardTooltip : TooltipSource
    {
        [SerializeField, Required] private Card m_card;
        [SerializeField, Required] private AccentText m_descriptionText;
        [SerializeField, Required] private RectTransform m_bounds;
        [SerializeField, Min(0f)] private float m_boundsHorizontalInset = 10f;

        private readonly Vector3[] m_corners = new Vector3[4];

        private void Reset()
        {
            m_card = GetComponent<Card>();
        }

        public override void CollectTooltips(List<TooltipContent> _tooltips)
        {
            if (m_card.TargetingLine.TryGetHoveredTooltip(out TooltipContent _info))
            {
                _tooltips.Add(_info);
                return;
            }

            CollectReferencedCards(m_card.DisplayedCard.Actions, _tooltips);
            m_descriptionText.CollectTooltips(_tooltips);
        }

        private void CollectReferencedCards(IReadOnlyList<CardAction> _actions, List<TooltipContent> _tooltips)
        {
            foreach (CardAction _action in _actions)
            {
                CollectReferencedCards(_action.NestedActions, _tooltips);

                if (!_action.TryGetReferencedCard(out CardInstance _referencedCard))
                    continue;

                TooltipContent _content = new TooltipContent(_referencedCard, m_card.AmountsCaster);

                if (!_tooltips.Contains(_content))
                    _tooltips.Add(_content);
            }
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

            float _inset = m_boundsHorizontalInset * m_bounds.lossyScale.x;
            return Rect.MinMaxRect(_min.x + _inset, _min.y, _max.x - _inset, _max.y);
        }
    }
}

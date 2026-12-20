using System;
using System.Collections.Generic;
using Deckbuilder.Cards;
using Lean.Pool;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.UI
{
    public abstract class CardLayout : MonoBehaviour
    {
        public event Action<Card> onCardClicked;
        public event Action<Card, bool> onCardHoverChanged;

        [SerializeField, Required] private Card m_cardPrefab;
        [SerializeField, Required] private RectTransform m_area;
        [SerializeField, Required] private RectTransform m_content;
        [SerializeField] private Vector2 m_cardSize = new Vector2(260f, 370f);
        [SerializeField, Min(0.01f)] private float m_cardScale = 1f;
        [SerializeField] private Vector2 m_spacing = new Vector2(35f, 50f);
        [SerializeField, Min(0f)] private float m_hoverScale = 1.08f;
        [SerializeField, Min(0f)] private float m_emphasisScale = 1.08f;
        [SerializeField, Min(0f)] private float m_moveDuration = 0.12f;
        [SerializeField, Min(0), Tooltip("Number of cards outlined in the Scene view while this object is selected.")] private int m_gizmoCardCount = 8;

        private readonly List<Card> m_cards = new List<Card>();
        private readonly HashSet<Card> m_emphasizedCards = new HashSet<Card>();
        private Card m_hoveredCard;
        private bool m_isDirty;

        public IReadOnlyList<Card> Cards => m_cards;
        public float CardScale => m_cardScale;

        protected RectTransform Area => m_area;
        protected RectTransform Content => m_content;
        protected Vector2 ScaledCardSize => m_cardSize * m_cardScale;
        protected Vector2 Spacing => m_spacing;

        public void Show(IEnumerable<CardInstance> _cards)
        {
            Clear();

            foreach (CardInstance _card in _cards)
                Spawn(_card);

            ResetScroll();
            LayOut(true);
        }

        public Card Add(CardInstance _card)
        {
            Card _view = Spawn(_card);
            FitContent(m_cards.Count);
            _view.SnapTo(GetPosition(m_cards.Count - 1, m_cards.Count), 0f, 0f);
            LayOut(false);

            return _view;
        }

        public void Remove(Card _view)
        {
            if (!m_cards.Remove(_view))
                throw new InvalidOperationException($"{_view.name} is not in {name}.");

            Despawn(_view);
            LayOut(false);
        }

        public void Clear()
        {
            foreach (Card _view in m_cards)
                Despawn(_view);

            m_cards.Clear();
            m_emphasizedCards.Clear();
            m_hoveredCard = null;
        }

        public void SetEmphasized(Card _view, bool _isEmphasized)
        {
            bool _hasChanged = _isEmphasized ? m_emphasizedCards.Add(_view) : m_emphasizedCards.Remove(_view);

            if (_hasChanged)
                LayOut(false);
        }

        public Vector3 GetWorldPosition(int _index, int _count)
        {
            Vector2 _position = GetPosition(_index, _count) + m_content.rect.center;
            return m_content.TransformPoint(_position);
        }

        protected abstract Vector2 GetPosition(int _index, int _count);

        protected virtual void FitContent(int _count)
        {
        }

        protected virtual void ResetScroll()
        {
        }

        private void OnEnable()
        {
            m_isDirty = true;
        }

        private void OnDisable()
        {
            m_hoveredCard = null;
        }

        private void OnRectTransformDimensionsChange()
        {
            m_isDirty = true;
        }

        private void LateUpdate()
        {
            if (!m_isDirty)
                return;

            LayOut(true);
        }

        private Card Spawn(CardInstance _card)
        {
            Card _view = LeanPool.Spawn(m_cardPrefab, m_content);
            _view.Initialize(_card, false);
            _view.SetForm(CardForm.Full, 0f);
            _view.SetFaceUp(true);
            _view.SetBlocksRaycasts(true);
            _view.SetPlayable(false);
            _view.SetAffordable(true);
            _view.SetSelectable(true);
            _view.onClicked += HandleCardClicked;
            _view.onHoverChanged += HandleCardHoverChanged;
            m_cards.Add(_view);

            return _view;
        }

        private void Despawn(Card _view)
        {
            m_emphasizedCards.Remove(_view);

            if (m_hoveredCard == _view)
                m_hoveredCard = null;

            _view.onClicked -= HandleCardClicked;
            _view.onHoverChanged -= HandleCardHoverChanged;
            _view.Tooltip.HideTooltips();
            LeanPool.Despawn(_view);
        }

        private void LayOut(bool _isInstant)
        {
            m_isDirty = false;
            FitContent(m_cards.Count);

            for (int _i = 0; _i < m_cards.Count; _i++)
            {
                Card _view = m_cards[_i];
                Vector2 _position = GetPosition(_i, m_cards.Count);

                _view.RectTransform.SetSiblingIndex(_i);

                if (_isInstant)
                    _view.SnapTo(_position, 0f, GetScale(_view));
                else
                    _view.MoveTo(_position, 0f, GetScale(_view), m_moveDuration);
            }

            if (m_hoveredCard != null)
                m_hoveredCard.RectTransform.SetAsLastSibling();
        }

        private float GetScale(Card _view)
        {
            if (_view == m_hoveredCard)
                return m_cardScale * m_hoverScale;

            return m_emphasizedCards.Contains(_view) ? m_cardScale * m_emphasisScale : m_cardScale;
        }

        private void HandleCardClicked(Card _view)
        {
            onCardClicked?.Invoke(_view);
        }

        private void HandleCardHoverChanged(Card _view, bool _isHovered)
        {
            if (!_isHovered && m_hoveredCard != _view)
                return;

            if (m_hoveredCard != null)
                m_hoveredCard.Tooltip.HideTooltips();

            m_hoveredCard = _isHovered ? _view : null;

            if (m_hoveredCard != null)
                m_hoveredCard.Tooltip.ShowTooltips();

            LayOut(false);
            onCardHoverChanged?.Invoke(_view, _isHovered);
        }

        private void OnDrawGizmosSelected()
        {
            if (m_content == null || m_area == null || Application.isPlaying)
                return;

            Gizmos.matrix = m_area.localToWorldMatrix;
            Gizmos.color = new Color(1f, 1f, 1f, 0.35f);
            Gizmos.DrawWireCube(m_area.rect.center, m_area.rect.size);
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);

            for (int _i = 0; _i < m_gizmoCardCount; _i++)
                Gizmos.DrawWireCube(m_area.rect.center + GetGizmoOffset(m_gizmoCardCount) + GetPosition(_i, m_gizmoCardCount), ScaledCardSize);
        }

        protected virtual Vector2 GetGizmoOffset(int _count)
        {
            return Vector2.zero;
        }
    }
}

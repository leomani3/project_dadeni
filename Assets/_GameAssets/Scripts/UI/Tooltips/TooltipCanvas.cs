using System.Collections.Generic;
using System.Linq;
using Deckbuilder.Cards;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.UI
{
    public class TooltipCanvas : CanvasHandler
    {
        [SerializeField, Required] private RectTransform m_screen;
        [SerializeField, Required] private TooltipView m_tooltipPrefab;
        [SerializeField, Required] private Card m_cardPrefab;
        [SerializeField, Min(0f)] private float m_scale = 1f;
        [SerializeField] private Vector2 m_cardSize = new Vector2(260f, 370f);
        [SerializeField, Min(0f)] private float m_tooltipSpacing = 8f;
        [SerializeField, Min(0f)] private float m_sourceDistance = 12f;
        [SerializeField, Min(0f)] private float m_screenMargin = 12f;
        [SerializeField, Tooltip("Where the top right corner of docked tooltips sits, as a fraction of the screen.")] private Vector2 m_dockedTopRight = new Vector2(1f, 0.8f);

        private struct Column
        {
            public int First;
            public int Count;
            public Vector2 Size;
        }

        private readonly List<TooltipView> m_views = new List<TooltipView>();
        private readonly List<Card> m_cardViews = new List<Card>();
        private readonly List<int> m_viewIndices = new List<int>();
        private readonly List<TooltipContent> m_tooltips = new List<TooltipContent>();
        private readonly List<TooltipContent> m_shownTooltips = new List<TooltipContent>();
        private readonly List<Column> m_columns = new List<Column>();
        private TooltipSource m_source;

        public void Show(TooltipSource _source)
        {
            m_source = _source;
            Refresh();
        }

        public void Hide(TooltipSource _source)
        {
            if (m_source != _source)
                return;

            m_source = null;
            Close();
        }

        private void LateUpdate()
        {
            if (m_source != null)
                Refresh();
        }

        private void Refresh()
        {
            m_tooltips.Clear();
            m_source.CollectTooltips(m_tooltips);

            if (m_tooltips.Count == 0)
            {
                Close();
                return;
            }

            Open();

            if (!m_tooltips.SequenceEqual(m_shownTooltips))
                FillViews();

            RefreshCardAmounts();
            if (m_source.IsDocked)
                PlaceDocked();
            else
                PlaceViews(ToCanvasRect(m_source.GetScreenRect()));
        }

        private void FillViews()
        {
            m_shownTooltips.Clear();
            m_shownTooltips.AddRange(m_tooltips);

            m_viewIndices.Clear();
            int _textCount = 0;
            int _cardCount = 0;

            foreach (TooltipContent _tooltip in m_tooltips)
            {
                m_viewIndices.Add(_tooltip.IsCard ? _cardCount : _textCount);

                if (_tooltip.IsCard)
                    FillCardView(_cardCount++, _tooltip);
                else
                    FillTextView(_textCount++, _tooltip);
            }

            for (int _i = _textCount; _i < m_views.Count; _i++)
                m_views[_i].gameObject.SetActive(false);

            for (int _i = _cardCount; _i < m_cardViews.Count; _i++)
                m_cardViews[_i].gameObject.SetActive(false);
        }

        private void FillTextView(int _index, TooltipContent _tooltip)
        {
            if (_index == m_views.Count)
            {
                TooltipView _newView = Instantiate(m_tooltipPrefab, m_screen);
                _newView.transform.localScale = Vector3.one * m_scale;
                m_views.Add(_newView);
            }

            m_views[_index].gameObject.SetActive(true);
            m_views[_index].SetContent(_tooltip);
        }

        private void FillCardView(int _index, TooltipContent _tooltip)
        {
            if (_index == m_cardViews.Count)
            {
                Card _newView = Instantiate(m_cardPrefab, m_screen);
                _newView.RectTransform.anchorMin = Vector2.zero;
                _newView.RectTransform.anchorMax = Vector2.zero;
                _newView.SetBlocksRaycasts(false);
                m_cardViews.Add(_newView);
            }

            Card _view = m_cardViews[_index];
            _view.gameObject.SetActive(true);
            _view.Initialize(new CardInstance(_tooltip.card, _tooltip.isCardUpgraded), false);
            _view.SetFaceUp(true);
            _view.SetPlayable(false);
            _view.SetAffordable(true);
            _view.SetSelectable(true);
        }

        private void RefreshCardAmounts()
        {
            for (int _i = 0; _i < m_tooltips.Count; _i++)
            {
                if (m_tooltips[_i].IsCard && m_tooltips[_i].cardCaster != null)
                    m_cardViews[m_viewIndices[_i]].RefreshAmounts(CardTargets.None(m_tooltips[_i].cardCaster));
            }
        }

        private Vector2 GetSize(int _index)
        {
            if (!m_tooltips[_index].IsCard)
                return m_views[m_viewIndices[_index]].Size * m_scale;

            return new Vector2(m_cardSize.x, m_cardSize.y + GetInfoHeight(_index)) * m_scale;
        }

        private float GetInfoHeight(int _index)
        {
            return m_cardViews[m_viewIndices[_index]].TargetingLine.HeightAboveCard;
        }

        private void SetTopLeft(int _index, Vector2 _topLeft)
        {
            if (!m_tooltips[_index].IsCard)
            {
                m_views[m_viewIndices[_index]].SetTopLeft(_topLeft);
                return;
            }

            Vector2 _halfSize = m_cardSize * (m_scale * 0.5f);
            float _infoHeight = GetInfoHeight(_index) * m_scale;
            m_cardViews[m_viewIndices[_index]].SnapTo(_topLeft + new Vector2(_halfSize.x, -_halfSize.y - _infoHeight), 0f, m_scale);
        }

        private Rect ToCanvasRect(Rect _screenRect)
        {
            float _scale = m_screen.lossyScale.x;
            return new Rect(_screenRect.position / _scale, _screenRect.size / _scale);
        }

        private void PlaceViews(Rect _source)
        {
            Vector2 _screenSize = m_screen.rect.size;
            SplitIntoColumns(_screenSize.y - m_screenMargin * 2f);

            float _totalWidth = m_columns.Sum(_column => _column.Size.x) + (m_columns.Count - 1) * m_tooltipSpacing;
            float _roomOnRight = _screenSize.x - m_screenMargin - _source.xMax - m_sourceDistance;
            float _roomOnLeft = _source.xMin - m_sourceDistance - m_screenMargin;
            bool _isOnRight = _totalWidth <= _roomOnRight || _roomOnRight >= _roomOnLeft;

            float _left = _isOnRight ? _source.xMax + m_sourceDistance : _source.xMin - m_sourceDistance - _totalWidth;
            _left = ClampInside(_left, _totalWidth, _screenSize.x);

            for (int _i = 0; _i < m_columns.Count; _i++)
            {
                Column _column = m_columns[_isOnRight ? _i : m_columns.Count - 1 - _i];
                PlaceColumn(_column, _left, _source.yMax, _screenSize.y, _isOnRight);
                _left += _column.Size.x + m_tooltipSpacing;
            }
        }

        private void PlaceDocked()
        {
            Vector2 _screenSize = m_screen.rect.size;
            Vector2 _topRight = Vector2.Scale(_screenSize, m_dockedTopRight) - new Vector2(m_screenMargin, 0f);
            SplitIntoColumns(_topRight.y - m_screenMargin);

            float _left = _topRight.x;

            foreach (Column _column in m_columns)
            {
                _left -= _column.Size.x;
                PlaceColumn(_column, _left, _topRight.y, _screenSize.y, false);
                _left -= m_tooltipSpacing;
            }
        }

        private void SplitIntoColumns(float _maxHeight)
        {
            m_columns.Clear();
            Column _column = new Column();

            for (int _i = 0; _i < m_tooltips.Count; _i++)
            {
                Vector2 _size = GetSize(_i);

                if (_column.Count > 0 && _column.Size.y + m_tooltipSpacing + _size.y > _maxHeight)
                {
                    m_columns.Add(_column);
                    _column = new Column { First = _i };
                }

                float _spacing = _column.Count > 0 ? m_tooltipSpacing : 0f;
                _column.Size = new Vector2(Mathf.Max(_column.Size.x, _size.x), _column.Size.y + _spacing + _size.y);
                _column.Count++;
            }

            m_columns.Add(_column);
        }

        private void PlaceColumn(Column _column, float _left, float _preferredTop, float _screenHeight, bool _alignLeft)
        {
            float _top = ClampInside(_preferredTop - _column.Size.y, _column.Size.y, _screenHeight) + _column.Size.y;

            for (int _i = _column.First; _i < _column.First + _column.Count; _i++)
            {
                Vector2 _size = GetSize(_i);
                float _indent = _alignLeft ? 0f : _column.Size.x - _size.x;
                SetTopLeft(_i, new Vector2(_left + _indent, _top));
                _top -= _size.y + m_tooltipSpacing;
            }
        }

        private float ClampInside(float _start, float _length, float _screenLength)
        {
            float _max = Mathf.Max(m_screenMargin, _screenLength - m_screenMargin - _length);
            return Mathf.Clamp(_start, m_screenMargin, _max);
        }
    }
}

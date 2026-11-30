using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.UI
{
    public class TooltipCanvas : CanvasHandler
    {
        [SerializeField, Required] private RectTransform m_screen;
        [SerializeField, Required] private TooltipView m_tooltipPrefab;
        [SerializeField, Min(0f)] private float m_tooltipSpacing = 8f;
        [SerializeField, Min(0f)] private float m_sourceDistance = 12f;
        [SerializeField, Min(0f)] private float m_screenMargin = 12f;

        private struct Column
        {
            public int First;
            public int Count;
            public Vector2 Size;
        }

        private readonly List<TooltipView> m_views = new List<TooltipView>();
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

            PlaceViews(ToCanvasRect(m_source.GetScreenRect()));
        }

        private void FillViews()
        {
            m_shownTooltips.Clear();
            m_shownTooltips.AddRange(m_tooltips);

            while (m_views.Count < m_tooltips.Count)
                m_views.Add(Instantiate(m_tooltipPrefab, m_screen));

            for (int _i = 0; _i < m_views.Count; _i++)
            {
                bool _isUsed = _i < m_tooltips.Count;
                m_views[_i].gameObject.SetActive(_isUsed);

                if (_isUsed)
                    m_views[_i].SetContent(m_tooltips[_i]);
            }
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

        private void SplitIntoColumns(float _maxHeight)
        {
            m_columns.Clear();
            Column _column = new Column();

            for (int _i = 0; _i < m_tooltips.Count; _i++)
            {
                Vector2 _size = m_views[_i].Size;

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
                TooltipView _view = m_views[_i];
                float _indent = _alignLeft ? 0f : _column.Size.x - _view.Size.x;
                _view.SetTopLeft(new Vector2(_left + _indent, _top));
                _top -= _view.Size.y + m_tooltipSpacing;
            }
        }

        private float ClampInside(float _start, float _length, float _screenLength)
        {
            float _max = Mathf.Max(m_screenMargin, _screenLength - m_screenMargin - _length);
            return Mathf.Clamp(_start, m_screenMargin, _max);
        }
    }
}

using Deckbuilder.Text;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

namespace Deckbuilder.UI
{
    public class TooltipView : MonoBehaviour
    {
        [SerializeField, Required] private RectTransform m_rectTransform;
        [SerializeField, Required] private TMP_Text m_titleLabel;
        [SerializeField, Required] private AccentText m_titleText;
        [SerializeField, Required] private TMP_Text m_bodyLabel;
        [SerializeField, Required] private AccentText m_bodyText;
        [SerializeField] private Vector2 m_padding = new Vector2(24f, 18f);
        [SerializeField, Min(0f)] private float m_titleSpacing = 4f;
        [SerializeField, Min(0f)] private float m_minTextWidth = 120f;
        [SerializeField, Min(0f)] private float m_maxTextWidth = 320f;

        public Vector2 Size => m_rectTransform.sizeDelta;

        private void Reset()
        {
            m_rectTransform = (RectTransform)transform;
        }

        public void SetContent(TooltipContent _content)
        {
            bool _hasTitle = !string.IsNullOrEmpty(_content.title);
            bool _hasBody = !string.IsNullOrEmpty(_content.body);

            m_titleLabel.gameObject.SetActive(_hasTitle);
            m_bodyLabel.gameObject.SetActive(_hasBody);
            m_titleText.SetText(_content.title, true);
            m_bodyText.SetText(_content.body, true);

            float _widestText = Mathf.Max(GetTextWidth(m_titleLabel, _hasTitle), GetTextWidth(m_bodyLabel, _hasBody));
            float _textWidth = Mathf.Clamp(_widestText, m_minTextWidth, m_maxTextWidth);
            float _titleHeight = GetTextHeight(m_titleLabel, _hasTitle, _textWidth);
            float _bodyHeight = GetTextHeight(m_bodyLabel, _hasBody, _textWidth);
            float _spacing = _hasTitle && _hasBody ? m_titleSpacing : 0f;

            PlaceLabel(m_titleLabel.rectTransform, m_padding.y, _textWidth, _titleHeight);
            PlaceLabel(m_bodyLabel.rectTransform, m_padding.y + _titleHeight + _spacing, _textWidth, _bodyHeight);
            m_rectTransform.sizeDelta = new Vector2(_textWidth, _titleHeight + _spacing + _bodyHeight) + m_padding * 2f;
        }

        public void SetTopLeft(Vector2 _topLeft)
        {
            m_rectTransform.anchoredPosition = _topLeft;
        }

        private static float GetTextWidth(TMP_Text _label, bool _isShown)
        {
            return _isShown ? Mathf.Ceil(_label.GetPreferredValues(Mathf.Infinity, Mathf.Infinity).x) : 0f;
        }

        private static float GetTextHeight(TMP_Text _label, bool _isShown, float _width)
        {
            return _isShown ? Mathf.Ceil(_label.GetPreferredValues(_width, Mathf.Infinity).y) : 0f;
        }

        private void PlaceLabel(RectTransform _label, float _top, float _width, float _height)
        {
            _label.anchoredPosition = new Vector2(m_padding.x, -_top);
            _label.sizeDelta = new Vector2(_width, _height);
        }
    }
}

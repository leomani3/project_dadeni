using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Deckbuilder.Cards;
using UnityEngine;

namespace Deckbuilder.UI
{
    [Serializable]
    public struct TooltipContent : IEquatable<TooltipContent>
    {
        public string title;
        [TextArea] public string body;
        [NonSerialized] public bool isNegative;
        [NonSerialized] public CardConfig card;
        [NonSerialized] public bool isCardUpgraded;
        [NonSerialized] public Entity cardCaster;

        public bool IsCard => card != null;

        public TooltipContent(string _title, string _body, bool _isNegative = false)
        {
            title = _title;
            body = _body;
            isNegative = _isNegative;
            card = null;
            isCardUpgraded = false;
            cardCaster = null;
        }

        public TooltipContent(CardInstance _card, Entity _caster) : this(string.Empty, string.Empty)
        {
            card = _card.Config;
            isCardUpgraded = _card.IsUpgraded;
            cardCaster = _caster;
        }

        public static string FormatBody(string _format, params object[] _values)
        {
            string _color = ColorUtility.ToHtmlStringRGB(GameConfig.Instance.uiSettings.tooltipValueColor);
            string _coloredFormat = Regex.Replace(_format, @"\{[^}]*\}%?", $"<color=#{_color}>$0</color>");
            return string.Format(CultureInfo.InvariantCulture, _coloredFormat, _values);
        }

        public bool Equals(TooltipContent _other)
        {
            return title == _other.title && body == _other.body && isNegative == _other.isNegative && card == _other.card && isCardUpgraded == _other.isCardUpgraded && cardCaster == _other.cardCaster;
        }

        public override bool Equals(object _other)
        {
            return _other is TooltipContent _content && Equals(_content);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(title, body, isNegative, card, isCardUpgraded);
        }
    }
}

using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Deckbuilder.UI
{
    [Serializable]
    public struct TooltipContent : IEquatable<TooltipContent>
    {
        public string title;
        [TextArea] public string body;

        public TooltipContent(string _title, string _body)
        {
            title = _title;
            body = _body;
        }

        public static string FormatBody(string _format, params object[] _values)
        {
            string _color = ColorUtility.ToHtmlStringRGB(GameConfig.Instance.uiSettings.tooltipValueColor);
            string _coloredFormat = Regex.Replace(_format, @"\{[^}]*\}%?", $"<color=#{_color}>$0</color>");
            return string.Format(CultureInfo.InvariantCulture, _coloredFormat, _values);
        }

        public bool Equals(TooltipContent _other)
        {
            return title == _other.title && body == _other.body;
        }

        public override bool Equals(object _other)
        {
            return _other is TooltipContent _content && Equals(_content);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(title, body);
        }
    }
}

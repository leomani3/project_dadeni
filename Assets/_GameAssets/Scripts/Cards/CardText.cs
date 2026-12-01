using System;
using System.Collections.Generic;
using System.Globalization;
using Deckbuilder.Cards.Actions;
using Deckbuilder.UI;

namespace Deckbuilder.Cards
{
    public static class CardText
    {
        public delegate string ActionLineBuilder(CardAction _action, CardAction _comparedActionOrNull, bool _isClause);

        public static List<string> BuildLines(IReadOnlyList<CardAction> _actions, IReadOnlyList<CardAction> _comparedActions, bool _isClause, ActionLineBuilder _buildLine)
        {
            List<string> _lines = new List<string>(_actions.Count + 1);

            for (int i = 0; i < _actions.Count; i++)
            {
                CardAction _action = _actions[i];
                CardAction _comparedAction = i < _comparedActions.Count ? _comparedActions[i] : null;
                string _line = _buildLine(_action, _comparedAction, _isClause);

                if (_action.NestedActions.Count > 0)
                {
                    IReadOnlyList<CardAction> _comparedNestedActions = _comparedAction != null ? _comparedAction.NestedActions : Array.Empty<CardAction>();
                    _line += JoinAsSentence(BuildLines(_action.NestedActions, _comparedNestedActions, true, _buildLine));
                }

                _lines.Add(_line);
            }

            return _lines;
        }

        public static string BuildTriggeredEffectBody(TriggerSchedule _schedule, IReadOnlyList<CardAction> _actions, Entity _owner)
        {
            CardTargets _noTargets = CardTargets.None(_owner);
            List<string> _clauses = BuildLines(_actions, _actions, true, (_action, _comparedAction, _isClause) => BuildTooltipLine(_action, _noTargets, _isClause));
            return TriggerWording.GetPrefix(_schedule) + JoinAsSentence(_clauses) + ".";
        }

        public static string JoinAsSentence(List<string> _parts)
        {
            if (_parts.Count < 2)
                return string.Concat(_parts);

            int _lastIndex = _parts.Count - 1;
            return string.Join(", ", _parts.GetRange(0, _lastIndex)) + " and " + _parts[_lastIndex];
        }

        public static string FormatAction(CardAction _action, object[] _values, bool _isClause)
        {
            string _format = _action.DescriptionFormat;

            if (_isClause)
                _format = char.ToLowerInvariant(_format[0]) + _format.Substring(1);

            return string.Format(CultureInfo.InvariantCulture, _format, _values);
        }

        private static string BuildTooltipLine(CardAction _action, CardTargets _targets, bool _isClause)
        {
            object[] _values = _action.DescriptionValues;
            CardAmountPreview? _amount = _action.PreviewFirstDescriptionValue(_targets, false);

            if (_amount.HasValue)
                _values[0] = _amount.Value.CurrentAmount;

            for (int i = 0; i < _values.Length; i++)
            {
                if (_values[i] is int || _values[i] is float)
                    _values[i] = TooltipContent.FormatBody("{0}", _values[i]);
            }

            return FormatAction(_action, _values, _isClause);
        }
    }
}

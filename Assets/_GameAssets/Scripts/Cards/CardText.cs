using System;
using System.Collections.Generic;
using System.Globalization;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Effects;
using Deckbuilder.UI;

namespace Deckbuilder.Cards
{
    public static class CardText
    {
        private const string SELF_GAIN_OPENING = "You gain ";
        private const string GAIN_OPENING = "gain ";

        public delegate string ActionLineBuilder(CardAction _action, CardAction _comparedActionOrNull, bool _isClause);
        public delegate string PrefixBuilder(string _prefix, string _comparedPrefixOrNull);

        public static List<string> BuildLines(IReadOnlyList<CardAction> _actions, IReadOnlyList<CardAction> _comparedActions, bool _isClause, ActionLineBuilder _buildLine, PrefixBuilder _buildPrefix)
        {
            List<string> _lines = new List<string>(_actions.Count + 1);
            List<string> _clauses = new List<string>();

            for (int i = 0; i < _actions.Count; i++)
            {
                CardAction _action = _actions[i];
                CardAction _comparedAction = i < _comparedActions.Count ? _comparedActions[i] : null;
                string _prefix = _action.DescriptionPrefix;

                if (_prefix.Length == 0)
                {
                    _lines.Add(_buildLine(_action, _comparedAction, _isClause));
                    continue;
                }

                AddClauses(_clauses, _action, _comparedAction, _buildLine, _buildPrefix);

                if (!_action.IsConditional && i + 1 < _actions.Count && _actions[i + 1].DescriptionPrefix == _prefix)
                    continue;

                string _comparedPrefix = _comparedAction?.DescriptionPrefix;
                string _shownPrefix = _isClause ? _buildPrefix(LowerFirst(_prefix), LowerFirst(_comparedPrefix)) : _buildPrefix(_prefix, _comparedPrefix);
                _lines.Add(_shownPrefix + JoinAsSentence(_clauses));
                _clauses.Clear();
            }

            return _lines;
        }

        public static string BuildEffectBody(ShownEffect _shown, Entity _owner)
        {
            EffectConfig _effect = _shown.Effect;
            TriggerSchedule _schedule = _shown.Schedule;

            if (!_shown.HasStarted && !_effect.IsSpelledOut)
            {
                string _amount = _effect.UsesAmount ? TintValue(_shown.Amount) + " " : string.Empty;
                return $"{TriggerWording.GetDelayPrefix(_shown.TurnsBeforeStart)}gain {_amount}{_effect.DisplayName}.";
            }

            if (!_effect.HasDescription && _effect.OnlyReaction != null)
                return BuildTriggeredBody(TriggerWording.GetPrefix(_schedule), _effect.OnlyReaction.GetActions(_shown.Amount), _owner);

            string _description = _effect.BuildDescription(_shown.Amount);
            string _remaining = TriggerWording.GetRemainingLine(_schedule);
            return _remaining.Length == 0 ? _description : $"{_description}\n{_remaining}";
        }

        public static string BuildTriggeredBody(string _opening, IReadOnlyList<CardAction> _actions, Entity _owner)
        {
            CardTargets _noTargets = CardTargets.None(_owner);
            List<string> _clauses = BuildLines(_actions, _actions, true, (_action, _comparedAction, _isClause) => BuildTooltipLine(_action, _noTargets, _isClause), (_prefix, _comparedPrefix) => _prefix);
            return UpperFirst(_opening + JoinAsSentence(_clauses) + ".");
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

            if (_isClause && _format.StartsWith(SELF_GAIN_OPENING, StringComparison.Ordinal))
                _format = GAIN_OPENING + _format.Substring(SELF_GAIN_OPENING.Length);
            else if (_isClause)
                _format = LowerFirst(_format);

            return string.Format(CultureInfo.InvariantCulture, _format, _values);
        }

        private static void AddClauses(List<string> _clauses, CardAction _action, CardAction _comparedAction, ActionLineBuilder _buildLine, PrefixBuilder _buildPrefix)
        {
            if (_action.NestedActions.Count == 0)
            {
                _clauses.Add(_buildLine(_action, _comparedAction, true));
                return;
            }

            IReadOnlyList<CardAction> _comparedNestedActions = _comparedAction != null ? _comparedAction.NestedActions : Array.Empty<CardAction>();
            _clauses.AddRange(BuildLines(_action.NestedActions, _comparedNestedActions, true, _buildLine, _buildPrefix));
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
                    _values[i] = TintValue(_values[i]);
            }

            return FormatAction(_action, _values, _isClause);
        }

        private static string TintValue(object _value)
        {
            return TooltipContent.FormatBody("{0}", _value);
        }

        private static string UpperFirst(string _text)
        {
            return char.ToUpperInvariant(_text[0]) + _text.Substring(1);
        }

        private static string LowerFirst(string _text)
        {
            return string.IsNullOrEmpty(_text) ? _text : char.ToLowerInvariant(_text[0]) + _text.Substring(1);
        }
    }
}

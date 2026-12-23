using System;

namespace Deckbuilder.Cards
{
    public static class TriggerWording
    {
        private const int UNLIMITED = int.MaxValue;

        public static string GetPrefix(TriggerSchedule _schedule)
        {
            switch (_schedule.Trigger)
            {
                case CardTrigger.OwnerTurnStart:
                    return GetTurnStartPrefix(_schedule) + ", ";

                case CardTrigger.OwnerTurnEnd:
                    return GetTurnEndPrefix(_schedule) + ", ";

                case CardTrigger.UnitDeath:
                    return GetEventPrefix(_schedule, "when", "a unit dies") + ", ";

                case CardTrigger.OwnerDeath:
                    return GetEventPrefix(_schedule, "when", "this unit dies") + ", ";

                case CardTrigger.OwnerPlaysCard:
                    return GetEventPrefix(_schedule, "whenever", "you play " + GetPlayedCardName(_schedule.PlayedCardFilter)) + ", ";

                default:
                    throw new ArgumentOutOfRangeException(nameof(_schedule), _schedule.Trigger, "This trigger has no wording.");
            }
        }

        public static string GetDelayPrefix(int _delayInTurns)
        {
            return _delayInTurns == 0 ? string.Empty : UpperFirst(GetTurnName(_delayInTurns)) + ", ";
        }

        public static string GetRemainingLine(TriggerSchedule _schedule)
        {
            switch (_schedule.Duration)
            {
                case TriggerDuration.WholeCombat:
                    return string.Empty;

                case TriggerDuration.Turns when _schedule.TurnCount > 1:
                    return $"Turns left: {_schedule.TurnCount}";

                case TriggerDuration.Turns:
                    return _schedule.DelayInTurns == 0 ? "This turn only." : "Until the end of your next turn.";

                case TriggerDuration.UntilNextTurnStart:
                    return "Until your next turn.";

                default:
                    throw new ArgumentOutOfRangeException(nameof(_schedule), _schedule.Duration, "This trigger duration has no wording.");
            }
        }

        public static string GetDurationSuffix(TriggerSchedule _schedule)
        {
            switch (_schedule.Duration)
            {
                case TriggerDuration.WholeCombat:
                    return string.Empty;

                case TriggerDuration.Turns when _schedule.TurnCount == 1:
                    return _schedule.DelayInTurns == 0 ? " this turn" : " for that turn";

                case TriggerDuration.Turns:
                    return $" for {_schedule.TurnCount} turns";

                case TriggerDuration.UntilNextTurnStart:
                    return _schedule.DelayInTurns == 0 ? " until next turn" : " until the turn after";

                default:
                    throw new ArgumentOutOfRangeException(nameof(_schedule), _schedule.Duration, "This trigger duration has no wording.");
            }
        }

        private static string GetTurnStartPrefix(TriggerSchedule _schedule)
        {
            bool _missesFirstTurn = _schedule.DelayInTurns == 0;
            int _firstTurn = Math.Max(1, _schedule.DelayInTurns);
            int _count = GetTurnEventCount(_schedule, _missesFirstTurn ? _schedule.TurnCount - 1 : _schedule.TurnCount, _missesFirstTurn ? 1 : 2);

            if (_count <= 0)
                return "Never";

            if (_count == 1)
                return UpperFirst(GetTurnName(_firstTurn));

            if (_count == UNLIMITED)
                return "At the start of your turn" + GetStartSuffix(_firstTurn == 1 ? 0 : _firstTurn);

            if (_firstTurn == 1)
                return $"At the start of your next {_count} turns";

            return $"At the start of your turn for {_count} turns{GetStartSuffix(_firstTurn)}";
        }

        private static string GetTurnEndPrefix(TriggerSchedule _schedule)
        {
            int _count = GetTurnEventCount(_schedule, _schedule.TurnCount, 1);

            if (_count == UNLIMITED)
                return "At the end of your turn" + GetStartSuffix(_schedule.DelayInTurns);

            if (_count > 1)
                return $"At the end of your turn for {_count} turns{GetStartSuffix(_schedule.DelayInTurns)}";

            switch (_schedule.DelayInTurns)
            {
                case 0:
                    return "At the end of this turn";

                case 1:
                    return "At the end of your next turn";

                default:
                    return $"At the end of your turn {GetTurnName(_schedule.DelayInTurns)}";
            }
        }

        private static string GetEventPrefix(TriggerSchedule _schedule, string _everyTime, string _event)
        {
            string _occurrence = _everyTime;

            if (_schedule.MaxActivations == 1)
                _occurrence = "the first time";
            else if (_schedule.HasMaxActivations)
                _occurrence = $"the first {_schedule.MaxActivations} times";

            string _clause = $"{_occurrence} {_event}";
            bool _startsNow = _schedule.DelayInTurns == 0;
            string _startSuffix = GetStartSuffix(_schedule.DelayInTurns);

            switch (_schedule.Duration)
            {
                case TriggerDuration.WholeCombat:
                    return UpperFirst(_clause + _startSuffix);

                case TriggerDuration.Turns when _schedule.TurnCount == 1:
                    return UpperFirst(_startsNow ? $"{_clause} this turn" : $"{GetTurnName(_schedule.DelayInTurns)}, {_clause}");

                case TriggerDuration.Turns:
                    return UpperFirst($"{_clause} for {_schedule.TurnCount} turns{_startSuffix}");

                case TriggerDuration.UntilNextTurnStart:
                    return UpperFirst(_startsNow ? $"{_clause} before your next turn" : $"{_clause} for a full round{_startSuffix}");

                default:
                    throw new ArgumentOutOfRangeException(nameof(_schedule), _schedule.Duration, "This trigger duration has no wording.");
            }
        }

        private static int GetTurnEventCount(TriggerSchedule _schedule, int _countOverTurns, int _countUntilNextTurnStart)
        {
            int _count = _schedule.Duration switch
            {
                TriggerDuration.WholeCombat => UNLIMITED,
                TriggerDuration.Turns => _countOverTurns,
                TriggerDuration.UntilNextTurnStart => _countUntilNextTurnStart,
                _ => throw new ArgumentOutOfRangeException(nameof(_schedule), _schedule.Duration, "This trigger duration has no wording.")
            };

            return _schedule.HasMaxActivations ? Math.Min(_count, _schedule.MaxActivations) : _count;
        }

        private static string GetPlayedCardName(CardTypeFilter _filter)
        {
            switch (_filter)
            {
                case CardTypeFilter.Any:
                    return "a card";

                case CardTypeFilter.Attack:
                    return "an Attack";

                case CardTypeFilter.Skill:
                    return "a Skill";

                case CardTypeFilter.Power:
                    return "a Power";

                default:
                    throw new ArgumentOutOfRangeException(nameof(_filter), _filter, "This card type filter has no wording.");
            }
        }

        private static string GetTurnName(int _turnsFromNow)
        {
            return _turnsFromNow == 1 ? "next turn" : $"in {_turnsFromNow} turns";
        }

        private static string GetStartSuffix(int _turnsFromNow)
        {
            return _turnsFromNow == 0 ? string.Empty : $" starting {GetTurnName(_turnsFromNow)}";
        }

        private static string UpperFirst(string _text)
        {
            return char.ToUpperInvariant(_text[0]) + _text.Substring(1);
        }
    }
}

namespace Deckbuilder.Cards
{
    public readonly struct TriggerSchedule
    {
        public readonly CardTrigger Trigger;
        public readonly CardTypeFilter PlayedCardFilter;
        public readonly int DelayInTurns;
        public readonly TriggerDuration Duration;
        public readonly int TurnCount;
        public readonly int MaxActivations;

        public bool HasMaxActivations => MaxActivations > 0;

        public TriggerSchedule(CardTrigger _trigger, CardTypeFilter _playedCardFilter, int _delayInTurns, TriggerDuration _duration, int _turnCount, int _maxActivations)
        {
            Trigger = _trigger;
            PlayedCardFilter = _playedCardFilter;
            DelayInTurns = _delayInTurns;
            Duration = _duration;
            TurnCount = _turnCount;
            MaxActivations = _maxActivations;
        }

        public static TriggerSchedule WholeCombat(CardTrigger _trigger, CardTypeFilter _playedCardFilter, int _delayInTurns = 0)
        {
            return new TriggerSchedule(_trigger, _playedCardFilter, _delayInTurns, TriggerDuration.WholeCombat, 0, 0);
        }
    }
}

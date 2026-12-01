namespace Deckbuilder.Cards
{
    public class TriggerSubscription
    {
        private readonly TriggerSchedule m_schedule;
        private int m_turnsBeforeStart;
        private int m_remainingTurns;
        private int m_activations;
        private bool m_isOwnerTurn;
        private bool m_countsOtherUnitTurn;
        private bool m_hadStartedBeforeTurn;

        public bool IsOver { get; private set; }
        public bool HasStarted => m_turnsBeforeStart == 0;

        public TriggerSchedule RemainingSchedule
        {
            get
            {
                bool _resumesNextTurn = m_schedule.Duration == TriggerDuration.Turns && HasStarted && !m_isOwnerTurn && !m_countsOtherUnitTurn;
                int _remainingActivations = m_schedule.HasMaxActivations ? m_schedule.MaxActivations - m_activations : 0;
                return new TriggerSchedule(m_schedule.Trigger, m_schedule.PlayedCardFilter, _resumesNextTurn ? 1 : m_turnsBeforeStart, m_schedule.Duration, m_remainingTurns, _remainingActivations);
            }
        }

        public TriggerSubscription(TriggerSchedule _schedule, bool _isOwnerTurn)
        {
            m_schedule = _schedule;
            m_isOwnerTurn = _isOwnerTurn;
            m_turnsBeforeStart = _schedule.DelayInTurns;
            m_remainingTurns = _schedule.TurnCount;
            m_countsOtherUnitTurn = !_isOwnerTurn && HasStarted;
        }

        public void BeginOwnerTurn()
        {
            m_isOwnerTurn = true;
            m_hadStartedBeforeTurn = HasStarted;

            if (!HasStarted)
            {
                m_turnsBeforeStart--;
                return;
            }

            if (!m_countsOtherUnitTurn)
                return;

            m_countsOtherUnitTurn = false;
            ConsumeTurn();
        }

        public void CompleteOwnerTurnStart()
        {
            if (m_hadStartedBeforeTurn && m_schedule.Duration == TriggerDuration.UntilNextTurnStart)
                IsOver = true;

            if (HasStarted && m_schedule.Trigger == CardTrigger.OwnerTurnStart && m_schedule.Duration == TriggerDuration.Turns && m_remainingTurns <= 1)
                IsOver = true;
        }

        public void EndOwnerTurn()
        {
            m_isOwnerTurn = false;

            if (HasStarted)
                ConsumeTurn();
        }

        public bool TryActivate(CardTrigger _trigger)
        {
            return m_schedule.Trigger == _trigger && TryCountActivation();
        }

        public bool TryCountActivation()
        {
            if (IsOver || !HasStarted)
                return false;

            m_activations++;

            if (m_schedule.HasMaxActivations && m_activations >= m_schedule.MaxActivations)
                IsOver = true;

            return true;
        }

        public bool TryActivateOnCardPlayed(CardType _playedCardType)
        {
            return CardSelectionRule.Matches(m_schedule.PlayedCardFilter, _playedCardType) && TryActivate(CardTrigger.OwnerPlaysCard);
        }

        private void ConsumeTurn()
        {
            if (m_schedule.Duration == TriggerDuration.Turns && --m_remainingTurns <= 0)
                IsOver = true;
        }
    }
}

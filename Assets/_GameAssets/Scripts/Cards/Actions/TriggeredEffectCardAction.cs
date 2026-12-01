using System;
using System.Collections.Generic;
using Deckbuilder.Effects;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class TriggeredEffectCardAction : CardAction
    {
        [SerializeField, Tooltip("The event that applies the actions.")] private CardTrigger m_trigger = CardTrigger.OwnerTurnStart;
        [SerializeField, Tooltip("Which played cards count.")] private CardTypeFilter m_playedCardFilter = CardTypeFilter.Any;
        [SerializeField, Min(0), Tooltip("0 listens right away, 1 from the start of the next turn, and so on.")] private int m_delayInTurns = 1;
        [SerializeField] private TriggerDuration m_duration = TriggerDuration.Turns;
        [SerializeField, Min(1), Tooltip("Stops listening at the end of this many turns, counting the one it starts listening in.")] private int m_turnCount = 1;
        [SerializeField, Min(0), Tooltip("Also stops listening after triggering this many times. 0 means no limit.")] private int m_maxActivations;
        [SerializeField, Tooltip("On: the effect zone stays on the cell the card was played on. Off: it is centred on the owner when the event happens.")] private bool m_staysOnTargetCell;
        [SerializeField, Required, Tooltip("Names the effect and gives its icon while it waits.")] private EffectConfig m_effect;
        [SerializeReference] private List<CardAction> m_actions = new();

        public bool UsesPlayedCardFilter => m_trigger == CardTrigger.OwnerPlaysCard;
        public bool UsesTurnCount => m_duration == TriggerDuration.Turns;

        public override bool TargetsCaster => true;
        public override string DescriptionFormat => TriggerWording.GetPrefix(Schedule);
        public override object[] DescriptionValues => Array.Empty<object>();
        public override IReadOnlyList<CardAction> NestedActions => m_actions;

        private TriggerSchedule Schedule => new TriggerSchedule(m_trigger, m_playedCardFilter, m_delayInTurns, m_duration, m_turnCount, m_maxActivations);

        public override void Preview(CardOutcomePreview _preview)
        {
        }

        public override void ApplyToCaster(CardActionContext _context)
        {
            _context.CombatManager.TriggeredEffects.Add(_context, m_actions, m_effect, Schedule, m_staysOnTargetCell);
        }
    }
}

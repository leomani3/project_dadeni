using System;
using System.Collections.Generic;
using Deckbuilder.Effects;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class ApplyEffectCardAction : EntityCardAction
    {
        [SerializeField, Required] private EffectConfig m_effect;
        [SerializeField] private int m_amount = 1;
        [SerializeField, Min(0), Tooltip("0 starts right away, 1 at the start of the next turn, and so on.")] private int m_delayInTurns;
        [SerializeField] private TriggerDuration m_duration = TriggerDuration.WholeCombat;
        [SerializeField, Min(1), Tooltip("Ends at the end of this many turns, counting the one it starts in.")] private int m_turnCount = 1;
        [SerializeField, Min(0), Tooltip("Also ends after reacting this many times. 0 means no limit.")] private int m_maxActivations;
        [SerializeField, Tooltip("On: the effect zone stays on the cell the card was played on. Off: it is centred on the unit when the event happens.")] private bool m_staysOnTargetCell;

        public EffectConfig Effect => m_effect;
        public bool UsesAmount => m_effect != null && m_effect.UsesAmount;
        public bool UsesDuration => m_effect != null && !m_effect.LosesAmount;
        public bool UsesTurnCount => UsesDuration && m_duration == TriggerDuration.Turns;

        public override string DescriptionPrefix => IsSpelledOut ? TriggerWording.GetPrefix(Schedule) : TriggerWording.GetDelayPrefix(m_delayInTurns);
        public override IReadOnlyList<CardAction> NestedActions => IsSpelledOut ? m_effect.OnlyReaction.GetActions(m_effect.LimitAmount(m_amount)) : Array.Empty<CardAction>();
        public override object[] DescriptionValues => new object[] { m_amount, m_effect.DisplayName };

        protected override string EffectZoneDescriptionFormat => $"Apply {EffectFormat}{DurationSuffix}";
        protected override string SelfDescriptionFormat => $"Apply {EffectFormat} to yourself{DurationSuffix}";

        private bool IsSpelledOut => m_effect.IsSpelledOut && TargetsCaster;
        private string EffectFormat => m_effect.UsesAmount ? "{0} {1}" : "{1}";
        private string DurationSuffix => TriggerWording.GetDurationSuffix(Schedule);

        private TriggerSchedule Schedule
        {
            get
            {
                ReactToEventBehaviour _reaction = m_effect.OnlyReaction;
                CardTrigger _trigger = _reaction != null ? _reaction.Trigger : CardTrigger.None;
                CardTypeFilter _filter = _reaction != null ? _reaction.PlayedCardFilter : CardTypeFilter.Any;

                return m_effect.LosesAmount
                    ? TriggerSchedule.WholeCombat(_trigger, _filter, m_delayInTurns)
                    : new TriggerSchedule(_trigger, _filter, m_delayInTurns, m_duration, m_turnCount, m_maxActivations);
            }
        }

        protected override string GetGroupDescriptionFormat(string _group)
        {
            return $"Apply {EffectFormat} to {_group}{DurationSuffix}";
        }

        protected override void MultiplyAmount(int _multiplier)
        {
            m_amount *= _multiplier;
        }

        protected override void PreviewOn(UnitOutcomePreview _unit, UnitOutcomePreview _caster)
        {
            if (m_delayInTurns == 0)
                _unit.ApplyEffect(m_effect, m_amount);
        }

        protected override void ApplyTo(Entity _entity, CardActionContext _context)
        {
            _entity.TryGetModule(out EffectModule _effects);
            _effects.Apply(_context, m_effect, m_amount, Schedule, m_staysOnTargetCell);
        }
    }
}

using System;
using Deckbuilder.Effects;
using Deckbuilder.StatusEffects;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class ApplyStatusEffectCardAction : EntityCardAction
    {
        [SerializeField] private EffectConfig m_statusEffect;
        [SerializeField] private int m_stacks = 1;

        public EffectConfig StatusEffect => m_statusEffect;
        public int Stacks => m_stacks;

        protected override string EffectZoneDescriptionFormat => "Apply {0} {1}";
        protected override string SelfDescriptionFormat => "Apply {0} {1} to yourself";
        public override object[] DescriptionValues => new object[] { m_stacks, m_statusEffect.DisplayName };

        protected override string GetGroupDescriptionFormat(string _group)
        {
            return $"Apply {{0}} {{1}} to {_group}";
        }

        protected override void PreviewOn(UnitOutcomePreview _unit, UnitOutcomePreview _caster)
        {
            _unit.ApplyStatusEffect(m_statusEffect, m_stacks);
        }

        protected override void ApplyTo(Entity _entity, CardActionContext _context)
        {
            _entity.TryGetModule(out StatusEffectModule _statusEffects);
            _statusEffects.ApplyStatusEffect(m_statusEffect, m_stacks);
        }
    }
}

using System;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class LoseHealthCardAction : EntityCardAction
    {
        [SerializeField] private float m_health = 1f;

        protected override string EffectZoneDescriptionFormat => "Remove {0} health";
        protected override string SelfDescriptionFormat => "You lose {0} health";
        public override object[] DescriptionValues => new object[] { m_health };

        protected override string GetGroupDescriptionFormat(string _group)
        {
            return $"Remove {{0}} health from {_group}";
        }

        protected override void MultiplyAmount(int _multiplier)
        {
            m_health *= _multiplier;
        }

        protected override void PreviewOn(UnitOutcomePreview _unit, UnitOutcomePreview _caster)
        {
            _unit.LoseHealth(m_health);
        }

        protected override void ApplyTo(Entity _entity, CardActionContext _context)
        {
            if (_entity.TryGetModule(out EntityHealthModule _health))
                _health.TakeDamage(m_health, false, ignoreVulnerable: true, ignoreBlock: true);
        }
    }
}

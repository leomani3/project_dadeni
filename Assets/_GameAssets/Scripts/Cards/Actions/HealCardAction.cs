using System;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class HealCardAction : EntityCardAction
    {
        [SerializeField] private float m_healAmount;

        public float HealAmount => m_healAmount;

        protected override string EffectZoneDescriptionFormat => "Heal {0} health";
        protected override string SelfDescriptionFormat => "You recover {0} health";
        public override object[] DescriptionValues => new object[] { m_healAmount };

        protected override string GetGroupDescriptionFormat(string _group)
        {
            return $"Heal {_group} for {{0}} health";
        }

        protected override void MultiplyAmount(int _multiplier)
        {
            m_healAmount *= _multiplier;
        }

        protected override void PreviewOn(UnitOutcomePreview _unit, UnitOutcomePreview _caster)
        {
            _unit.Heal(m_healAmount);
        }

        protected override void ApplyTo(Entity _entity, CardActionContext _context)
        {
            if (_entity.TryGetModule(out EntityHealthModule _health))
                _health.Heal(m_healAmount);
        }
    }
}

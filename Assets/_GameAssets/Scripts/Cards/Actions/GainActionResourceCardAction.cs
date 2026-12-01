using System;
using Deckbuilder.ActionResources;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class GainActionResourceCardAction : EntityCardAction
    {
        [SerializeField] private ActionResourceConfig m_resource;
        [SerializeField] private int m_amount = 1;

        public ActionResourceConfig Resource => m_resource;
        public int Amount => m_amount;

        protected override string EffectZoneDescriptionFormat => "Gain {0} {1}";
        protected override string SelfDescriptionFormat => "You gain {0} {1}";
        public override object[] DescriptionValues => new object[] { m_amount, m_resource.DisplayName };

        protected override string GetGroupDescriptionFormat(string _group)
        {
            return $"Give {{0}} {{1}} to {_group}";
        }

        protected override void MultiplyAmount(int _multiplier)
        {
            m_amount *= _multiplier;
        }

        protected override void PreviewOn(UnitOutcomePreview _unit, UnitOutcomePreview _caster)
        {
            _unit.GainResource(m_resource, m_amount);
        }

        protected override void ApplyTo(Entity _entity, CardActionContext _context)
        {
            if (_entity.TryGetModule(out EntityActionResourceModule _resources) && _resources.Has(m_resource))
                _resources.Gain(m_resource, m_amount);
        }
    }
}

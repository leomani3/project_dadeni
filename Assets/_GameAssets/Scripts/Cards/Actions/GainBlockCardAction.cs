using System;
using Deckbuilder.Effects;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class GainBlockCardAction : EntityCardAction
    {
        [SerializeField] private float m_block;

        public float Block => m_block;

        protected override string EffectZoneDescriptionFormat => "Gain {0} block";
        protected override string SelfDescriptionFormat => "You gain {0} block";
        public override object[] DescriptionValues => new object[] { m_block };

        protected override float? AmountBeforeStatusEffects => m_block;

        protected override float ModifyAmountByStatusEffects(CardTargets _targets, Entity _targetOrNull, bool _isAttack)
        {
            if (m_block <= 0f)
                return m_block;

            Entity _receiver = _targetOrNull != null ? _targetOrNull : _targets.Caster;
            _receiver.TryGetModule(out EffectModule _targetStatusEffects);
            return _targetStatusEffects.ModifyBlockGained(m_block);
        }

        protected override string GetGroupDescriptionFormat(string _group)
        {
            return $"Give {{0}} block to {_group}";
        }

        protected override void MultiplyAmount(int _multiplier)
        {
            m_block *= _multiplier;
        }

        protected override void PreviewOn(UnitOutcomePreview _unit, UnitOutcomePreview _caster)
        {
            _unit.GainBlock(m_block);
        }

        protected override void ApplyTo(Entity _entity, CardActionContext _context)
        {
            if (_entity.TryGetModule(out EntityHealthModule _health))
                _health.GainBlock(m_block);
        }
    }
}

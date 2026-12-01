using System;
using Deckbuilder.Effects;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class DealDamageCardAction : EntityCardAction
    {
        [SerializeField] private float m_damage;

        public float Damage => m_damage;

        protected override string EffectZoneDescriptionFormat => "Deal {0} damage";
        protected override string SelfDescriptionFormat => "You take {0} damage";
        public override object[] DescriptionValues => new object[] { m_damage };

        protected override string GetGroupDescriptionFormat(string _group)
        {
            return $"Deal {{0}} damage to {_group}";
        }

        protected override void MultiplyAmount(int _multiplier)
        {
            m_damage *= _multiplier;
        }

        protected override void PreviewOn(UnitOutcomePreview _unit, UnitOutcomePreview _caster)
        {
            _unit.TakeDamage(_caster.ModifyDamageDealt(m_damage));
        }

        protected override void ApplyTo(Entity _entity, CardActionContext _context)
        {
            if (_entity.TryGetModule(out EntityHealthModule _health))
                _health.TakeDamage(GetDamageDealtBy(_context.Caster, _context.IsAttack), false);
        }

        protected override float? AmountBeforeStatusEffects => m_damage;

        protected override float ModifyAmountByStatusEffects(Entity _caster, Entity _targetOrNull, bool _isAttack)
        {
            float _damage = GetDamageDealtBy(_caster, _isAttack);

            if (_targetOrNull == null)
                return _damage;

            _targetOrNull.TryGetModule(out EffectModule _targetStatusEffects);
            return _targetStatusEffects.ModifyDamageTaken(_damage);
        }

        private float GetDamageDealtBy(Entity _caster, bool _isAttack)
        {
            _caster.TryGetModule(out EffectModule _casterStatusEffects);
            return _casterStatusEffects.ModifyDamageDealt(m_damage, _isAttack);
        }
    }
}

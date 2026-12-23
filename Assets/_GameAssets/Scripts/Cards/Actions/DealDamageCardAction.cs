using System;
using Deckbuilder.Effects;
using Stats;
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
            _unit.TakeDamage(_caster.ModifyDamageDealt((m_damage + GetBonusDamage(_unit.GetEffectAmount, _caster.CellsTravelled)) * _caster.DamageMultiplier));
        }

        protected override void ApplyTo(Entity _entity, CardActionContext _context)
        {
            if (_entity.TryGetModule(out EntityHealthModule _health))
                _health.TakeDamage(GetDamageDealtBy(_context.Targets, _entity, _context.IsAttack), false);
        }

        protected override float? AmountBeforeStatusEffects => m_damage;

        protected override float ModifyAmountByStatusEffects(CardTargets _targets, Entity _targetOrNull, bool _isAttack)
        {
            float _damage = GetDamageDealtBy(_targets, _targetOrNull, _isAttack);

            if (_targetOrNull == null)
                return _damage;

            _targetOrNull.TryGetModule(out EffectModule _targetStatusEffects);
            return _targetStatusEffects.ModifyDamageTaken(_damage);
        }

        protected virtual float GetBonusDamage(Func<EffectConfig, int> _getTargetEffectAmount, int _cellsTravelled)
        {
            return 0f;
        }

        private float GetDamageDealtBy(CardTargets _targets, Entity _targetOrNull, bool _isAttack)
        {
            _targets.Caster.TryGetModule(out EffectModule _casterStatusEffects);
            _targets.Caster.TryGetModule(out EntityStatModule _casterStats);
            float _damage = m_damage + GetBonusDamage(_effect => GetEffectAmount(_targetOrNull, _effect), _targets.CasterCellsTravelled);
            return _casterStatusEffects.ModifyDamageDealt(_damage * _casterStats.DamageMultiplier, _isAttack);
        }

        private static int GetEffectAmount(Entity _targetOrNull, EffectConfig _effect)
        {
            if (_targetOrNull == null)
                return 0;

            _targetOrNull.TryGetModule(out EffectModule _targetStatusEffects);
            return _targetStatusEffects.GetAmount(_effect);
        }
    }
}

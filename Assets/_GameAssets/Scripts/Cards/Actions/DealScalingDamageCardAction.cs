using System;
using Deckbuilder.Effects;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class DealScalingDamageCardAction : DealDamageCardAction
    {
        [SerializeField, Tooltip("Empty when the bonus only comes from the cells travelled.")] private EffectConfig m_targetEffect;
        [SerializeField, Tooltip("Added for each point of the effect the target has.")] private float m_damagePerAmount;
        [SerializeField, Tooltip("On: hitting removes the effect from the target.")] private bool m_consumesEffect;
        [SerializeField, Tooltip("Added for each cell the caster walked this turn.")] private float m_damagePerCellTravelled;

        protected override float GetBonusDamage(Func<EffectConfig, int> _getTargetEffectAmount, int _cellsTravelled)
        {
            float _effectBonus = m_targetEffect != null ? _getTargetEffectAmount(m_targetEffect) * m_damagePerAmount : 0f;
            return _effectBonus + _cellsTravelled * m_damagePerCellTravelled;
        }

        protected override void PreviewOn(UnitOutcomePreview _unit, UnitOutcomePreview _caster)
        {
            base.PreviewOn(_unit, _caster);

            if (m_consumesEffect)
                _unit.RemoveEffect(m_targetEffect);
        }

        protected override void ApplyTo(Entity _entity, CardActionContext _context)
        {
            base.ApplyTo(_entity, _context);

            if (!m_consumesEffect)
                return;

            _entity.TryGetModule(out EffectModule _effects);
            _effects.Remove(m_targetEffect);
        }
    }
}

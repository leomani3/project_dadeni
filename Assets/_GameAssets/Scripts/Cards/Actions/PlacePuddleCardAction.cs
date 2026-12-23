using System;
using Deckbuilder.Effects;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.Cards.Actions
{
    [Serializable]
    public class PlacePuddleCardAction : CardAction
    {
        [SerializeField, Required] private EffectConfig m_effect;
        [SerializeField, Min(1)] private int m_amount = 1;
        [SerializeField, Min(1), Tooltip("How many player turns the puddle stays.")] private int m_turnCount = 2;

        public override string DescriptionFormat => "Leave a puddle of {0} {1} for {2} turns";
        public override object[] DescriptionValues => new object[] { m_amount, m_effect.DisplayName, m_turnCount };

        protected override void MultiplyAmount(int _multiplier)
        {
            m_amount *= _multiplier;
        }

        public override void Preview(CardOutcomePreview _preview)
        {
        }

        public override void ApplyToTargetCell(CardActionContext _context)
        {
            _context.CombatManager.Puddles.Place(_context, m_effect, m_amount, m_turnCount);
        }
    }
}

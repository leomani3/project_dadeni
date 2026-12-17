using System.Collections.Generic;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.EnemyAI;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.Enemies
{
    [CreateAssetMenu(fileName = "NewEnemyAbility", menuName = "Deckbuilder/Enemy Ability")]
    public class EnemyAbility : PlayableConfig
    {
        [SerializeField] private string m_title;
        [SerializeField] private CardType m_type = CardType.Attack;
        [SerializeField] private CastStyle m_castStyle;
        [SerializeField, Required] private Sprite m_intentIcon;

        [SerializeField] private EnemyAbilityTarget m_target = EnemyAbilityTarget.Opponent;
        [SerializeField] private EnemyMovementRule m_movement = EnemyMovementRule.Approach;
        [SerializeField] private bool m_retreatsAfterActing;
        [SerializeField] private EnemyAbility m_fallback;

        [SerializeField] private ZoneDefinition m_targetZone;
        [SerializeField] private bool m_requiresLineOfSight;
        [SerializeField] private ZoneDefinition m_effectZone;
        [SerializeReference] private List<CardAction> m_actions = new();

        public override string Title => m_title;
        public override CardType Type => m_type;
        public override CastStyle CastStyle => m_castStyle;
        public Sprite IntentIcon => m_intentIcon;
        public EnemyAbilityTarget Target => m_target;
        public EnemyMovementRule Movement => m_movement;
        public bool RetreatsAfterActing => m_retreatsAfterActing;
        public EnemyAbility Fallback => m_fallback;
        public IReadOnlyList<CardAction> Actions => m_actions;

        public AbilityGeometry Geometry => new AbilityGeometry
        {
            TargetShape = m_targetZone.Shape,
            TargetSize = m_targetZone.MaxRange,
            TargetMinSize = m_targetZone.MinRange,
            RequiresLineOfSight = m_requiresLineOfSight,
            EffectShape = m_effectZone.Shape,
            EffectSize = m_effectZone.MaxRange,
            EffectMinSize = m_effectZone.MinRange
        };

        public override int GetCost(bool _upgraded)
        {
            return 0;
        }

        public override ActionResourceConfig GetCostResource(bool _upgraded)
        {
            return null;
        }

        public override bool GetExhausts(bool _upgraded)
        {
            return false;
        }

        public override ZoneDefinition GetTargetZone(bool _upgraded)
        {
            return m_targetZone;
        }

        public override bool GetRequiresLineOfSight(bool _upgraded)
        {
            return m_requiresLineOfSight;
        }

        public override ZoneDefinition GetEffectZone(bool _upgraded)
        {
            return m_effectZone;
        }

        public override IReadOnlyList<CardAction> GetActions(bool _upgraded)
        {
            return m_actions;
        }
    }
}

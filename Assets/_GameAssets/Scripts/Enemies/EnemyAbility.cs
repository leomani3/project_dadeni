using System.Collections.Generic;
using System.Linq;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Effects;
using Deckbuilder.EnemyAI;
using Deckbuilder.Grid;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Deckbuilder.Enemies
{
    [CreateAssetMenu(fileName = "NewEnemyAbility", menuName = "Deckbuilder/Enemy Ability")]
    public class EnemyAbility : PlayableConfig
    {
        private const int OutskirtsReach = 30;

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

        [SerializeField, Tooltip("Sentence of the intent's tooltip. {0} is the number shown beside the icon. Empty: written from the first action.")] private string m_intentSentence;
        [SerializeField, Tooltip("Only read by enemies whose pattern order is Scored.")] private AbilityScoring m_scoring = new();
        [SerializeField, Tooltip("The score is multiplied by one of the two factors below, depending on whether the target has this effect.")] private EffectConfig m_scoredEffect;
        [SerializeField, Min(0f)] private float m_factorWithEffect = 1f;
        [SerializeField, Min(0f)] private float m_factorWithoutEffect = 1f;
        [SerializeField, Min(0), Tooltip("Never chosen while the enemy has this many traps on the board. 0 means no limit.")] private int m_maxOwnedTraps;
        [SerializeField, Range(0f, 1f), Tooltip("Multiplies the score for each copy of the added card already in the player's piles.")] private float m_factorPerCopyInDeck = 1f;
        [SerializeField, Tooltip("Arena Outskirts only: the cells within this distance of the arena's centre are safe. X the first time, then one less each time, down to Y.")] private Vector2Int m_safeRadius = new(5, 2);

        public override string Title => m_title;
        public override CardType Type => m_type;
        public override CastStyle CastStyle => m_castStyle;
        public Sprite IntentIcon => m_intentIcon;
        public EnemyAbilityTarget Target => m_target;
        public EnemyMovementRule Movement => m_movement;
        public bool RetreatsAfterActing => m_retreatsAfterActing;
        public EnemyAbility Fallback => m_fallback;
        public IReadOnlyList<CardAction> Actions => m_actions;
        public ZoneDefinition EffectZone => m_effectZone;

        public string IntentSentence => m_intentSentence;
        public AbilityScoring Scoring => m_scoring;
        public int MaxOwnedTraps => m_maxOwnedTraps;
        public float FactorPerCopyInDeck => m_factorPerCopyInDeck;
        public AddCardsCardAction AddedCards => m_actions.OfType<AddCardsCardAction>().FirstOrDefault();
        private IEnumerable<EffectConfig> AppliedEffects => m_actions.OfType<ApplyEffectCardAction>().Select(_action => _action.Effect);

        public bool SharesIntentWith(EnemyAbility _other)
        {
            return _other == this
                || AppliedEffects.Intersect(_other.AppliedEffects).Any()
                || (AddedCards != null && _other.AddedCards != null && AddedCards.Card == _other.AddedCards.Card);
        }

        public bool CanAffect(Entity _unit)
        {
            return m_actions.OfType<EntityCardAction>().Any(_action => !_action.TargetsCaster && _action.CanAffect(_unit));
        }

        public float GetEffectFactor(Entity _targetOrNull)
        {
            if (m_scoredEffect == null || _targetOrNull == null)
                return 1f;

            _targetOrNull.TryGetModule(out EffectModule _effects);
            return _effects.GetAmount(m_scoredEffect) > 0 ? m_factorWithEffect : m_factorWithoutEffect;
        }

        public ZoneDefinition GetOutskirtsZone(int _previousUses)
        {
            return new ZoneDefinition(GridShape.Diamond, OutskirtsReach, EnemyPlanner.GetRingRadius(m_safeRadius.x, m_safeRadius.y, _previousUses) + 1);
        }

        public AbilityGeometry GetGeometry(ZoneDefinition _effectZone) => new AbilityGeometry
        {
            TargetShape = m_targetZone.Shape,
            TargetSize = m_targetZone.MaxRange,
            TargetMinSize = m_targetZone.MinRange,
            RequiresLineOfSight = m_requiresLineOfSight,
            EffectShape = _effectZone.Shape,
            EffectSize = _effectZone.MaxRange,
            EffectMinSize = _effectZone.MinRange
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

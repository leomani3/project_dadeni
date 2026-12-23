using System.Collections.Generic;
using Deckbuilder.Cards.Conditions;
using Deckbuilder.Combat;
using Deckbuilder.Grid;

namespace Deckbuilder.Cards.Actions
{
    public class CardResolution
    {
        public int LastSelectedCardCount { get; set; }
        public Dictionary<CardAction, Dictionary<Entity, DisplacementResult>> Displacements { get; } = new();

        public CardResolution Copy()
        {
            return new CardResolution { LastSelectedCardCount = LastSelectedCardCount };
        }
    }

    public readonly struct CardActionContext
    {
        public readonly CombatManager CombatManager;
        public readonly CardInstance Card;
        public readonly IReadOnlyList<CardAction> Actions;
        public readonly ZoneDefinition EffectZone;
        public readonly GridCell TargetCell;
        public readonly CardTargets Targets;
        public readonly CardResolution Resolution;
        public readonly bool IsAttack;
        public readonly bool IsTrap;
        public readonly CardConditionResults Conditions;

        public Entity Caster => Targets.Caster;

        public CardActionContext(CombatManager _combatManager, CardInstance _card, IReadOnlyList<CardAction> _actions, ZoneDefinition _effectZone, GridCell _targetCell, CardTargets _targets, CardResolution _resolution, bool _isAttack, bool _isTrap)
        {
            CombatManager = _combatManager;
            Card = _card;
            Actions = _actions;
            EffectZone = _effectZone;
            TargetCell = _targetCell;
            Targets = _targets;
            Resolution = _resolution;
            IsAttack = _isAttack;
            IsTrap = _isTrap;
            Conditions = new CardConditionResults(_targets, _combatManager.Deck, null, CardConditionResults.ReadLivingUnitOrNull);
        }
    }
}

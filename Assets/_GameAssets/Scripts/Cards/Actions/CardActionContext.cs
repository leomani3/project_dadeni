using Deckbuilder.Combat;
using Deckbuilder.Grid;

namespace Deckbuilder.Cards.Actions
{
    public readonly struct CardActionContext
    {
        public readonly CombatManager CombatManager;
        public readonly CardInstance Card;
        public readonly GridCell TargetCell;
        public readonly CardTargets Targets;

        public Entity Caster => Targets.Caster;

        public CardActionContext(CombatManager _combatManager, CardInstance _card, GridCell _targetCell, CardTargets _targets)
        {
            CombatManager = _combatManager;
            Card = _card;
            TargetCell = _targetCell;
            Targets = _targets;
        }
    }
}

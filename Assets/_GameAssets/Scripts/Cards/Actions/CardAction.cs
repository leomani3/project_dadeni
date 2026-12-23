using System;
using System.Collections;
using System.Collections.Generic;
using Deckbuilder.Combat;
using Deckbuilder.Grid;

namespace Deckbuilder.Cards.Actions
{
    public readonly struct CardAmountPreview
    {
        public readonly int BaseAmount;
        public readonly int CurrentAmount;

        public CardAmountPreview(int _baseAmount, int _currentAmount)
        {
            BaseAmount = _baseAmount;
            CurrentAmount = _currentAmount;
        }
    }

    [Serializable]
    public abstract class CardAction
    {
        public abstract string DescriptionFormat { get; }
        public abstract object[] DescriptionValues { get; }
        public virtual string DescriptionPrefix => string.Empty;
        public virtual bool IsConditional => false;
        public virtual bool TargetsCaster => false;
        public virtual bool NeedsPlayerChoice => false;
        public virtual IReadOnlyList<CardAction> NestedActions => Array.Empty<CardAction>();

        public virtual CardAmountPreview? PreviewFirstDescriptionValue(CardTargets _targets, bool _isAttack)
        {
            return null;
        }

        public virtual bool TryGetReferencedCard(out CardInstance _card)
        {
            _card = null;
            return false;
        }

        public virtual bool CanTargetCell(CombatManager _combatManager, Entity _caster, GridCell _targetCell)
        {
            return true;
        }

        public CardAction CreateMultiplied(int _multiplier)
        {
            CardAction _copy = (CardAction)MemberwiseClone();
            _copy.MultiplyAmount(_multiplier);
            return _copy;
        }

        protected virtual void MultiplyAmount(int _multiplier)
        {
            throw new NotSupportedException($"{GetType().Name} has no amount an effect can scale.");
        }

        public abstract void Preview(CardOutcomePreview _preview);

        public virtual void ApplyToCaster(CardActionContext _context)
        {
        }

        public virtual IEnumerator ApplyToCards(CardActionContext _context)
        {
            yield break;
        }

        public virtual void ApplyToTargetCell(CardActionContext _context)
        {
        }

        public virtual bool Affects(Entity _entity, CardTargets _targets)
        {
            return false;
        }

        public virtual void ApplyToEntity(Entity _entity, CardActionContext _context)
        {
        }
    }
}

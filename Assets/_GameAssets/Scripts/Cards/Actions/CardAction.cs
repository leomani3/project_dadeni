using System;
using System.Collections.Generic;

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
        public virtual bool TargetsCaster => false;

        public virtual CardAmountPreview? PreviewFirstDescriptionValue(Entity _caster, IReadOnlyList<Entity> _entitiesInEffectZone)
        {
            return null;
        }

        public abstract void Preview(CardOutcomePreview _preview);

        public virtual void ApplyToCaster(CardActionContext _context)
        {
        }

        public virtual void ApplyToTargetCell(CardActionContext _context)
        {
        }

        public virtual bool Affects(Entity _entity)
        {
            return false;
        }

        public virtual void ApplyToEntity(Entity _entity, CardActionContext _context)
        {
        }
    }
}

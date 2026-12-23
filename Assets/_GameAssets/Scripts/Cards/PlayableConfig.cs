using System.Collections.Generic;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards.Actions;
using UnityEngine;

namespace Deckbuilder.Cards
{
    public abstract class PlayableConfig : ScriptableObject
    {
        public abstract string Title { get; }
        public abstract CardType Type { get; }
        public abstract CastStyle CastStyle { get; }
        public virtual bool IsPower => false;
        public virtual bool IsUnplayable => false;

        public abstract int GetCost(bool _upgraded);
        public abstract ActionResourceConfig GetCostResource(bool _upgraded);
        public abstract bool GetExhausts(bool _upgraded);
        public abstract ZoneDefinition GetTargetZone(bool _upgraded);
        public abstract bool GetRequiresLineOfSight(bool _upgraded);
        public abstract ZoneDefinition GetEffectZone(bool _upgraded);
        public abstract IReadOnlyList<CardAction> GetActions(bool _upgraded);
    }
}

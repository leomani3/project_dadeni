using System.Collections.Generic;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Text;

namespace Deckbuilder.Cards
{
    public class CardInstance
    {
        public PlayableConfig Rules { get; }
        public CardConfig Config => (CardConfig)Rules;
        public bool IsUpgraded { get; private set; }

        public string Title => Rules.Title;
        public string AccentedName => AccentWordMatcher.TagCardName(ToString());
        public CardType Type => Rules.Type;
        public bool IsPower => Rules.IsPower;
        public bool IsRetainedThisTurn { get; set; }
        public int BaseCost => Rules.GetCost(IsUpgraded);
        public int Cost => CostModifiers.Apply(BaseCost);
        public CardCostModifiers CostModifiers { get; } = new CardCostModifiers();
        public ActionResourceConfig CostResource => Rules.GetCostResource(IsUpgraded);
        public bool Exhausts => Rules.GetExhausts(IsUpgraded);
        public ZoneDefinition TargetZone => Rules.GetTargetZone(IsUpgraded);
        public bool RequiresLineOfSight => Rules.GetRequiresLineOfSight(IsUpgraded);
        public ZoneDefinition EffectZoneOverrideOrNull { get; set; }
        public ZoneDefinition EffectZone => EffectZoneOverrideOrNull ?? Rules.GetEffectZone(IsUpgraded);
        public bool IsUnplayable => Rules.IsUnplayable;
        public IReadOnlyList<CardAction> Actions => Rules.GetActions(IsUpgraded);

        public CardInstance(PlayableConfig _rules, bool _isUpgraded)
        {
            Rules = _rules;
            IsUpgraded = _isUpgraded;
        }

        public CardInstance CreateCopy()
        {
            CardInstance _copy = new CardInstance(Rules, IsUpgraded);
            _copy.CostModifiers.CopyFrom(CostModifiers);
            return _copy;
        }

        public void Upgrade()
        {
            IsUpgraded = true;
        }

        public override string ToString()
        {
            return IsUpgraded ? Title + "+" : Title;
        }
    }
}

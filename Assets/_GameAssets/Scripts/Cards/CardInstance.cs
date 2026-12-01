using System.Collections.Generic;
using Deckbuilder.ActionResources;
using Deckbuilder.Cards.Actions;
using Deckbuilder.Text;

namespace Deckbuilder.Cards
{
    public class CardInstance
    {
        public CardConfig Config { get; }
        public bool IsUpgraded { get; private set; }

        public string Title => Config.Title;
        public string AccentedName => AccentWordMatcher.TagCardName(ToString());
        public CardType Type => Config.Type;
        public bool IsPower => Config.IsPower;
        public TriggerSchedule PowerSchedule => Config.PowerSchedule;
        public bool IsRetainedThisTurn { get; set; }
        public int BaseCost => Config.GetCost(IsUpgraded);
        public int Cost => CostModifiers.Apply(BaseCost);
        public CardCostModifiers CostModifiers { get; } = new CardCostModifiers();
        public ActionResourceConfig CostResource => Config.GetCostResource(IsUpgraded);
        public bool Exhausts => Config.GetExhausts(IsUpgraded);
        public ZoneDefinition TargetZone => Config.GetTargetZone(IsUpgraded);
        public bool RequiresLineOfSight => Config.GetRequiresLineOfSight(IsUpgraded);
        public ZoneDefinition EffectZone => Config.GetEffectZone(IsUpgraded);
        public IReadOnlyList<CardAction> Actions => Config.GetActions(IsUpgraded);

        public CardInstance(CardConfig _config, bool _isUpgraded)
        {
            Config = _config;
            IsUpgraded = _isUpgraded;
        }

        public CardInstance CreateCopy()
        {
            CardInstance _copy = new CardInstance(Config, IsUpgraded);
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

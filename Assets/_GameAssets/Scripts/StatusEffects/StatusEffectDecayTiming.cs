namespace Deckbuilder.StatusEffects
{
    public enum StatusEffectDecayTiming
    {
        Never = 0,
        TurnStart = 1,
        TurnEnd = 2,
        TurnEndIncludingCurrent = 3,
    }
}
